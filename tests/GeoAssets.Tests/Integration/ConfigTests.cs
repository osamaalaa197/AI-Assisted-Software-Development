using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GeoAssets.Api.Shared.Domain;
using GeoAssets.Tests.Integration.Auth;
using static GeoAssets.Tests.Integration.Categories.CategoryHost;

namespace GeoAssets.Tests.Integration;

/// <summary>TC-036 (support) — GET /api/config gives the signed-in SPA the tile URL from configuration (T-09 Q1, ADR-006).</summary>
[Collection(PostGisCollection.Name)]
public class ConfigTests(PostGisFixture db)
{
    [Fact]
    public async Task TC036_Config_ReturnsTheConfiguredTileUrl_ToASignedInUser()
    {
        using var host = await AuthHost.StartAsync(db);
        using var viewer = await SignedInAsync(host, UserRoles.Viewer);

        var response = await viewer.GetAsync("/api/config");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(ApiFactory.DefaultTileUrl, body.GetProperty("tileUrl").GetString());
    }

    [Fact]
    public async Task TC036_Config_Returns401_WithoutASession()
    {
        using var host = await AuthHost.StartAsync(db);

        var response = await host.Browser().GetAsync("/api/config");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
