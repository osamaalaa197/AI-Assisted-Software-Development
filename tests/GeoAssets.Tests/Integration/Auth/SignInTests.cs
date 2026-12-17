using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GeoAssets.Api.Shared.Domain;

namespace GeoAssets.Tests.Integration.Auth;

/// <summary>
/// T-04 part 1 — sign-in, sign-out and "me" through the custom Identity user store (ADR-007 v2.2).
/// TC-001 (part: API), TC-002, TC-003, TC-004 (sign-in of the seeded admin); input limits of T-04 Q5 (D-46).
/// </summary>
[Collection(PostGisCollection.Name)]
public class SignInTests(PostGisFixture db)
{
    [Fact]
    public async Task TC001_ActiveUser_UsernameInAnotherLetterCase_SignsIn_AndMeReturnsTheUser()
    {
        using var host = await AuthHost.StartAsync(db);
        var user = await host.CreateUserAsync(UserRoles.Viewer, username: "Field.Worker" + Suffix());
        using var browser = host.Browser();

        var signIn = await browser.SignInAsync(user.Username.ToUpperInvariant(), user.Password);
        var me = await browser.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.NoContent, signIn.StatusCode);
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        var body = await me.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(user.Id, body.GetProperty("id").GetInt32());
        Assert.Equal("Full " + user.Username, body.GetProperty("fullName").GetString());
        Assert.Equal(user.Username, body.GetProperty("username").GetString()); // as stored, not as typed
        Assert.Equal("VIEWER", body.GetProperty("role").GetString());
    }

    [Fact]
    public async Task TC001_ArabicUsername_SignsIn()
    {
        using var host = await AuthHost.StartAsync(db);
        var user = await host.CreateUserAsync(username: "مستخدم_" + Suffix());
        using var browser = host.Browser();

        var signIn = await browser.SignInAsync(user.Username, user.Password);

        Assert.Equal(HttpStatusCode.NoContent, signIn.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task TC002_PasswordInAnotherLetterCase_IsRejected_WithInvalidCredentials_AndOneHasherCall()
    {
        using var host = await AuthHost.StartAsync(db);
        var user = await host.CreateUserAsync();
        using var browser = host.Browser();

        var (response, verifications) = await CountAsync(host, () => browser.SignInAsync(user.Username, user.Password.ToUpperInvariant()));

        await AssertInvalidCredentialsAsync(response);
        Assert.Equal(1, verifications);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task TC002_UnknownUsername_WrongPassword_AndInactiveUser_GetTheSameResponse_WithOneHasherCallEach()
    {
        using var host = await AuthHost.StartAsync(db);
        var active = await host.CreateUserAsync();
        var inactive = await host.CreateUserAsync(active: false);
        using var browser = host.Browser();

        var unknown = await CountAsync(host, () => browser.SignInAsync("nobody" + Suffix(), "whatever-password"));
        var wrong = await CountAsync(host, () => browser.SignInAsync(active.Username, "wrong-password"));
        var deactivated = await CountAsync(host, () => browser.SignInAsync(inactive.Username, inactive.Password));

        foreach (var (response, verifications) in new[] { unknown, wrong, deactivated })
        {
            await AssertInvalidCredentialsAsync(response);
            Assert.Equal(1, verifications); // equal cost: one PBKDF2 verification on every path (ADR-007 v2.2)
        }
        var bodies = new[] { unknown, wrong, deactivated }.Select(r => r.Response.Content.ReadAsStringAsync().Result).Distinct();
        Assert.Single(bodies);
    }

    [Fact]
    public async Task TC003_DeactivatedUser_WithCorrectPassword_GetsTheGenericMessage_AndNoSession()
    {
        using var host = await AuthHost.StartAsync(db);
        var user = await host.CreateUserAsync(active: false);
        using var browser = host.Browser();

        var response = await browser.SignInAsync(user.Username, user.Password);

        await AssertInvalidCredentialsAsync(response);
        Assert.False(response.Headers.Contains("Set-Cookie") &&
                     response.Headers.GetValues("Set-Cookie").Any(c => c.StartsWith(".AspNetCore.Identity.Application=", StringComparison.Ordinal)));
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task TC004_FirstAdminFromSettings_SignsIn_AsAdmin()
    {
        using var host = await AuthHost.StartAsync(db);
        using var browser = host.Browser(clientIp: "198.51.100.4");

        var signIn = await browser.SignInAsync(ApiFactory.AdminUsername, ApiFactory.AdminPassword);
        var me = await (await browser.GetAsync("/api/auth/me")).Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.NoContent, signIn.StatusCode);
        Assert.Equal(ApiFactory.AdminUsername, me.GetProperty("username").GetString());
        Assert.Equal("ADMIN", me.GetProperty("role").GetString());
    }

    [Theory]
    [InlineData("", "some-password")]
    [InlineData("someone", "")]
    [InlineData(null, null)]
    [InlineData("x123456789x123456789x123456789x123456789x123456789x", "some-password")] // 51 characters
    public async Task TC002_InvalidInput_GetsInvalidCredentials_WithOneHasherCall(string? username, string? password)
    {
        using var host = await AuthHost.StartAsync(db);
        using var browser = host.Browser();

        var (response, verifications) = await CountAsync(host, () => browser.PostJsonAsync("/api/auth/login", new { username, password }));

        await AssertInvalidCredentialsAsync(response);
        Assert.Equal(1, verifications);
    }

    [Fact]
    public async Task TC002_PasswordLongerThan128_GetsInvalidCredentials_WithoutHashing()
    {
        using var host = await AuthHost.StartAsync(db);
        var user = await host.CreateUserAsync();
        using var browser = host.Browser();

        var (response, verifications) = await CountAsync(host, () => browser.SignInAsync(user.Username, new string('a', 129)));

        await AssertInvalidCredentialsAsync(response);
        Assert.Equal(0, verifications);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[1,2]")]
    [InlineData("{\"username\": 5}")]
    public async Task TC002_MalformedBody_GetsInvalidCredentials(string body)
    {
        using var host = await AuthHost.StartAsync(db);
        using var browser = host.Browser();

        var response = await browser.SendAsync(new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json"),
        });

        await AssertInvalidCredentialsAsync(response);
    }

    [Fact]
    public async Task TC001_SignOut_EndsTheSession_ForThisBrowser()
    {
        using var host = await AuthHost.StartAsync(db);
        var user = await host.CreateUserAsync();
        using var browser = host.Browser();
        await browser.SignInAsync(user);
        await browser.FetchAntiforgeryAsync();

        var signOut = await browser.SignOutAsync();

        Assert.Equal(HttpStatusCode.NoContent, signOut.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/auth/me")).StatusCode);
    }

    internal static async Task AssertInvalidCredentialsAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("INVALID_CREDENTIALS", problem.GetProperty("code").GetString());
        Assert.Equal(400, problem.GetProperty("status").GetInt32());
    }

    private static async Task<(HttpResponseMessage Response, int Verifications)> CountAsync(
        AuthHost host, Func<Task<HttpResponseMessage>> send)
    {
        var before = host.Hasher.Verifications;
        var response = await send();
        return (response, host.Hasher.Verifications - before);
    }

    private static string Suffix() => Guid.NewGuid().ToString("N")[..8];
}
