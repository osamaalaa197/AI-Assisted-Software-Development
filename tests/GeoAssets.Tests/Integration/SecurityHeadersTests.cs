using System.Net;

namespace GeoAssets.Tests.Integration;

/// <summary>
/// TC-067 (part: response headers incl. HSTS) — CSP exactly as ADR-006 §CSP details with the tile
/// origin from Map__TileUrl, nosniff, Referrer-Policy, HSTS on hosts other than localhost.
/// Cookie flags and photo headers are checked by the tasks that add them.
/// </summary>
/// The app migrates and seeds before serving (task-specs T-02 Q2), so these run on the PostGIS fixture.
[Collection(PostGisCollection.Name)]
public class SecurityHeadersTests(PostGisFixture db)
{
    // Settings are checked before the database is reached, so a refused start needs no database.
    private const string NoDatabase = "Host=127.0.0.1;Port=1;Database=none;Username=none;Password=none;Timeout=2";

    [Fact]
    public async Task TC067_Csp_IsExactlyAsAdr006_WithTheConfiguredTileOrigin()
    {
        var response = await GetAsync("https://geoassets.test", "/api/health");

        Assert.Equal(
            "default-src 'self'; img-src 'self' data: https://tile.openstreetmap.org; style-src 'self'; " +
            "script-src 'self'; frame-ancestors 'none'; base-uri 'none'; form-action 'self'",
            Header(response, "Content-Security-Policy"));
    }

    [Fact]
    public async Task TC067_Csp_ImgSrc_FollowsMapTileUrl_IncludingPort()
    {
        var settings = new Dictionary<string, string?> { ["Map:TileUrl"] = "http://localhost:8099/tiles/{z}/{x}/{y}.png" };

        var response = await GetAsync("https://geoassets.test", "/api/health", settings);

        Assert.Contains("img-src 'self' data: http://localhost:8099;", Header(response, "Content-Security-Policy"));
    }

    [Fact]
    public async Task TC067_NosniffAndReferrerPolicy_ArePresent()
    {
        var response = await GetAsync("https://geoassets.test", "/api/health");

        Assert.Equal("nosniff", Header(response, "X-Content-Type-Options"));
        Assert.Equal("strict-origin-when-cross-origin", Header(response, "Referrer-Policy"));
    }

    [Fact]
    public async Task TC067_Hsts_IsSent_WhenHostIsNotLocalhost()
    {
        var response = await GetAsync("https://geoassets.test", "/api/health");

        Assert.StartsWith("max-age=", Header(response, "Strict-Transport-Security"));
    }

    [Fact]
    public async Task TC067_Hsts_IsNotSent_ForLocalhost()
    {
        var response = await GetAsync("https://localhost", "/api/health");

        Assert.False(response.Headers.Contains("Strict-Transport-Security"));
    }

    [Fact]
    public async Task TC067_Headers_ArePresent_OnErrorResponses()
    {
        var response = await GetAsync("https://geoassets.test", "/api/no-such-path");

        // Other paths belong to the SPA (T-03); an unknown API path without a session is refused by deny by default
        // (ADR-007 FallbackPolicy, T-04) — 401, still with every security header.
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains("frame-ancestors 'none'", Header(response, "Content-Security-Policy"));
        Assert.Equal("nosniff", Header(response, "X-Content-Type-Options"));
        Assert.Equal("strict-origin-when-cross-origin", Header(response, "Referrer-Policy"));
        Assert.True(response.Headers.Contains("Strict-Transport-Security"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not a url")]
    [InlineData("ftp://tiles.example/{z}/{x}/{y}.png")]
    public void TC067_App_RefusesToStart_WithoutAValidMapTileUrl(string tileUrl)
    {
        using var factory = new ApiFactory(NoDatabase, settings: new Dictionary<string, string?> { ["Map:TileUrl"] = tileUrl });

        var error = Assert.ThrowsAny<InvalidOperationException>(() => factory.CreateClient());

        Assert.Contains("Map__TileUrl", error.Message);
    }

    private async Task<HttpResponseMessage> GetAsync(
        string baseAddress, string path, IReadOnlyDictionary<string, string?>? settings = null)
    {
        using var factory = new ApiFactory(db.ConnectionString, settings: settings);
        using var client = factory.CreateClient(new() { BaseAddress = new Uri(baseAddress) });
        return await client.GetAsync(path);
    }

    private static string Header(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out var values) ? string.Join(",", values) : "";
}
