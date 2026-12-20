using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using GeoAssets.Api.Shared.Domain;
using GeoAssets.Tests.Integration.Assets;
using GeoAssets.Tests.Integration.Auth;
using GeoAssets.Tests.Integration.Categories;
using Npgsql;
using static GeoAssets.Tests.Integration.Assets.AssetHost;
using Pt = GeoAssets.Tests.Integration.Assets.BoundaryFixtures.Pt;

namespace GeoAssets.Tests.Integration.Proximity;

/// <summary>
/// T-10 part 1 — <c>GET /assets/nearby</c> lists same-category active assets within 10 m (FR-26, R-03, ADR-008,
/// api-contract v1.5; task-specs T-10). Closes TC-040 (API), TC-041 (API), TC-042, TC-043, TC-044. Fixtures are made
/// by PostGIS <c>ST_Project</c> on the geography (asymmetric azimuths), and coordinates are sent with full precision
/// ("R"), so 9.9 m and 10.0 m are checked exactly.
/// </summary>
[Collection(PostGisCollection.Name)]
public class ProximityTests(PostGisFixture db)
{
    private const double Azimuth = 45; // a diagonal: lat and lng both move, so a swapped order finds nothing (TC-040)
    private static readonly Func<double, string> Full = v => v.ToString("R", CultureInfo.InvariantCulture);

    public sealed record NearbyItemDto(long Id, string AssetNumber, string Name, double Lat, double Lng, double DistanceM);
    public sealed record NearbyResponseDto(bool InsideKsa, List<NearbyItemDto> Nearby);

    [Fact]
    public async Task TC040_NearbyLists_AssetWithin10m_WithNumberNameAndDistance_AndAt10m_ButNotBeyond()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var street = await CreateCategoryAsync(admin);
        var origin = new Pt(RiyadhLat, RiyadhLng);
        var at99 = await ProjectAsync(host, origin, 9.9);
        // "10.0 m" (T-10 Q10, option A): PostGIS puts ST_Project(10.0) a float ulp beyond 10 m, so the fixture is 1e-7 m
        // inside the edge; the rule stays "<= 10 m" and the test proves the stored distance is within it.
        var at100 = await ProjectAsync(host, origin, 9.9999999);
        var edgeDistance = await Db.ScalarAsync<double>(host.ConnectionString,
            $"SELECT ST_Distance(ST_SetSRID(ST_MakePoint({at100.Lng.ToString("R", CultureInfo.InvariantCulture)}, {at100.Lat.ToString("R", CultureInfo.InvariantCulture)}), 4326)::geography, ST_SetSRID(ST_MakePoint({origin.Lng.ToString("R", CultureInfo.InvariantCulture)}, {origin.Lat.ToString("R", CultureInfo.InvariantCulture)}), 4326)::geography)");
        Assert.True(edgeDistance <= 10.0 && edgeDistance > 9.999, $"edge fixture distance {edgeDistance}");

        var near = await CreateAtAsync(admin, street.Id, at99);
        var edge = await CreateAtAsync(admin, street.Id, at100);

        var nearby = await NearbyOkAsync(admin, origin, street.Id);

