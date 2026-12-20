using GeoAssets.Api.Shared;
using GeoAssets.Api.Shared.Domain;
using GeoAssets.Tests.Integration.Auth;
using GeoAssets.Tests.Integration.Search;
using static GeoAssets.Tests.Integration.Assets.AssetHost;
using static GeoAssets.Tests.Integration.Dashboard.DashboardHost;

namespace GeoAssets.Tests.Integration.Dashboard;

/// <summary>
/// T-14 part 1 — <c>GET /api/dashboard</c> on real PostGIS: counts of active assets in total, per status and per
/// category, read in one GROUP BY query (FR-31; api-contract v1.4; task-specs T-14, D-58 Q1). Closes TC-061.
/// </summary>
[Collection(PostGisCollection.Name)]
public class DashboardTests(PostGisFixture db)
{
    [Fact]
    public async Task TC061_Total_PerStatus_AndPerCategory_EqualDatabaseCounts_AndArchivedAreExcluded()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var first = await CreateCategoryAsync(admin);
        var second = await CreateCategoryAsync(admin);

        var now = DateTime.UtcNow;
        await SearchHost.InsertAssetAsync(host, first.Id, Unique("Dash good"), AssetStatuses.Good, now);
        await SearchHost.InsertAssetAsync(host, first.Id, Unique("Dash good"), AssetStatuses.Good, now);
        await SearchHost.InsertAssetAsync(host, first.Id, Unique("Dash maintenance"), AssetStatuses.NeedsMaintenance, now);
        var archived = await SearchHost.InsertAssetAsync(host, first.Id, Unique("Dash archived"), AssetStatuses.OutOfService, now, archived: true);
        await SearchHost.InsertAssetAsync(host, second.Id, Unique("Dash out"), AssetStatuses.OutOfService, now);

        var dashboard = await GetOkAsync(admin);

        var connection = host.ConnectionString;
        var total = await Db.ScalarAsync<long>(connection, "SELECT count(*) FROM assets WHERE NOT is_archived");
        Assert.Equal(total, dashboard.Total);
        Assert.Equal(dashboard.Total, dashboard.ByStatus.Values.Sum());
        Assert.Equal(dashboard.Total, dashboard.ByCategory.Sum(c => c.Count));

        foreach (var status in new[] { AssetStatuses.Good, AssetStatuses.NeedsMaintenance, AssetStatuses.OutOfService })
        {
            var expected = await Db.ScalarAsync<long>(connection,
                $"SELECT count(*) FROM assets WHERE NOT is_archived AND status = '{status}'");
            Assert.Equal(expected, dashboard.ByStatus[status]);
        }

        foreach (var category in new[] { first, second })
        {
            var expected = await Db.ScalarAsync<long>(connection,
                $"SELECT count(*) FROM assets WHERE NOT is_archived AND category_id = {category.Id}");
            Assert.Equal(expected, dashboard.ByCategory.Single(c => c.Id == category.Id).Count);
        }

        // The archived asset is in the table but in none of the counts.
        Assert.True(archived.Id > 0);
        var archivedRows = await Db.ScalarAsync<long>(connection,
            $"SELECT count(*) FROM assets WHERE is_archived AND category_id = {first.Id}");
        Assert.Equal(1, archivedRows);
    }

    [Fact]
    public async Task TC061_EveryCategory_IsListed_EvenWhenEmpty_AndSortedByCountThenId()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var empty = await CreateCategoryAsync(admin);

        var dashboard = await GetOkAsync(admin);

        var listed = dashboard.ByCategory.Single(c => c.Id == empty.Id);
        Assert.Equal(0, listed.Count);
        Assert.Equal(empty.NameAr, listed.NameAr);
        Assert.Equal(empty.NameEn, listed.NameEn);

        var categoryIds = await Db.ListAsync<int>(host.ConnectionString, "SELECT id FROM categories");
        Assert.Equal(categoryIds.Count, dashboard.ByCategory.Count);

        for (var i = 1; i < dashboard.ByCategory.Count; i++)
        {
            var previous = dashboard.ByCategory[i - 1];
            var current = dashboard.ByCategory[i];
            Assert.True(previous.Count > current.Count || (previous.Count == current.Count && previous.Id < current.Id),
                $"category {previous.Id} ({previous.Count}) must come before {current.Id} ({current.Count})");
        }
    }
}
