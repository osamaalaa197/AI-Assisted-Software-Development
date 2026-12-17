using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace GeoAssets.Tests.Integration.Auth;

/// <summary>
/// Deny by default (TC-007/TC-008, ADR-007 RV-SEC-18) next to the SPA served by the API (T-03 Q1): the built files,
/// <c>index.html</c> and client routes load without a session; unknown <c>/api</c> paths never get the SPA and stay
/// protected (401 without a session, 404 with one). A temporary web root stands in for <c>wwwroot</c> when web/ is not built.
/// </summary>
[Collection(PostGisCollection.Name)]
public sealed class SpaHostingTests(PostGisFixture db) : IDisposable
{
    private const string Marker = "<!-- geoassets-spa-test -->";
    private readonly string _webRoot = CreateWebRoot();

    public void Dispose() => Directory.Delete(_webRoot, recursive: true);

    [Theory]
    [InlineData("/")]
    [InlineData("/index.html")]
    [InlineData("/login")]
    [InlineData("/assets/42/edit")]
    [InlineData("/assets/app-test.js")]
    public async Task TC007_SpaFilesIndexAndClientRoutes_AreServedWithoutASession(string path)
    {
        using var host = await StartAsync();
        using var anonymous = host.Browser();

        var response = await anonymous.GetAsync(path);

        // The built SPA (when web/ was built into wwwroot) or the test web root answers — either way without a session.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var isScript = path.EndsWith(".js", StringComparison.Ordinal);
        Assert.Equal(isScript ? "text/javascript" : "text/html", response.Content.Headers.ContentType?.MediaType);
        if (!isScript) Assert.Contains("<html", await response.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("frame-ancestors 'none'", string.Join(",", response.Headers.GetValues("Content-Security-Policy")));
    }

    [Fact]
    public async Task TC008_UnknownApiPath_Returns401WithoutASession_And404WithOne_NeverTheSpa()
    {
        using var host = await StartAsync();
        var user = await host.CreateUserAsync();
        using var anonymous = host.Browser();
        using var signedIn = host.Browser();
        await signedIn.SignInAsync(user);

        var refused = await anonymous.GetAsync("/api/no-such-path");
        var notFound = await signedIn.GetAsync("/api/no-such-path");

        Assert.Equal(HttpStatusCode.Unauthorized, refused.StatusCode);
        Assert.Equal("UNAUTHENTICATED", (await refused.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
        Assert.Equal(HttpStatusCode.NotFound, notFound.StatusCode);
        Assert.DoesNotContain(Marker, await notFound.Content.ReadAsStringAsync());
    }

    private Task<AuthHost> StartAsync() =>
        AuthHost.StartAsync(db, settings: new Dictionary<string, string?> { ["webroot"] = _webRoot });

    private static string CreateWebRoot()
    {
        var root = Directory.CreateTempSubdirectory("geoassets-wwwroot-").FullName;
        File.WriteAllText(Path.Combine(root, "index.html"), $"<!doctype html><html><body>{Marker}</body></html>");
        Directory.CreateDirectory(Path.Combine(root, "assets"));
        File.WriteAllText(Path.Combine(root, "assets", "app-test.js"), "console.log('spa-test-script');");
        return root;
    }
}
