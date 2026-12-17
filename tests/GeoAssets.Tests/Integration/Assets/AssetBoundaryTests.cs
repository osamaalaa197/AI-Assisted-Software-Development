using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GeoAssets.Api.Shared;
using GeoAssets.Api.Shared.Domain;
using GeoAssets.Tests.Integration.Auth;
using static GeoAssets.Tests.Integration.Assets.AssetHost;

namespace GeoAssets.Tests.Integration.Assets;

/// <summary>
/// T-08 part 2 — the boundary on the server (TC-038) and the coordinate cases of TC-077. Every fixture is asserted
/// against the pinned boundary loaded in PostGIS before it is sent to POST, PUT and <c>GET /assets/nearby</c>.
/// </summary>
[Collection(PostGisCollection.Name)]
public class AssetBoundaryTests(PostGisFixture db)
{
    private sealed record PointCase(string Label, double Lat, double Lng, bool Inside);

    private static readonly PointCase[] FixedPoints =
    [
        new("Riyadh", 24.7136, 46.6753, true),
        new("Jeddah", 21.4858, 39.1925, true),
        new("Dammam", 26.4207, 50.0888, true),
        new("Farasan island", 16.7031, 42.1167, true),
        new("Red Sea", 21.0000, 38.5000, false),
        new("Amman", 31.9539, 35.9106, false),
        new("Manama", 26.2285, 50.5860, false),
        new("Kuwait City", 29.3759, 47.9774, false),
        new("Dubai", 25.2048, 55.2708, false),
        new("Riyadh with lat/lng swapped", 46.6753, 24.7136, false),
    ];

    // Largest-distance anchors of the T-02 check (data/boundary/check-result.json, rule (a)).
    private static readonly (string Iso, double Lat, double Lng)[] LandBorderAnchors =
    [
        ("JOR", 29.8176, 36.7579),
        ("IRQ", 29.1420, 45.3743),
        ("KWT", 28.7161, 47.5900),
        ("QAT", 24.7443, 50.8106),
        ("ARE", 24.2540, 51.5807),
        ("OMN", 22.2128, 55.5273),
        ("YEM", 17.1747, 43.1519),
    ];

    [Fact]
    public async Task TC038_FixedPoints_AreAcceptedOrRefusedOnCreateEditAndNearby()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var category = await CreateCategoryAsync(admin);
        var target = await CreateAsync(admin, category.Id);

