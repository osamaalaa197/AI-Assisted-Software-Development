using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using GeoAssets.Api.Shared.Domain;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace GeoAssets.Tests.Integration.Auth;

/// <summary>
/// The API on the shared PostGIS database with the test seams of task-specs T-04 (D-46, "done without a question"):
/// a controllable clock, a password hasher that counts verifications (TC-002), captured log output (TC-068) and
/// the client address taken from a test header (TC-009). Nothing here changes the app's behaviour.
/// </summary>
public sealed class AuthHost : IDisposable
{
    public const string Origin = "https://localhost";
    public const string ClientIpHeader = "X-Test-Client-IP";

    private readonly WebApplicationFactory<Program> _factory;

    public FakeClock Clock { get; } = new(DateTimeOffset.UtcNow);
    public CountingHasher Hasher { get; } = new();
    public LogCapture Logs { get; } = new();
    public string ConnectionString { get; }

    private AuthHost(string connectionString, string environment, IReadOnlyDictionary<string, string?>? settings,
        Action<IServiceCollection>? services)
    {
        ConnectionString = connectionString;
        _factory = new ApiFactory(connectionString, environment, settings).WithWebHostBuilder(builder =>
        {
            builder.ConfigureLogging(logging => logging.AddProvider(Logs).SetMinimumLevel(LogLevel.Trace));
            builder.ConfigureServices(collection =>
            {
                collection.Replace(ServiceDescriptor.Singleton<TimeProvider>(Clock));
                collection.Replace(ServiceDescriptor.Scoped<IPasswordHasher<User>>(_ => Hasher));
                collection.AddSingleton<IStartupFilter, TestClientIpFilter>();
            });
            if (services is not null) builder.ConfigureServices(services);
        });
        _factory.CreateClient().Dispose(); // start now: migrations and seed run before the first test request
    }

    public static async Task<AuthHost> StartAsync(PostGisFixture db, string environment = "Development",
        IReadOnlyDictionary<string, string?>? settings = null, Action<IServiceCollection>? services = null) =>
        new(await db.StartedAppDatabaseAsync(), environment, settings, services);

    /// <summary>The API on a new, empty database (only the seeded first admin), for tests that count admins (TC-017).</summary>
    public static async Task<AuthHost> StartFreshAsync(PostGisFixture db) =>
        new(await db.CreateEmptyDatabaseAsync(), "Development", null, null);

    /// <summary>The API on a given database (already migrated/seeded or not); start-up runs migrations and seed.</summary>
    public static AuthHost StartAt(string connectionString) =>
        new(connectionString, "Development", null, null);

    public IServiceProvider Services => _factory.Services;

    /// <summary>A browser-like client: HTTPS, its own cookie jar, the app's Origin, optionally its own client IP.</summary>
    public TestBrowser Browser(string? clientIp = null)
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri(Origin),
            AllowAutoRedirect = false,
            HandleCookies = false,
        });
        return new TestBrowser(client, clientIp);
    }

    /// <summary>Inserts a user with a real PBKDF2 hash; the username is made unique so tests never share counters.</summary>
    public async Task<TestUser> CreateUserAsync(string role = UserRoles.Viewer, bool active = true, string? username = null)
    {
        username ??= "u" + Guid.NewGuid().ToString("N")[..12];
        var password = "pw-" + Guid.NewGuid().ToString("N")[..10];
        var hash = new PasswordHasher<User>().HashPassword(new User(), password);
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var insert = new NpgsqlCommand(
            "INSERT INTO users (full_name, username, password_hash, role, is_active, security_stamp) " +
            "VALUES (@full, @user, @hash, @role, @active, gen_random_uuid()) RETURNING id", connection);
        insert.Parameters.AddWithValue("full", "Full " + username);
        insert.Parameters.AddWithValue("user", username);
        insert.Parameters.AddWithValue("hash", hash);
        insert.Parameters.AddWithValue("role", role);
        insert.Parameters.AddWithValue("active", active);
        var id = (int)(await insert.ExecuteScalarAsync())!;
        return new TestUser(id, username, password, role);
    }

    public async Task ExecuteAsync(string sql, params (string Name, object Value)[] parameters)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var (name, value) in parameters) command.Parameters.AddWithValue(name, value);
        await command.ExecuteNonQueryAsync();
    }

    public void Dispose() => _factory.Dispose();

    /// <summary>Sets the connection's remote address from <see cref="ClientIpHeader"/> (TestServer has none).</summary>
    private sealed class TestClientIpFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, nextMiddleware) =>
            {
                var ip = context.Request.Headers[ClientIpHeader].ToString();
                context.Connection.RemoteIpAddress = IPAddress.Parse(ip.Length > 0 ? ip : "192.0.2.1");
                return nextMiddleware(context);
            });
            next(app);
        };
    }
}

public sealed record TestUser(int Id, string Username, string Password, string Role);

/// <summary>A test clock that only moves when told to.</summary>
public sealed class FakeClock(DateTimeOffset start) : TimeProvider
{
    private DateTimeOffset _now = start;

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan by) => _now += by;
}

