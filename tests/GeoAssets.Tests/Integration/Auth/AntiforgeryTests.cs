using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace GeoAssets.Tests.Integration.Auth;

/// <summary>
/// T-04 part 3 — TC-010: double-submit antiforgery (ADR-007 RV-SEC-03). <c>XSRF-TOKEN</c> cookie + <c>X-XSRF-TOKEN</c>
/// header on every write; tokens are bound to the signed-in user, so sign-in issues a fresh one. Rejection is
/// 400 <c>ANTIFORGERY_INVALID</c> (T-04 Q1). <c>POST /auth/logout</c> is the write used here (JSON and multipart).
/// </summary>
[Collection(PostGisCollection.Name)]
public class AntiforgeryTests(PostGisFixture db)
{
    [Fact]
    public async Task TC010_AntiforgeryEndpoint_IsAnonymous_AndIssuesAReadableXsrfTokenCookie()
    {
        using var host = await AuthHost.StartAsync(db);
        using var browser = host.Browser();

        var response = await browser.FetchAntiforgeryAsync();

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.False(string.IsNullOrEmpty(browser.Cookie("XSRF-TOKEN")));
    }

    [Fact]
    public async Task TC010_Write_WithoutToken_IsRejected_AndTheSessionStays()
    {
        using var host = await AuthHost.StartAsync(db);
        var user = await host.CreateUserAsync();
        using var browser = host.Browser();
        await browser.SignInAsync(user);
        browser.SendAntiforgeryHeader = false;

        var response = await browser.SignOutAsync();

        await AssertAntiforgeryRejectedAsync(response);
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task TC010_Write_WithATokenIssuedBeforeSignIn_IsRejected()
    {
        using var host = await AuthHost.StartAsync(db);
        var user = await host.CreateUserAsync();
        using var browser = host.Browser();
        await browser.FetchAntiforgeryAsync();
        var anonymousToken = browser.Cookie("XSRF-TOKEN")!;
        await browser.SignInAsync(user);
        browser.AntiforgeryTokenOverride = anonymousToken;

        await AssertAntiforgeryRejectedAsync(await browser.SignOutAsync());
    }

    [Fact]
    public async Task TC010_Write_WithAnotherUsersToken_IsRejected()
    {
        using var host = await AuthHost.StartAsync(db);
        var alice = await host.CreateUserAsync();
        var bob = await host.CreateUserAsync();
        using var aliceBrowser = host.Browser();
        using var bobBrowser = host.Browser();
        await aliceBrowser.SignInAsync(alice);
        await bobBrowser.SignInAsync(bob);
        bobBrowser.AntiforgeryTokenOverride = aliceBrowser.Cookie("XSRF-TOKEN");

        await AssertAntiforgeryRejectedAsync(await bobBrowser.SignOutAsync());
    }

    [Fact]
    public async Task TC010_TokenFromTheLoginResponse_IsAccepted()
    {
        using var host = await AuthHost.StartAsync(db);
        var user = await host.CreateUserAsync();
        using var browser = host.Browser();
        await browser.FetchAntiforgeryAsync();
        var before = browser.Cookie("XSRF-TOKEN");

        await browser.SignInAsync(user);

        Assert.NotEqual(before, browser.Cookie("XSRF-TOKEN")); // a fresh, user-bound token
        Assert.Equal(HttpStatusCode.NoContent, (await browser.SignOutAsync()).StatusCode);
    }

    [Fact]
    public async Task TC010_TokenFromTheAntiforgeryEndpoint_AfterSignIn_IsAccepted()
    {
        using var host = await AuthHost.StartAsync(db);
        var user = await host.CreateUserAsync();
        using var browser = host.Browser();
        await browser.SignInAsync(user);

        await browser.FetchAntiforgeryAsync();

        Assert.Equal(HttpStatusCode.NoContent, (await browser.SignOutAsync()).StatusCode);
    }

    [Fact]
    public async Task TC010_MultipartWrite_WithTheHeaderToken_IsAccepted_AndWithoutIsRejected()
    {
        using var host = await AuthHost.StartAsync(db);
        var user = await host.CreateUserAsync();
        using var browser = host.Browser();
        await browser.SignInAsync(user);

        browser.SendAntiforgeryHeader = false;
        await AssertAntiforgeryRejectedAsync(await browser.SendAsync(MultipartLogout()));
        browser.SendAntiforgeryHeader = true;
        var accepted = await browser.SendAsync(MultipartLogout());

        Assert.Equal(HttpStatusCode.NoContent, accepted.StatusCode);
    }

    [Fact]
    public async Task TC010_Login_IsExemptFromTheToken()
    {
        using var host = await AuthHost.StartAsync(db);
        var user = await host.CreateUserAsync();
        using var browser = host.Browser();
        browser.SendAntiforgeryHeader = false;

        Assert.Equal(HttpStatusCode.NoContent, (await browser.SignInAsync(user.Username, user.Password)).StatusCode);
    }

    private static HttpRequestMessage MultipartLogout()
    {
        var form = new MultipartFormDataContent { { new StringContent("value"), "field" } };
        return new HttpRequestMessage(HttpMethod.Post, "/api/auth/logout") { Content = form };
    }

    private static async Task AssertAntiforgeryRejectedAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("ANTIFORGERY_INVALID", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
    }
}
