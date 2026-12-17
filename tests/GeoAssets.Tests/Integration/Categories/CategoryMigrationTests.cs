using GeoAssets.Api.Shared;

namespace GeoAssets.Tests.Integration.Categories;

/// <summary>
/// T-06 part 2 (TC-021 precondition, task-specs T-06 Q8): the seed writes the normalised Arabic name, and the
/// T-06 migration recomputes it for the three seed rows of an installation that was seeded before T-06.
/// </summary>
[Collection(PostGisCollection.Name)]
public class CategoryMigrationTests(PostGisFixture db)
{
    private const string Migration = "RecomputeCategoryNameArNorm";

    [Fact]
    public async Task TC021_MigrationRecomputesNameArNorm_ForSeedRowsWrittenBeforeT06()
    {
        var connectionString = await db.CreateEmptyDatabaseAsync();
        Start(connectionString);
        // The state of a T-02 installation: name_ar_norm = name_ar, the T-06 migration not applied yet.
        await Db.ScalarAsync<int>(connectionString,
            "WITH u AS (UPDATE categories SET name_ar_norm = name_ar RETURNING 1) SELECT count(*)::int FROM u");
        await Db.ScalarAsync<int>(connectionString,
            $"WITH d AS (DELETE FROM \"__EFMigrationsHistory\" WHERE migration_id LIKE '%{Migration}' RETURNING 1) " +
            "SELECT count(*)::int FROM d");

        Start(connectionString);

        var rows = await Db.ListAsync<string>(connectionString, "SELECT name_ar || '|' || name_ar_norm FROM categories ORDER BY id");
        Assert.Equal(3, rows.Count);
        Assert.All(rows, row =>
        {
            var parts = row.Split('|');
            Assert.Equal(ArabicText.Normalise(parts[0]), parts[1]);
        });
    }

    private static void Start(string connectionString)
    {
        using var factory = new ApiFactory(connectionString);
        factory.CreateClient().Dispose();
    }
}