/// <summary>The real PBKDF2 hasher, counting how many times a password is verified (TC-002: exactly one per sign-in).</summary>
public sealed class CountingHasher : IPasswordHasher<User>
{
    private readonly PasswordHasher<User> _inner = new();
    private int _verifications;

    public int Verifications => _verifications;

    public void Reset() => Interlocked.Exchange(ref _verifications, 0);

    public string HashPassword(User user, string password) => _inner.HashPassword(user, password);

    public PasswordVerificationResult VerifyHashedPassword(User user, string hashedPassword, string providedPassword)
    {
        Interlocked.Increment(ref _verifications);
        return _inner.VerifyHashedPassword(user, hashedPassword, providedPassword);
    }
}

/// <summary>Every log line the app writes, with its rendered message and structured values (TC-068).</summary>
public sealed class LogCapture : ILoggerProvider
{
    public ConcurrentQueue<LogLine> Lines { get; } = new();

    public ILogger CreateLogger(string categoryName) => new Logger(categoryName, Lines);

    public void Dispose() { }

    public IReadOnlyList<LogLine> Events(string name) => Lines.Where(l => l.EventName == name).ToList();

    /// <summary>All text a log sink could write: category, message, every structured value and exception text.</summary>
    public string AllText() => string.Join("\n", Lines.Select(l => l.AllText));

    private sealed class Logger(string category, ConcurrentQueue<LogLine> lines) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            var values = state as IEnumerable<KeyValuePair<string, object?>> ?? [];
            var dict = values.ToDictionary(v => v.Key, v => v.Value?.ToString());
            lines.Enqueue(new LogLine(category, logLevel, eventId.Name, formatter(state, exception), dict, exception?.ToString()));
        }
    }
}

public sealed record LogLine(string Category, LogLevel Level, string? EventName, string Message,
    IReadOnlyDictionary<string, string?> Values, string? Exception)
{
    public string AllText => $"{Category} {Message} {string.Join(" ", Values.Select(v => $"{v.Key}={v.Value}"))} {Exception}";
}

/// <summary>
/// An HttpClient that behaves like the SPA in a browser: keeps cookies (Secure ones over HTTPS), sends the app's Origin,
/// and echoes the readable XSRF-TOKEN cookie as X-XSRF-TOKEN on writes (ADR-007 double submit).
/// </summary>
public sealed class TestBrowser(HttpClient client, string? clientIp) : IDisposable
{
    public CookieContainer Cookies { get; } = new();
    public HttpResponseMessage? LastResponse { get; private set; }

    /// <summary>When false, writes are sent without the X-XSRF-TOKEN header (TC-010).</summary>
    public bool SendAntiforgeryHeader { get; set; } = true;

    /// <summary>Overrides the token sent as X-XSRF-TOKEN (TC-010: old or foreign tokens).</summary>
    public string? AntiforgeryTokenOverride { get; set; }

    public string? OriginHeader { get; set; } = AuthHost.Origin;

    public string? Cookie(string name) =>
        Cookies.GetCookies(new Uri(AuthHost.Origin)).FirstOrDefault(c => c.Name == name)?.Value;

    public Task<HttpResponseMessage> GetAsync(string path) => SendAsync(new HttpRequestMessage(HttpMethod.Get, path));

    public Task<HttpResponseMessage> PostJsonAsync(string path, object body) =>
        SendAsync(new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body) });

    public Task<HttpResponseMessage> SignInAsync(string username, string password) =>
        PostJsonAsync("/api/auth/login", new { username, password });

    public async Task<HttpResponseMessage> SignInAsync(TestUser user)
    {
        var response = await SignInAsync(user.Username, user.Password);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        return response;
    }

    public Task<HttpResponseMessage> SignOutAsync() => SendAsync(new HttpRequestMessage(HttpMethod.Post, "/api/auth/logout"));

    public Task<HttpResponseMessage> FetchAntiforgeryAsync() => GetAsync("/api/auth/antiforgery");

    public async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request)
    {
        var uri = new Uri(AuthHost.Origin);
        var cookieHeader = Cookies.GetCookieHeader(uri);
        if (cookieHeader.Length > 0) request.Headers.Add("Cookie", cookieHeader);
        if (OriginHeader is not null) request.Headers.Add("Origin", OriginHeader);
        if (clientIp is not null) request.Headers.Add(AuthHost.ClientIpHeader, clientIp);
        if (request.Method != HttpMethod.Get && SendAntiforgeryHeader)
        {
            var token = AntiforgeryTokenOverride ?? Cookie("XSRF-TOKEN");
            if (token is not null) request.Headers.Add("X-XSRF-TOKEN", token);
        }

        var response = await client.SendAsync(request);
        if (response.Headers.TryGetValues("Set-Cookie", out var setCookies))
        {
            foreach (var setCookie in setCookies) Cookies.SetCookies(uri, setCookie);
        }
        LastResponse = response;
        return response;
    }

    public void Dispose() => client.Dispose();
}