        foreach (var point in FixedPoints)
        {
            await AssertPinnedAsync(host, point);
            target = await AssertPointAsync(host, admin, category.Id, target, point);
        }
    }

    [Fact]
    public async Task TC038_PointExactlyOnBoundaryVertex_IsAccepted()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var category = await CreateCategoryAsync(admin);
        var target = await CreateAsync(admin, category.Id);
        var vertex = BoundaryFixtures.BoundaryVertex();
        var point = new PointCase("dataset boundary vertex", vertex.Lat, vertex.Lng, true);

        await AssertPinnedAsync(host, point);
        await AssertPointAsync(host, admin, category.Id, target, point);
    }

    [Fact]
    public async Task TC038_EveryLandBorder_50mInsideAccepted_50mOutsideRefused_GeneratedWithStProject()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var category = await CreateCategoryAsync(admin);
        var target = await CreateAsync(admin, category.Id);

        foreach (var (iso, anchorLat, anchorLng) in LandBorderAnchors)
        {
            var (inside, outside) = await BoundaryFixtures.NearestBorderVertexPairAsync(
                host.ConnectionString, anchorLat, anchorLng);
            var insidePoint = new PointCase($"{iso} 50 m inside border", inside.Lat, inside.Lng, true);
            var outsidePoint = new PointCase($"{iso} 50 m outside border", outside.Lat, outside.Lng, false);

            await AssertPinnedAsync(host, insidePoint);
            await AssertPinnedAsync(host, outsidePoint);
            target = await AssertPointAsync(host, admin, category.Id, target, insidePoint);
            target = await AssertPointAsync(host, admin, category.Id, target, outsidePoint);
        }
    }

    [Fact]
    public async Task TC038_LongStraightBordersIraqAndJordan_MidEdgePairs50mInOut()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var category = await CreateCategoryAsync(admin);
        var target = await CreateAsync(admin, category.Id);

        foreach (var (iso, anchorLat, anchorLng) in LandBorderAnchors.Where(a => a.Iso is "IRQ" or "JOR"))
        {
            var (inside, outside) = await BoundaryFixtures.MidEdgePairAsync(host.ConnectionString, anchorLat, anchorLng);
            var insidePoint = new PointCase($"{iso} mid-edge 50 m inside", inside.Lat, inside.Lng, true);
            var outsidePoint = new PointCase($"{iso} mid-edge 50 m outside", outside.Lat, outside.Lng, false);

            await AssertPinnedAsync(host, insidePoint);
            await AssertPinnedAsync(host, outsidePoint);
            target = await AssertPointAsync(host, admin, category.Id, target, insidePoint);
            target = await AssertPointAsync(host, admin, category.Id, target, outsidePoint);
        }
    }

    [Fact]
    public async Task TC038_CoastalAndMaritime_PierAndSeaIntoAccepted_SeaOutAndBahrainWatersRefused()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var category = await CreateCategoryAsync(admin);
        var target = await CreateAsync(admin, category.Id);

        // A point on a pier at Jeddah Islamic Port (ADR-008 v3.1 / A-02: no water exclusion).
        var pier = new PointCase("pier at Jeddah Islamic Port", 21.4834, 39.1566, true);
        await AssertPinnedAsync(host, pier);
        target = await AssertPointAsync(host, admin, category.Id, target, pier);

        // Sea-limit points: Jeddah and Farasan from the T-02 check, Dammam from the nearest boundary point.
        var dammamCity = new BoundaryFixtures.Pt(26.4207, 50.0888);
        var dammamLimit = await BoundaryFixtures.ClosestBoundaryPointAsync(host.ConnectionString, dammamCity);
        var places = new[]
        {
            ("Jeddah", new BoundaryFixtures.Pt(21.4858, 39.1925), new BoundaryFixtures.Pt(21.3467, 38.7205)),
            ("Farasan", new BoundaryFixtures.Pt(16.7031, 42.1167), new BoundaryFixtures.Pt(16.4041, 42.1500)),
            ("Dammam", dammamCity, dammamLimit),
        };
        foreach (var (name, city, limit) in places)
        {
            var (inside, outside) = await BoundaryFixtures.SeaLimitPairAsync(host.ConnectionString, city, limit);
            var insidePoint = new PointCase($"{name} sea limit 1 km inside", inside.Lat, inside.Lng, true);
            var outsidePoint = new PointCase($"{name} sea limit 1 km outside", outside.Lat, outside.Lng, false);

            await AssertPinnedAsync(host, insidePoint);
            await AssertPinnedAsync(host, outsidePoint);
            target = await AssertPointAsync(host, admin, category.Id, target, insidePoint);
            target = await AssertPointAsync(host, admin, category.Id, target, outsidePoint);
        }

        // Bahrain's waters between the two coasts.
        var bahrainWaters = new PointCase("Bahrain waters between the coasts", 26.1500, 50.4000, false);
        await AssertPinnedAsync(host, bahrainWaters);
        await AssertPointAsync(host, admin, category.Id, target, bahrainWaters);
    }

    [Fact]
    public async Task TC077_Coordinates_OnNearbyCreateAndEdit_ReturnInvalidCoordinate()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var category = await CreateCategoryAsync(admin);
        var target = await CreateAsync(admin, category.Id);
        var lat = Inv(24.7136);
        var lng = Inv(46.6753);

        (string Label, string? Lat, string? Lng, string[] Fields)[] cases =
        [
            ("missing both", null, null, ["lat", "lng"]),
            ("missing lat", null, lng, ["lat"]),
            ("missing lng", lat, null, ["lng"]),
            ("NaN lat", "NaN", lng, ["lat"]),
            ("Infinity lng", lat, "Infinity", ["lng"]),
            ("lat 91", "91", lng, ["lat"]),
            ("lat -91", "-91", lng, ["lat"]),
            ("lng 181", lat, "181", ["lng"]),
            ("lng -181", lat, "-181", ["lng"]),
            ("non-numeric lat", "abc", lng, ["lat"]),
        ];

        foreach (var (label, latText, lngText, fields) in cases)
        {
            // /assets/nearby
            var nearby = await NearbyAsync(admin, latText, lngText);
            await ExpectStatusAsync(nearby, HttpStatusCode.BadRequest, $"{label} nearby");
            var nearbyProblem = await ProblemAsync(nearby);
            Assert.Equal(ErrorCodes.InvalidCoordinate, nearbyProblem.GetProperty("code").GetString());
            foreach (var field in fields)
                Assert.Equal([ErrorCodes.InvalidCoordinate], FieldCodes(nearbyProblem, field));
            foreach (var field in new[] { "lat", "lng" }.Except(fields))
                Assert.Empty(FieldCodes(nearbyProblem, field));

            // POST /api/assets
            var post = await PostAsync(admin, Form(
                name: Unique("Boundary invalid"), categoryId: category.Id.ToString(), status: AssetStatuses.Good,
                lat: latText, lng: lngText));
            await ExpectStatusAsync(post, HttpStatusCode.BadRequest, $"{label} POST");
            var postProblem = await ProblemAsync(post);
            Assert.Equal(ErrorCodes.InvalidCoordinate, postProblem.GetProperty("code").GetString());
            foreach (var field in fields)
                Assert.Equal([ErrorCodes.InvalidCoordinate], FieldCodes(postProblem, field));

            // PUT /api/assets/{id}
            var put = await PutAsync(admin, target.Id, Form(
                name: target.Name, categoryId: category.Id.ToString(), status: AssetStatuses.Good,
                lat: latText, lng: lngText, version: target.Version.ToString(CultureInfo.InvariantCulture)));
            await ExpectStatusAsync(put, HttpStatusCode.BadRequest, $"{label} PUT");
            var putProblem = await ProblemAsync(put);
            Assert.Equal(ErrorCodes.InvalidCoordinate, putProblem.GetProperty("code").GetString());
            foreach (var field in fields)
                Assert.Equal([ErrorCodes.InvalidCoordinate], FieldCodes(putProblem, field));
        }

        // Range ends are valid coordinates (only the boundary refuses them, with 200 on the inside check).
        foreach (var (latText, lngText) in new[] { ("-90", "-180"), ("90", "180") })
        {
            var nearby = await NearbyAsync(admin, latText, lngText);
            await ExpectStatusAsync(nearby, HttpStatusCode.OK, $"range end {latText},{lngText}");
            var dto = (await nearby.Content.ReadFromJsonAsync<NearbyDto>())!;
            Assert.False(dto.InsideKsa);
            Assert.Empty(dto.Nearby);
        }

        Assert.Equal(target, await GetAsync(admin, target.Id));
    }

    [Fact]
    public async Task TC077_Nearby_CategoryAndExcludeId_AreValidated_AndCategoryIsOptional()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var category = await CreateCategoryAsync(admin);
        var lat = Inv(RiyadhLat);
        var lng = Inv(RiyadhLng);

        var withoutCategory = await NearbyAsync(admin, lat, lng);
        await ExpectStatusAsync(withoutCategory, HttpStatusCode.OK, "nearby without categoryId");
        Assert.True((await withoutCategory.Content.ReadFromJsonAsync<NearbyDto>())!.InsideKsa);

        var withIds = await NearbyAsync(admin, lat, lng, category.Id.ToString(), "12345");
        await ExpectStatusAsync(withIds, HttpStatusCode.OK, "nearby with categoryId and excludeId");
        Assert.True((await withIds.Content.ReadFromJsonAsync<NearbyDto>())!.InsideKsa);

        foreach (var categoryId in new[] { "999999999", "abc", "0", "-1" })
        {
            var response = await NearbyAsync(admin, lat, lng, categoryId);
            await ExpectStatusAsync(response, HttpStatusCode.BadRequest, $"nearby categoryId={categoryId}");
            var problem = await ProblemAsync(response);
            Assert.Equal(ErrorCodes.InvalidValue, problem.GetProperty("code").GetString());
            Assert.Equal([ErrorCodes.InvalidValue], FieldCodes(problem, "categoryId"));
        }

        foreach (var excludeId in new[] { "abc", "0", "-5" })
        {
            var response = await NearbyAsync(admin, lat, lng, excludeId: excludeId);
            await ExpectStatusAsync(response, HttpStatusCode.BadRequest, $"nearby excludeId={excludeId}");
            var problem = await ProblemAsync(response);
            Assert.Equal(ErrorCodes.InvalidValue, problem.GetProperty("code").GetString());
            Assert.Equal([ErrorCodes.InvalidValue], FieldCodes(problem, "excludeId"));
        }
    }

    private static async Task AssertPinnedAsync(AuthHost host, PointCase point)
    {
        var covered = await BoundaryFixtures.CoveredAsync(host.ConnectionString, point.Lat, point.Lng);
        Assert.True(covered == point.Inside,
            $"{point.Label} ({point.Lat:R}, {point.Lng:R}) expected inside={point.Inside} on the pinned boundary");
    }

    private static async Task<AssetDto> AssertPointAsync(
        AuthHost host, TestBrowser admin, int categoryId, AssetDto current, PointCase point)
    {
        var lat = Inv(point.Lat);
        var lng = Inv(point.Lng);

        var post = await PostAsync(admin, Form(
            name: Unique("Boundary"), categoryId: categoryId.ToString(), status: AssetStatuses.Good, lat: lat, lng: lng));
        if (point.Inside)
        {
            await ExpectStatusAsync(post, HttpStatusCode.Created, $"{point.Label} POST");
        }
        else
        {
            await ExpectStatusAsync(post, HttpStatusCode.UnprocessableEntity, $"{point.Label} POST");
            Assert.Equal(ErrorCodes.OutsideKsa, (await ProblemAsync(post)).GetProperty("code").GetString());
        }

        var put = await PutAsync(admin, current.Id, Form(
            name: current.Name, categoryId: categoryId.ToString(), status: current.Status, lat: lat, lng: lng,
            version: current.Version.ToString(CultureInfo.InvariantCulture)));
        if (point.Inside)
        {
            await ExpectStatusAsync(put, HttpStatusCode.OK, $"{point.Label} PUT");
            current = (await put.Content.ReadFromJsonAsync<AssetDto>())!;
            Assert.Equal(Math.Round(point.Lat, 7), current.Lat);
            Assert.Equal(Math.Round(point.Lng, 7), current.Lng);
        }
        else
        {
            await ExpectStatusAsync(put, HttpStatusCode.UnprocessableEntity, $"{point.Label} PUT");
            Assert.Equal(ErrorCodes.OutsideKsa, (await ProblemAsync(put)).GetProperty("code").GetString());
            Assert.Equal(current, await GetAsync(admin, current.Id));
        }

        var nearby = await NearbyAsync(admin, lat, lng);
        await ExpectStatusAsync(nearby, HttpStatusCode.OK, $"{point.Label} nearby");
        var dto = (await nearby.Content.ReadFromJsonAsync<NearbyDto>())!;
        Assert.True(dto.InsideKsa == point.Inside,
            $"{point.Label} nearby: insideKsa expected {point.Inside}, got {dto.InsideKsa}");
        Assert.Empty(dto.Nearby);

        return current;
    }

    private static async Task ExpectStatusAsync(HttpResponseMessage response, HttpStatusCode expected, string what)
    {
        if (response.StatusCode == expected) return;
        var body = await response.Content.ReadAsStringAsync();
        Assert.Fail($"{what}: expected {(int)expected} {expected}, got {(int)response.StatusCode} {response.StatusCode}: {body}");
    }

    private static string Inv(double value) => value.ToString("R", CultureInfo.InvariantCulture);
}
