using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GeoAssets.Api.Shared.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace GeoAssets.Tests.Integration.Auth;

/// <summary>
/// T-04 part 4 — TC-067 (part: cookie flags), TC-068 (security events logged, secrets never logged — T-04 Q4) and
/// TC-076 (no response of any endpoint, for any role, carries a hash, stamp, session id, file path or exception
/// detail; production errors are ProblemDetails with a code only — T-04 Q1).
/// </summary>
[Collection(PostGisCollection.Name)]
public class AuthSecurityTests(PostGisFixture db)
{
    private const string AuthCookie = ".AspNetCore.Identity.Application";

    [Fact]
    public async Task TC067_SessionAndAntiforgeryCookies_AreHttpOnlySecureSameSiteStrict_AndNotPersistent()
    {
        using var host = await AuthHost.StartAsync(db);
        var user = await host.CreateUserAsync();
        using var browser = host.Browser();

        var response = await browser.SignInAsync(user);
        var cookies = response.Headers.GetValues("Set-Cookie").ToList();

        var session = Assert.Single(cookies, c => c.StartsWith(AuthCookie + "=", StringComparison.Ordinal));
        var antiforgery = Assert.Single(cookies, c => c.StartsWith(".AspNetCore.Antiforgery.", StringComparison.Ordinal));
        var xsrf = Assert.Single(cookies, c => c.StartsWith("XSRF-TOKEN=", StringComparison.Ordinal));
        foreach (var cookie in new[] { session, antiforgery })
        {
            AssertFlag(cookie, "httponly");
        }
        foreach (var cookie in new[] { session, antiforgery, xsrf })
        {
            AssertFlag(cookie, "secure");
            AssertFlag(cookie, "samesite=strict");
            AssertFlag(cookie, "path=/");
        }
        Assert.DoesNotContain("expires=", session, StringComparison.OrdinalIgnoreCase); // session cookie only (ADR-007)
        Assert.DoesNotContain("max-age=", session, StringComparison.OrdinalIgnoreCase);
        // XSRF-TOKEN must be readable by the SPA (double submit, ADR-007 RV-SEC-03), so it is the one cookie without HttpOnly.
        Assert.DoesNotContain("httponly", xsrf, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task TC068_SignInSuccessFailureThrottleAndAccessDenied_AreLogged_WithoutSecrets()
    {
        using var host = await AuthHost.StartAsync(db);
        var user = await host.CreateUserAsync();
        var typedByMistake = "Secret-typed-in-username-" + Guid.NewGuid().ToString("N")[..6];
        const string wrongPassword = "Wrong-password-XYZ-123";
        using var browser = host.Browser("203.0.113.120");

        await browser.SignInAsync(user.Username, wrongPassword);
        await browser.SignInAsync(typedByMistake, wrongPassword);
        for (var i = 0; i < 5; i++) await browser.SignInAsync(user.Username, wrongPassword); // 5 failures, then the 6th is throttled
        using var other = host.Browser("203.0.113.121");
        await other.SignInAsync(user);
        await other.GetAsync("/api/auth/me");
        await other.SignOutAsync();
        await other.GetAsync("/api/auth/me"); // 401 after sign-out
        using var crossSite = host.Browser("203.0.113.122");
        crossSite.OriginHeader = "https://evil.example";
        await crossSite.SignInAsync(user.Username, user.Password); // 403

        var succeeded = Assert.Single(host.Logs.Events("SignInSucceeded"));
        Assert.Equal(user.Id.ToString(), succeeded.Values["UserId"]);
        var failed = host.Logs.Events("SignInFailed");
        Assert.Contains(failed, l => l.Values["Reason"] == "invalid_credentials" && l.Values["ClientIp"] == "203.0.113.120");
        Assert.Contains(failed, l => l.Values["Reason"] == "throttled" && l.Values["ClientIp"] == "203.0.113.120");
        var denied = host.Logs.Events("AccessDenied");
        Assert.Contains(denied, l => l.Values["Status"] == "401" && l.Values["Path"] == "/api/auth/me");
        Assert.Contains(denied, l => l.Values["Status"] == "403" && l.Values["Path"] == "/api/auth/login");

        var hash = await Db.ScalarAsync<string>(host.ConnectionString, $"SELECT password_hash FROM users WHERE id = {user.Id}");
        var all = host.Logs.AllText();
        Assert.DoesNotContain(user.Password, all);
        Assert.DoesNotContain(wrongPassword, all);
        Assert.DoesNotContain(typedByMistake, all); // the typed username is never logged (T-04 Q4)
        Assert.DoesNotContain(hash, all);
        foreach (var value in other.Cookies.GetAllCookies().Concat(browser.Cookies.GetAllCookies()).Select(c => c.Value).Where(v => v.Length > 8))
        {
            Assert.DoesNotContain(value, all);
        }
        Assert.DoesNotContain("Set-Cookie", all, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("X-XSRF-TOKEN", all, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Cookie:", all, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task TC076_NoResponse_OfAnyEndpoint_ForAnyRole_CarriesSecretsOrInternalDetails()
    {
        using var host = await AuthHost.StartAsync(db);
        var admin = await host.CreateUserAsync(UserRoles.Admin);
        var viewer = await host.CreateUserAsync(UserRoles.Viewer);
        var collected = new List<string>();

        using (var anonymous = host.Browser())
        {
            await anonymous.FetchAntiforgeryAsync();
            await CollectAllAsync(host, anonymous, collected);
        }
        foreach (var user in new[] { admin, viewer })
        {
            using var browser = host.Browser();
            collected.Add(await TextOfAsync(await browser.SignInAsync(user)));
            await CollectAllAsync(host, browser, collected);
        }

        var secrets = new List<string>();
        foreach (var user in new[] { admin, viewer })
        {
            secrets.Add(await Db.ScalarAsync<string>(host.ConnectionString, $"SELECT password_hash FROM users WHERE id = {user.Id}"));
            var stamp = await Db.ScalarAsync<Guid>(host.ConnectionString, $"SELECT security_stamp FROM users WHERE id = {user.Id}");
            secrets.Add(stamp.ToString("N"));
            secrets.Add(stamp.ToString("D"));
            foreach (var session in await Db.ListAsync<Guid>(host.ConnectionString, $"SELECT id FROM user_sessions WHERE user_id = {user.Id}"))
            {
                secrets.Add(session.ToString("N"));
                secrets.Add(session.ToString("D"));
            }
        }
        // T-07: the sweep's empty body makes /users answer 400 with the field name "password" (api-contract errors
        // map, T-07 Q1); only that exact field-error key is removed, so any other "password" still fails the check.
        var text = string.Join("\n", collected).Replace("\"password\":[\"INVALID_VALUE\"]", "");
        Assert.True(collected.Count >= 3 * RoleMatrix.Expected.Count);
        foreach (var secret in secrets) Assert.DoesNotContain(secret, text, StringComparison.OrdinalIgnoreCase);
        foreach (var marker in new[] { "/data/photos", "password", "securityStamp", "Exception", "   at ", "stackTrace", "traceId" })
        {
            Assert.DoesNotContain(marker, text, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task TC076_Me_ReturnsExactlyTheMeFields()
    {
        using var host = await AuthHost.StartAsync(db);
        var user = await host.CreateUserAsync();
        using var browser = host.Browser();
        await browser.SignInAsync(user);

        var me = await (await browser.GetAsync("/api/auth/me")).Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(["fullName", "id", "role", "username"], me.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task TC076_UnexpectedError_InProduction_IsProblemDetailsWithACodeOnly()
    {
        var dir = Directory.CreateTempSubdirectory("geoassets-t04-").FullName;
        try
        {
            var settings = new Dictionary<string, string?>
            {
                ["Kestrel:Certificates:Default:Path"] = Placeholder(dir, "tls.pem"),
                ["Kestrel:Certificates:Default:KeyPath"] = Placeholder(dir, "tls-key.pem"),
                ["DataProtection:CertificatePath"] = TestCertificate.WritePfx(dir),
                ["DataProtection:CertificatePassword"] = TestCertificate.Password,
            };
            using var host = await AuthHost.StartAsync(db, "Production", settings,
                services => services.Replace(ServiceDescriptor.Scoped<IPasswordHasher<User>, ExplodingHasher>()));
            var user = await host.CreateUserAsync();
            using var browser = host.Browser();

            var response = await browser.SignInAsync(user.Username, user.Password);
            var body = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            var problem = JsonDocument.Parse(body).RootElement;
            Assert.Equal(["code", "status", "title", "type"], problem.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal));
            Assert.Equal("INTERNAL_ERROR", problem.GetProperty("code").GetString());
            Assert.DoesNotContain(ExplodingHasher.Message, body);
            Assert.DoesNotContain(nameof(ExplodingHasher), body);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    private static async Task CollectAllAsync(AuthHost host, TestBrowser browser, List<string> collected)
    {
        foreach (var key in RoleMatrix.InCallOrder(RoleMatrix.Expected.Keys))
        {
            collected.Add(await TextOfAsync(await AuthorizationTests.CallAsync(browser, key, host)));
        }
    }

    /// <summary>Status, every header (Set-Cookie included) and the body, as a client would see them.</summary>
    private static async Task<string> TextOfAsync(HttpResponseMessage response) =>
        $"{(int)response.StatusCode}\n{response.Headers}\n{response.Content.Headers}\n{await response.Content.ReadAsStringAsync()}";

    private static void AssertFlag(string cookie, string flag) =>
        Assert.True(cookie.Split(';').Any(p => p.Trim().Equals(flag, StringComparison.OrdinalIgnoreCase)), $"{flag} missing in: {cookie[..cookie.IndexOf('=')]}");

    private static string Placeholder(string dir, string name)
    {
        var path = Path.Combine(dir, name);
        File.WriteAllText(path, "placeholder");
        return path;
    }

    private sealed class ExplodingHasher : IPasswordHasher<User>
    {
        public const string Message = "boom-internal-detail-7731";

        public string HashPassword(User user, string password) => throw new InvalidOperationException(Message);

        public PasswordVerificationResult VerifyHashedPassword(User user, string hashedPassword, string providedPassword) =>
            throw new InvalidOperationException(Message);
    }
}
