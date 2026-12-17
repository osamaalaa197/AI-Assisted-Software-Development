using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace GeoAssets.Tests.Integration.Auth;

/// <summary>
/// T-04 part 3 — TC-009: failure counter in <c>login_failures</c> per username (citext) + client IP, sliding 15 min,
/// 5 failures → 429 for that pair only; 20 requests per client per minute (rate limiter); client address after
/// ForwardedHeaders from configured proxies only (T-04 Q3, Q5). Plus the login Origin check (T-04 Q2).
/// </summary>
[Collection(PostGisCollection.Name)]
public class ThrottleTests(PostGisFixture db)
{
    [Fact]
    public async Task TC009_FiveFailures_InAnyLetterCase_FromOneClient_Return429_EvenForTheRightPassword()
    {
        using var host = await AuthHost.StartAsync(db);
        var user = await host.CreateUserAsync(username: "Admin" + Suffix());
        using var browser = host.Browser("203.0.113.10");

        foreach (var typed in new[] { user.Username, user.Username.ToUpperInvariant(), user.Username.ToLowerInvariant(), user.Username, user.Username.ToUpperInvariant() })
        {
            await SignInTests.AssertInvalidCredentialsAsync(await browser.SignInAsync(typed, "wrong-password"));
        }
        var before = host.Hasher.Verifications;
        var sixth = await browser.SignInAsync(user.Username, user.Password);

        await AssertTooManyAttemptsAsync(sixth);
        Assert.Equal(before, host.Hasher.Verifications); // refused before any password check
    }

    [Fact]
    public async Task TC009_SameUsername_StillSignsIn_FromAnotherClient()
    {
        using var host = await AuthHost.StartAsync(db);
        var user = await host.CreateUserAsync();
        using var attacker = host.Browser("203.0.113.20");
        using var owner = host.Browser("203.0.113.21");
        for (var i = 0; i < 5; i++) await attacker.SignInAsync(user.Username, "wrong-password");
        await AssertTooManyAttemptsAsync(await attacker.SignInAsync(user.Username, user.Password));

        var ownSignIn = await owner.SignInAsync(user.Username, user.Password);

        Assert.Equal(HttpStatusCode.NoContent, ownSignIn.StatusCode); // no account lock-out (RV-SEC-29)
    }

    [Fact]
    public async Task TC009_RefusedRequests_AreNotCounted_AndTheWindowSlides()
    {
        using var host = await AuthHost.StartAsync(db);
        var user = await host.CreateUserAsync();
        using var browser = host.Browser("203.0.113.30");
        for (var i = 0; i < 5; i++) await browser.SignInAsync(user.Username, "wrong-password");
        host.Clock.Advance(TimeSpan.FromMinutes(5));
        await AssertTooManyAttemptsAsync(await browser.SignInAsync(user.Username, "wrong-password"));
        Assert.Equal(5L, await CountFailuresAsync(host, user.Username));

        host.Clock.Advance(TimeSpan.FromMinutes(10) + TimeSpan.FromSeconds(1));
        var afterWindow = await browser.SignInAsync(user.Username, user.Password);

        Assert.Equal(HttpStatusCode.NoContent, afterWindow.StatusCode);
        Assert.Equal(0L, await CountFailuresAsync(host, user.Username)); // old rows purged, success cleared the pair
    }

    [Fact]
    public async Task TC009_Success_ClearsTheFailuresOfThatPair()
    {
        using var host = await AuthHost.StartAsync(db);
        var user = await host.CreateUserAsync();
        using var browser = host.Browser("203.0.113.40");
        for (var i = 0; i < 4; i++) await browser.SignInAsync(user.Username, "wrong-password");

        await browser.SignInAsync(user);
        for (var i = 0; i < 4; i++) await SignInTests.AssertInvalidCredentialsAsync(await browser.SignInAsync(user.Username, "wrong-password"));

        Assert.Equal(4L, await CountFailuresAsync(host, user.Username));
    }

    [Fact]
    public async Task TC009_BlankUsername_IsNotCounted()
    {
        using var host = await AuthHost.StartAsync(db);
        using var browser = host.Browser("203.0.113.50");
        var before = await Db.ScalarAsync<long>(host.ConnectionString, "SELECT count(*) FROM login_failures WHERE client_ip = '203.0.113.50'");

        await browser.SignInAsync("", "some-password");

        Assert.Equal(before, await Db.ScalarAsync<long>(host.ConnectionString, "SELECT count(*) FROM login_failures WHERE client_ip = '203.0.113.50'"));
    }

