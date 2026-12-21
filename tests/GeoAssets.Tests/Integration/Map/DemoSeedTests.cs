using GeoAssets.Api.Data;
using GeoAssets.Api.Shared;
using GeoAssets.Api.Shared.Domain;
using Microsoft.EntityFrameworkCore;

namespace GeoAssets.Tests.Integration.Map;

/// <summary>
/// T-13 part 3 — the <c>--seed-demo N</c> seeder on real PostGIS (task-specs T-13 Q4): deterministic active assets
/// inside the boundary, migration + categories, append-only, no admin needed; a Production host refuses the flag
/// before any certificate, admin or database check.
/// </summary>
[Collection(PostGisCollection.Name)]
public class DemoSeedTests(PostGisFixture db)
{
    private static AppDbContext Context(string connectionString)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>();
        AppDbContext.Configure(options, connectionString);
        return new AppDbContext(options.Options);
    }

    [Fact]
    public async Task TC084_DemoSeed_CreatesDeterministicActiveAssetsInsideKsa_WithoutAdmin_AndAppends()
    {
        var firstConnection = await db.CreateEmptyDatabaseAsync();
        var secondConnection = await db.CreateEmptyDatabaseAsync();

        await using (var first = Context(firstConnection))
        {
            var seeded = await DemoSeed.RunAsync(first, 25);
            Assert.Equal(25, seeded.Created);
            Assert.Equal(25, seeded.TotalActive);
        }

        List<Asset> firstRun;
        await using (var first = Context(firstConnection))
        {
            // Migrations and the three categories are in place; the seeder needs no administrator.
            Assert.Empty(await first.Users.AsNoTracking().ToListAsync());
            Assert.Equal(Seed.Categories.Length, await first.Categories.CountAsync());

            firstRun = await first.Assets.AsNoTracking().OrderBy(a => a.AssetNumber).ToListAsync();
            Assert.Equal(25, firstRun.Count);
            Assert.All(firstRun, asset => Assert.False(asset.IsArchived));
            Assert.Equal(Enumerable.Range(1, 25).Select(n => $"AST-{n:D6}"), firstRun.Select(a => a.AssetNumber));

            var boundaries = await first.KsaBoundaries.AsNoTracking().Select(b => b.Geom).ToListAsync();
            foreach (var asset in firstRun)
            {
                Assert.Contains(boundaries, geometry => geometry.Covers(asset.Location));
                Assert.Equal(
                    $"{ArabicText.Normalise(asset.Name)} {ArabicText.Normalise(asset.AssetNumber)}", asset.SearchText);
            }
            Assert.Contains(firstRun, a => a.Status == AssetStatuses.Good);
            Assert.Contains(firstRun, a => a.Status == AssetStatuses.NeedsMaintenance);
            Assert.Contains(firstRun, a => a.Status == AssetStatuses.OutOfService);

            // Deterministic: a second fresh database gets the same names, statuses, categories and coordinates.
            await using var second = Context(secondConnection);
            await DemoSeed.RunAsync(second, 25);
            var secondRun = await second.Assets.AsNoTracking().ToListAsync();
            Assert.Equal(Fingerprint(firstRun), Fingerprint(secondRun));
            Assert.Equal(firstRun.Select(a => a.AssetNumber), secondRun.Select(a => a.AssetNumber).Order());
        }

        // Appends to the current database (never deletes): 5 more rows, numbers continue, existing rows untouched.
        await using (var first = Context(firstConnection))
        {
            var appended = await DemoSeed.RunAsync(first, 5);
            Assert.Equal(5, appended.Created);
            Assert.Equal(30, appended.TotalActive);

            var all = await first.Assets.AsNoTracking().OrderBy(a => a.AssetNumber).ToListAsync();
            Assert.Equal(30, all.Count);
            Assert.Equal(firstRun.Select(a => a.AssetNumber), all.Take(25).Select(a => a.AssetNumber));
            Assert.Equal(
                new[] { "AST-000026", "AST-000027", "AST-000028", "AST-000029", "AST-000030" },
                all.Skip(25).Select(a => a.AssetNumber));
        }
    }

    [Fact]
    public void TC084_DemoSeed_IsRefusedInProduction_BeforeCertificateAdminOrDatabaseChecks()
    {
        var settings = new Dictionary<string, string?> { [DemoSeed.SettingKey] = "5" };
        using var factory = new ApiFactory(
            "Host=127.0.0.1;Port=1;Database=none;Username=none;Password=none", "Production", settings);

        var error = Assert.ThrowsAny<InvalidOperationException>(() => factory.CreateClient());

        Assert.Contains(DemoSeed.Flag, error.Message);
        Assert.Contains("Development", error.Message);
        Assert.Contains("Testing", error.Message);
        Assert.Contains("Production", error.Message);
        Assert.DoesNotContain("Kestrel", error.Message);
        Assert.DoesNotContain("DataProtection", error.Message);
        Assert.DoesNotContain("ConnectionStrings", error.Message);
    }

    private static List<(string Name, string Status, int CategoryId, double Lat, double Lng)> Fingerprint(
        IEnumerable<Asset> assets) =>
        assets
            .OrderBy(a => a.Name, StringComparer.Ordinal)
            .Select(a => (a.Name, a.Status, a.CategoryId, a.Location.Y, a.Location.X))
            .ToList();
}
