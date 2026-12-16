using System.Net;
using Testcontainers.PostgreSql;

namespace GeoAssets.Tests.Integration;

/// <summary>TC-073 (partial: health) — GET /api/health returns 200 only when the database connection opens.</summary>
[Collection(PostGisCollection.Name)]
public class HealthTests(PostGisFixture db)
{
    [Fact]
    public async Task TC073_Health_Returns200_WhenDatabaseConnectionOpens()
    {
        using var factory = new ApiFactory(db.ConnectionString);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task TC073_Health_Returns503_WhenDatabaseIsUnreachable()
    {
        using var factory = new ApiFactory("Host=127.0.0.1;Port=1;Database=none;Username=none;Password=none;Timeout=2");
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    // A pooled connection "opens" without reaching the server, so health must prove the database answers.
    [Fact]
    public async Task TC073_Health_Returns503_AfterDatabaseStops()
    {
        await using var own = new PostgreSqlBuilder("postgis/postgis:17-3.5").Build();
        await own.StartAsync();
        using var factory = new ApiFactory(own.GetConnectionString());
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/health")).StatusCode);

        await own.StopAsync();
        var response = await client.GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }
}
