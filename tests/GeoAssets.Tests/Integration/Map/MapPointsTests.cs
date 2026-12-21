using System.Net;
using GeoAssets.Api.Shared;
using GeoAssets.Api.Shared.Domain;
using GeoAssets.Tests.Integration.Auth;
using GeoAssets.Tests.Integration.Search;
using static GeoAssets.Tests.Integration.Assets.AssetHost;

namespace GeoAssets.Tests.Integration.Map;

/// <summary>
/// T-13 part 1 — <c>GET /api/assets/points</c> (FR-23, FR-24; api-contract v1.6; task-specs T-13). Closes TC-058 and
/// the validation cases of TC-077 for the points endpoint.
/// </summary>
[Collection(PostGisCollection.Name)]
public class MapPointsTests(PostGisFixture db)
{
    [Fact]
    public async Task TC058_Points_MatchEveryListPage_SameFiltersOrderAndActiveOnly()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var category = await CreateCategoryAsync(admin);
        var baseTime = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        var created = new List<(long Id, string AssetNumber)>();
        for (var i = 0; i < 23; i++)
        {
            // Rows 21 and 22 share a registration time so the id DESC tie-break decides their order.
            var at = baseTime.AddMinutes(Math.Min(i, 21));
            created.Add(await SearchHost.InsertAssetAsync(host, category.Id, $"Map point {i:D2}", AssetStatuses.Good, at));
        }
        var archived = await SearchHost.InsertAssetAsync(host, category.Id, "Map point archived", AssetStatuses.Good,
            baseTime.AddMinutes(30));
        await SearchHost.ArchiveAsync(host, archived.Id);

        var filter = ("categoryIds", category.Id.ToString());
        var page1 = await SearchHost.SearchOkAsync(admin, filter, ("page", "1"));
        var page2 = await SearchHost.SearchOkAsync(admin, filter, ("page", "2"));
        Assert.Equal(23, page1.Total);
        Assert.Equal(20, page1.Items.Count);
        Assert.Equal(3, page2.Items.Count);
        var listOrder = page1.Items.Concat(page2.Items).Select(i => i.Id).ToArray();

        var points = await MapHost.PointsOkAsync(admin, filter);