        var byId = nearby.Nearby.ToDictionary(i => i.Id);
        Assert.Equal(2, byId.Count);
        AssertItem(byId[near.Id], near, 9.9);
        AssertItem(byId[edge.Id], edge, 10.0);
        Assert.Equal(new[] { near.Id, edge.Id }, nearby.Nearby.Select(i => i.Id).ToArray());
    }

    [Fact]
    public async Task TC040_NearbyList_OrdersByDistanceThenId_AndStopsAt20()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var street = await CreateCategoryAsync(admin);
        var origin = new Pt(RiyadhLat, RiyadhLng);

        // 21 assets, all within 10 m: the farthest one (9.9 m) must be left out.
        var created = new List<AssetDto>();
        for (var i = 0; i < 21; i++)
        {
            var distance = 1.0 + i * 0.4; // 1.0 … 9.0 m
            var point = await ProjectAsync(host, origin, distance);
            created.Add(await CreateAtAsync(admin, street.Id, point));
        }
        // Two assets at the same spot (5 m) — equal distance, so the lower id comes first.
        var tiePoint = await ProjectAsync(host, origin, 5.0);
        var tieFirst = await CreateAtAsync(admin, street.Id, tiePoint);
        var tieSecond = await CreateAtAsync(admin, street.Id, tiePoint);

        var nearby = await NearbyOkAsync(admin, origin, street.Id);

        Assert.Equal(20, nearby.Nearby.Count);
        var distances = nearby.Nearby.Select(i => i.DistanceM).ToArray();
        Assert.Equal(distances.OrderBy(d => d).ToArray(), distances);
        var ids = nearby.Nearby.Select(i => i.Id).ToHashSet();
        Assert.DoesNotContain(created[^1].Id, ids); // the farthest (9.0 m) is cut by the cap
        Assert.Contains(tieFirst.Id, ids);
        Assert.Contains(tieSecond.Id, ids);
        var tieOrder = nearby.Nearby.Where(i => i.Id == tieFirst.Id || i.Id == tieSecond.Id).Select(i => i.Id).ToArray();
        Assert.Equal(new[] { tieFirst.Id, tieSecond.Id }, tieOrder);
    }

    [Fact]
    public async Task TC041_SameCoordinates_AreAllowed_AndListedAt0m()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var street = await CreateCategoryAsync(admin);
        var origin = new Pt(RiyadhLat, RiyadhLng);
        var existing = await CreateAtAsync(admin, street.Id, origin);

        // POST onto the exact coordinates of a same-category asset: a warning only, so 201.
        var posted = await CreateAtAsync(admin, street.Id, origin);
        Assert.NotEqual(existing.Id, posted.Id);

        // PUT moves another asset onto the same exact coordinates: 200.
        var other = await ProjectAsync(host, origin, 7.0);
        var movable = await CreateAtAsync(admin, street.Id, other);
        var fetched = await GetAsync(admin, movable.Id);
        var put = await PutAsync(admin, movable.Id, Form(
            name: movable.Name, categoryId: street.Id.ToString(), status: AssetStatuses.Good,
            lat: Full(origin.Lat), lng: Full(origin.Lng), version: fetched.Version.ToString()));
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);

        var nearby = await NearbyOkAsync(admin, origin, street.Id);
        var zeroMetre = nearby.Nearby.Where(i => i.Id == existing.Id || i.Id == posted.Id || i.Id == movable.Id).ToList();
        Assert.Equal(3, zeroMetre.Count);
        Assert.All(zeroMetre, i => Assert.Equal(0, i.DistanceM));
    }

    [Fact]
    public async Task TC042_AssetOfAnotherCategory_Within10m_IsNotListed()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var street = await CreateCategoryAsync(admin);
        var tree = await CreateCategoryAsync(admin);
        var origin = new Pt(RiyadhLat, RiyadhLng);
        var treeAsset = await CreateAtAsync(admin, tree.Id, await ProjectAsync(host, origin, 5.0));

        var nearby = await NearbyOkAsync(admin, origin, street.Id);

        Assert.DoesNotContain(nearby.Nearby, i => i.Id == treeAsset.Id);
        Assert.Empty(nearby.Nearby);
    }

    [Fact]
    public async Task TC043_ArchivedAsset_Within10m_IsNotListed()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var street = await CreateCategoryAsync(admin);
        var origin = new Pt(RiyadhLat, RiyadhLng);
        var archived = await CreateAtAsync(admin, street.Id, await ProjectAsync(host, origin, 5.0));
        // Archiving is T-11's endpoint; this sets the same columns directly (is_archived, archived_at).
        await ArchiveDirectlyAsync(host, archived.Id);

        var nearby = await NearbyOkAsync(admin, origin, street.Id);

        Assert.DoesNotContain(nearby.Nearby, i => i.Id == archived.Id);
        Assert.Empty(nearby.Nearby);
    }

    [Fact]
    public async Task TC044_AssetAt10_1m_And_11m_IsNotListed()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var street = await CreateCategoryAsync(admin);
        var origin = new Pt(RiyadhLat, RiyadhLng);
        var at101 = await CreateAtAsync(admin, street.Id, await ProjectAsync(host, origin, 10.1));
        var at11 = await CreateAtAsync(admin, street.Id, await ProjectAsync(host, origin, 11.0));

        var nearby = await NearbyOkAsync(admin, origin, street.Id);

        Assert.DoesNotContain(nearby.Nearby, i => i.Id == at101.Id || i.Id == at11.Id);
        Assert.Empty(nearby.Nearby);
    }

    // ---- helpers ------------------------------------------------------------------------------------

    private static void AssertItem(NearbyItemDto item, AssetDto asset, double expectedDistance)
    {
        Assert.Equal(asset.AssetNumber, item.AssetNumber);
        Assert.Equal(asset.Name, item.Name);
        Assert.Equal(asset.Lat, item.Lat);
        Assert.Equal(asset.Lng, item.Lng);
        Assert.InRange(item.DistanceM, expectedDistance - 0.05, expectedDistance + 0.05); // 0.1 m precision
    }

    private static async Task<Pt> ProjectAsync(AuthHost host, Pt origin, double metres) =>
        await BoundaryFixtures.ProjectAsync(host.ConnectionString, origin.Lat, origin.Lng, metres, Azimuth);

    private static async Task<AssetDto> CreateAtAsync(TestBrowser admin, int categoryId, Pt point)
    {
        var response = await PostAsync(admin, Form(
            name: Unique("Street light"), categoryId: categoryId.ToString(), status: AssetStatuses.Good,
            lat: Full(point.Lat), lng: Full(point.Lng)));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AssetDto>())!;
    }

    private static async Task<NearbyResponseDto> NearbyOkAsync(TestBrowser admin, Pt origin, int categoryId)
    {
        var response = await NearbyAsync(admin, Full(origin.Lat), Full(origin.Lng), categoryId.ToString());
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = (await response.Content.ReadFromJsonAsync<NearbyResponseDto>())!;
        Assert.True(body.InsideKsa);
        return body;
    }

    private static async Task ArchiveDirectlyAsync(AuthHost host, long id)
    {
        await using var connection = new NpgsqlConnection(host.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            "UPDATE assets SET is_archived = true, archived_at = now() WHERE id = @id", connection);
        command.Parameters.AddWithValue("id", id);
        await command.ExecuteNonQueryAsync();
    }
}