    [Fact]
    public async Task TC009_TwentyRequestsPerMinute_FromOneClient_ThenTheNextIs429_ForThatClientOnly()
    {
        using var host = await AuthHost.StartAsync(db);
        var user = await host.CreateUserAsync();
        using var flooder = host.Browser("203.0.113.60");
        using var other = host.Browser("203.0.113.61");

        for (var i = 0; i < 20; i++)
        {
            // Different usernames: only the rate limiter can refuse these.
            await SignInTests.AssertInvalidCredentialsAsync(await flooder.SignInAsync("nobody" + Suffix(), "wrong-password"));
        }
        var twentyFirst = await flooder.SignInAsync(user.Username, user.Password);

        await AssertTooManyAttemptsAsync(twentyFirst);
        Assert.Equal(HttpStatusCode.NoContent, (await other.SignInAsync(user.Username, user.Password)).StatusCode);
    }

    [Fact]
    public async Task TC009_ForwardedFor_IsIgnored_WithoutConfiguredProxies()
    {
        using var host = await AuthHost.StartAsync(db);
        var user = await host.CreateUserAsync();
        using var browser = host.Browser("203.0.113.70");

        for (var i = 0; i < 5; i++)
        {
            await browser.SendAsync(LoginWithForwardedFor(user.Username, "wrong-password", $"198.51.100.{i + 1}"));
        }
        var spoofed = await browser.SendAsync(LoginWithForwardedFor(user.Username, user.Password, "198.51.100.99"));

        await AssertTooManyAttemptsAsync(spoofed); // a client cannot pick a new address with a header
    }

    [Fact]
    public async Task TC009_ForwardedFor_IsUsed_FromAConfiguredProxy()
    {
        using var host = await AuthHost.StartAsync(db, settings: new Dictionary<string, string?>
        {
            ["ForwardedHeaders:KnownProxies"] = "203.0.113.80, 203.0.113.81",
        });
        var user = await host.CreateUserAsync();
        using var proxy = host.Browser("203.0.113.80");

        for (var i = 0; i < 5; i++) await proxy.SendAsync(LoginWithForwardedFor(user.Username, "wrong-password", "198.51.100.1"));
        var blocked = await proxy.SendAsync(LoginWithForwardedFor(user.Username, user.Password, "198.51.100.1"));
        var otherClient = await proxy.SendAsync(LoginWithForwardedFor(user.Username, user.Password, "198.51.100.2"));

        await AssertTooManyAttemptsAsync(blocked);
        Assert.Equal(HttpStatusCode.NoContent, otherClient.StatusCode);
        Assert.Equal(5L, await Db.ScalarAsync<long>(host.ConnectionString,
            $"SELECT count(*) FROM login_failures WHERE client_ip = '198.51.100.1' AND username_norm = '{user.Username}'"));
    }

    [Fact]
    public void TC009_App_RefusesToStart_WhenAKnownProxyIsNotAnIpAddress()
    {
        using var factory = new ApiFactory(db.ConnectionString, settings: new Dictionary<string, string?>
        {
            ["ForwardedHeaders:KnownProxies"] = "203.0.113.1, proxy.example",
        });

        var error = Assert.ThrowsAny<InvalidOperationException>(() => factory.CreateClient());

        Assert.Contains("ForwardedHeaders__KnownProxies", error.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("https://evil.example")]
    [InlineData("http://localhost")]
    [InlineData("null")]
    public async Task TC010_Login_WithoutTheAppsOrigin_Returns403_WithoutCheckingThePassword(string? origin)
    {
        using var host = await AuthHost.StartAsync(db);
        var user = await host.CreateUserAsync();
        using var browser = host.Browser("203.0.113.90");
        browser.OriginHeader = origin;
        var before = host.Hasher.Verifications;

        var response = await browser.SignInAsync(user.Username, user.Password);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("FORBIDDEN", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
        Assert.Equal(before, host.Hasher.Verifications);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/auth/me")).StatusCode);
    }

    internal static async Task AssertTooManyAttemptsAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("TOO_MANY_ATTEMPTS", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
        Assert.True(response.Headers.RetryAfter?.Delta > TimeSpan.Zero, "Retry-After in seconds");
    }

    private static HttpRequestMessage LoginWithForwardedFor(string username, string password, string forwardedFor)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login") { Content = JsonContent.Create(new { username, password }) };
        request.Headers.Add("X-Forwarded-For", forwardedFor);
        return request;
    }

    private static Task<long> CountFailuresAsync(AuthHost host, string username) =>
        Db.ScalarAsync<long>(host.ConnectionString, $"SELECT count(*) FROM login_failures WHERE username_norm = '{username}'");

    private static string Suffix() => Guid.NewGuid().ToString("N")[..8];
}