        Assert.Equal(listOrder, points.Select(p => p.Id).ToArray());
        Assert.Equal(created[22].Id, points[0].Id); // newest first
        Assert.Equal(created[21].Id, points[1].Id); // same time: higher id first
        Assert.DoesNotContain(points, p => p.Id == archived.Id);
    }

    [Fact]
    public async Task TC058_Points_FiltersCombineLikeTheList_WithRepeatedKeysAndRiyadhDays()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var categoryA = await CreateCategoryAsync(admin);
        var categoryB = await CreateCategoryAsync(admin);
        var firstOfMarch = new DateTime(2026, 2, 28, 21, 30, 0, DateTimeKind.Utc); // 00:30 Riyadh, 1 March
        var secondOfMarch = new DateTime(2026, 3, 1, 21, 30, 0, DateTimeKind.Utc); // 00:30 Riyadh, 2 March

        var matchA = await SearchHost.InsertAssetAsync(host, categoryA.Id, "Beacon alpha match", AssetStatuses.Good, firstOfMarch);
        var matchB = await SearchHost.InsertAssetAsync(host, categoryB.Id, "Beacon beta match", AssetStatuses.Good, firstOfMarch);
        var outOfService = await SearchHost.InsertAssetAsync(host, categoryA.Id, "Beacon alpha out", AssetStatuses.OutOfService, firstOfMarch);
        await SearchHost.InsertAssetAsync(host, categoryA.Id, "Beacon alpha needs care", AssetStatuses.NeedsMaintenance, firstOfMarch);
        await SearchHost.InsertAssetAsync(host, categoryA.Id, "Beacon alpha next day", AssetStatuses.Good, secondOfMarch);
        await SearchHost.InsertAssetAsync(host, categoryA.Id, "Pump alpha match", AssetStatuses.Good, firstOfMarch);

        var pairs = new[]
        {
            ("q", "beacon"), ("categoryIds", categoryA.Id.ToString()), ("categoryIds", categoryB.Id.ToString()),
            ("statuses", AssetStatuses.Good), ("statuses", AssetStatuses.OutOfService),
            ("from", "2026-03-01"), ("to", "2026-03-01"),
        };
        var list = await SearchHost.SearchOkAsync(admin, pairs);
        var points = await MapHost.PointsOkAsync(admin, pairs);

        Assert.Equal(3, list.Total);
        Assert.Equal(new[] { matchA.Id, matchB.Id, outOfService.Id }.Order(), list.Items.Select(i => i.Id).Order().ToArray());
        Assert.Equal(list.Items.Select(i => i.Id).ToArray(), points.Select(p => p.Id).ToArray());
        Assert.Equal(new[] { outOfService.Id, matchB.Id, matchA.Id }, points.Select(p => p.Id).ToArray());
    }

    [Fact]
    public async Task TC058_Points_IgnorePageAndUnknownParameters()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var category = await CreateCategoryAsync(admin);
        var asset = await SearchHost.InsertAssetAsync(host, category.Id, "Page-free point", AssetStatuses.Good,
            new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc));
        var filter = ("categoryIds", category.Id.ToString());

        var plain = await MapHost.PointsOkAsync(admin, filter);
        Assert.Equal(new[] { asset.Id }, plain.Select(p => p.Id).ToArray());

        // The map has no pages (T-13 Q2): page values, even ones the list rejects, and unknown parameters change nothing.
        foreach (var extra in new[]
                 {
                     ("page", "1"), ("page", "2"), ("page", "0"), ("page", "10001"), ("page", "abc"), ("sort", "name"),
                 })
        {
            var points = await MapHost.PointsOkAsync(admin, filter, extra);
            Assert.Equal(new[] { asset.Id }, points.Select(p => p.Id).ToArray());
        }
    }

    [Fact]
    public async Task TC058_Points_AreFiveFieldTuples_WithCoordinatesRoundedToSevenDecimals()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var category = await CreateCategoryAsync(admin);
        const double lat = 24.71361234567;
        const double lng = 46.67539876543;
        var asset = await SearchHost.InsertAssetAsync(host, category.Id, "Rounded point", AssetStatuses.NeedsMaintenance,
            new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc));
        await MapHost.SetLocationAsync(host, asset.Id, lat, lng);

        var response = await MapHost.GetAsync(admin, MapHost.Query(("categoryIds", category.Id.ToString())));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        var points = MapHost.Parse(await response.Content.ReadAsStringAsync()); // asserts five-element rows

        var point = Assert.Single(points);
        Assert.Equal(asset.Id, point.Id);
        Assert.Equal(AssetStatuses.NeedsMaintenance, point.Status);
        Assert.Equal(category.Id, point.CategoryId);
        Assert.Equal(Math.Round(lat, 7), point.Lat);
        Assert.Equal(Math.Round(lng, 7), point.Lng);

        // Only the JSON output carries 7 decimals; the stored coordinate is never rounded (api-contract §Conventions).
        Assert.Equal(lat, await MapHost.StoredOrdinateAsync(host, asset.Id, 'y'));
        Assert.Equal(lng, await MapHost.StoredOrdinateAsync(host, asset.Id, 'x'));
    }

    [Fact]
    public async Task TC077_Points_RejectInvalidFilters_WithInvalidValue()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);

        var longQ = await MapHost.GetAsync(admin, MapHost.Query(("q", new string('a', 101))));
        Assert.Equal(HttpStatusCode.BadRequest, longQ.StatusCode);
        Assert.Equal(new[] { ErrorCodes.InvalidValue }, FieldCodes(await ProblemAsync(longQ), "q"));

        var reversed = await MapHost.GetAsync(admin, MapHost.Query(("from", "2026-03-02"), ("to", "2026-03-01")));
        Assert.Equal(HttpStatusCode.BadRequest, reversed.StatusCode);
        var reversedProblem = await ProblemAsync(reversed);
        Assert.Equal(new[] { ErrorCodes.InvalidValue }, FieldCodes(reversedProblem, "from"));
        Assert.Equal(new[] { ErrorCodes.InvalidValue }, FieldCodes(reversedProblem, "to"));

        var badDate = await MapHost.GetAsync(admin, MapHost.Query(("to", "2026-02-30")));
        Assert.Equal(HttpStatusCode.BadRequest, badDate.StatusCode);
        Assert.Equal(new[] { ErrorCodes.InvalidValue }, FieldCodes(await ProblemAsync(badDate), "to"));

        var tooManyCategories = await MapHost.GetAsync(admin,
            string.Join("&", Enumerable.Range(1, 51).Select(i => $"categoryIds={i}")));
        Assert.Equal(HttpStatusCode.BadRequest, tooManyCategories.StatusCode);
        Assert.Equal(new[] { ErrorCodes.InvalidValue }, FieldCodes(await ProblemAsync(tooManyCategories), "categoryIds"));

        var unknownCategory = await MapHost.GetAsync(admin, "categoryIds=999999999");
        Assert.Equal(HttpStatusCode.BadRequest, unknownCategory.StatusCode);
        Assert.Equal(new[] { ErrorCodes.InvalidValue }, FieldCodes(await ProblemAsync(unknownCategory), "categoryIds"));

        foreach (var badId in new[] { "0", "-1" })
        {
            var response = await MapHost.GetAsync(admin, $"categoryIds={badId}");
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal(new[] { ErrorCodes.InvalidValue }, FieldCodes(await ProblemAsync(response), "categoryIds"));
        }

        var badStatus = await MapHost.GetAsync(admin, "statuses=BROKEN");
        Assert.Equal(HttpStatusCode.BadRequest, badStatus.StatusCode);
        Assert.Equal(new[] { ErrorCodes.InvalidValue }, FieldCodes(await ProblemAsync(badStatus), "statuses"));

        var tooManyStatuses = await MapHost.GetAsync(admin,
            string.Join("&", Enumerable.Repeat($"statuses={AssetStatuses.Good}", 51)));
        Assert.Equal(HttpStatusCode.BadRequest, tooManyStatuses.StatusCode);
        Assert.Equal(new[] { ErrorCodes.InvalidValue }, FieldCodes(await ProblemAsync(tooManyStatuses), "statuses"));

        // Non-numeric values fail binding and still answer the contract's 400 INVALID_VALUE problem.
        var nonIntegerCategory = await MapHost.GetAsync(admin, "categoryIds=abc");
        Assert.Equal(HttpStatusCode.BadRequest, nonIntegerCategory.StatusCode);
        Assert.Equal(ErrorCodes.InvalidValue,
            (await ProblemAsync(nonIntegerCategory)).GetProperty("code").GetString());
    }
}
