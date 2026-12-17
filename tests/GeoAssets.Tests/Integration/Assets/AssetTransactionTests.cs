using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using GeoAssets.Api.Infrastructure;
using GeoAssets.Api.Shared;
using GeoAssets.Api.Shared.Domain;
using GeoAssets.Tests.Integration.Auth;
using static GeoAssets.Tests.Integration.Assets.AssetHost;

namespace GeoAssets.Tests.Integration.Assets;

/// <summary>
/// T-08 part 4 - real-PostGIS concurrency and transaction cases (FR-10, FR-12, FR-13, FR-15, ADR-010 v1.1):
/// TC-082 parallel numbers and stale edits, TC-083 failed saves after the photo was stored and failed photo storage.
/// </summary>
[Collection(PostGisCollection.Name)]
public class AssetTransactionTests(PostGisFixture db)
{
    [Fact]
    public async Task TC082_TwentyParallelCreates_GetTwentyDistinctConsecutiveNumbers()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var category = await CreateCategoryAsync(admin);
        var marker = Unique("Parallel asset");
        var before = await AssetCountAsync(host);

        var created = await Task.WhenAll(Enumerable.Range(0, 20).Select(i =>
            CreateAsync(admin, category.Id, name: $"{marker} {i:D2}")));

        Assert.Equal(20, created.Select(a => a.Id).Distinct().Count());
        var numbers = created.Select(a => a.AssetNumber).OrderBy(n => n, StringComparer.Ordinal).ToArray();
        Assert.Equal(20, numbers.Distinct().Count());
        var numeric = numbers.Select(n => int.Parse(n["AST-".Length..], CultureInfo.InvariantCulture))
            .OrderBy(n => n).ToArray();
        Assert.Equal(20, numeric[^1] - numeric[0] + 1);
        Assert.Equal(before + 20, await AssetCountAsync(host));
    }

    [Fact]
    public async Task TC082_TwoAdminsEditingTheSameAsset_SecondSaveIsConflictAndFirstSaveRemains()
    {
        using var host = await AuthHost.StartAsync(db);
        using var first = await SignedInAsync(host);
        using var second = await SignedInAsync(host);
        var category = await CreateCategoryAsync(first);
        var created = await CreateAsync(first, category.Id);

        var firstName = Unique("First save");
        var firstResponse = await PutAsync(first, created.Id, Form(
            name: firstName, categoryId: category.Id.ToString(), status: AssetStatuses.NeedsMaintenance,
            lat: RiyadhLat.ToString(CultureInfo.InvariantCulture),
            lng: RiyadhLng.ToString(CultureInfo.InvariantCulture),
            notes: "saved first", version: created.Version.ToString(CultureInfo.InvariantCulture)));
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        var saved = (await firstResponse.Content.ReadFromJsonAsync<AssetDto>())!;
        Assert.NotEqual(created.Version, saved.Version);

        var secondResponse = await PutAsync(second, created.Id, Form(
            name: Unique("Stale save"), categoryId: category.Id.ToString(), status: AssetStatuses.OutOfService,
            lat: JeddahLat.ToString(CultureInfo.InvariantCulture),
            lng: JeddahLng.ToString(CultureInfo.InvariantCulture),
            notes: "must not be saved", version: created.Version.ToString(CultureInfo.InvariantCulture)));
        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
        Assert.Equal(ErrorCodes.Conflict, (await ProblemAsync(secondResponse)).GetProperty("code").GetString());

        Assert.Equal(saved, await GetAsync(first, created.Id));
        var stored = await Db.ScalarAsync<string>(host.ConnectionString,
            $"SELECT name || '|' || status || '|' || coalesce(notes, '') || '|' || xmin::text FROM assets WHERE id = {created.Id}");
        Assert.Equal($"{firstName}|{AssetStatuses.NeedsMaintenance}|saved first|{saved.Version}", stored);
    }

    [Fact]
    public async Task TC083_CreateWithPhoto_WhenSavingFailsAfterPhotoStored_LeavesNoAssetAndNoFiles()
    {
        using var workspace = await PhotoWorkspace.StartAsync(db);
        using var admin = await SignedInAsync(workspace.Host);
        var category = await CreateCategoryAsync(admin);
        var name = Unique("Fails after photo");
        var before = await AssetCountAsync(workspace.Host);

        await WithPhotoPathUpdateFailureAsync(workspace.Host, async () =>
        {
            var response = await PostAsync(admin, Form(
                name: name, categoryId: category.Id.ToString(), status: AssetStatuses.Good,
                lat: RiyadhLat.ToString(CultureInfo.InvariantCulture),
                lng: RiyadhLng.ToString(CultureInfo.InvariantCulture),
                photo: PhotoFixtures.Jpeg(320, 240)));
            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
            Assert.Equal(ErrorCodes.InternalError, (await ProblemAsync(response)).GetProperty("code").GetString());
        });

        Assert.Equal(before, await AssetCountAsync(workspace.Host));
        Assert.Equal(0L, await Db.ScalarAsync<long>(workspace.Host.ConnectionString,
            $"SELECT count(*) FROM assets WHERE name = '{name}'"));
        Assert.Empty(Directory.EnumerateFiles(workspace.Root, "*", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task TC083_CreateWithPhoto_WhenStoringPhotoFails_LeavesNoAssetRow()
    {
        var parent = Path.Combine(Path.GetTempPath(), "geoassets-tests", "photos-blocked-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(parent);
        var blockedRoot = Path.Combine(parent, "not-a-directory");
        await File.WriteAllTextAsync(blockedRoot, "a file blocks the photo root");
        try
        {
            using var host = await AuthHost.StartAsync(db,
                settings: new Dictionary<string, string?> { ["Photos:Root"] = blockedRoot });
            using var admin = await SignedInAsync(host);
            var category = await CreateCategoryAsync(admin);
            var name = Unique("Fails to store photo");
            var before = await AssetCountAsync(host);

            var response = await PostAsync(admin, Form(
                name: name, categoryId: category.Id.ToString(), status: AssetStatuses.Good,
                lat: RiyadhLat.ToString(CultureInfo.InvariantCulture),
                lng: RiyadhLng.ToString(CultureInfo.InvariantCulture),
                photo: PhotoFixtures.Jpeg(320, 240)));
            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
            Assert.Equal(ErrorCodes.InternalError, (await ProblemAsync(response)).GetProperty("code").GetString());

            Assert.Equal(before, await AssetCountAsync(host));
            Assert.Equal(0L, await Db.ScalarAsync<long>(host.ConnectionString,
                $"SELECT count(*) FROM assets WHERE name = '{name}'"));
            Assert.True(File.Exists(blockedRoot));
        }
        finally
        {
            try
            {
                if (Directory.Exists(parent)) Directory.Delete(parent, recursive: true);
            }
            catch (IOException)
            {
            }
        }
    }

    [Fact]
    public async Task TC083_ReplacePhoto_WhenSavingFailsAfterPhotoStored_OldPhotoIsKeptAndServed()
    {
        using var workspace = await PhotoWorkspace.StartAsync(db);
        using var admin = await SignedInAsync(workspace.Host);
        var category = await CreateCategoryAsync(admin);
        var createdResponse = await PostAsync(admin, Form(
            name: Unique("Replace failure"), categoryId: category.Id.ToString(), status: AssetStatuses.Good,
            lat: RiyadhLat.ToString(CultureInfo.InvariantCulture),
            lng: RiyadhLng.ToString(CultureInfo.InvariantCulture),
            notes: "original notes", photo: PhotoFixtures.Jpeg(640, 480)));
        Assert.Equal(HttpStatusCode.Created, createdResponse.StatusCode);
        var created = (await createdResponse.Content.ReadFromJsonAsync<AssetDto>())!;

        var oldPath = await StoredPhotoPathAsync(workspace.Host, created.Id);
        var oldPhoto = await File.ReadAllBytesAsync(FullPath(workspace.Root, oldPath));
        var oldThumbnail = await File.ReadAllBytesAsync(
            FullPath(workspace.Root, FilePhotoStore.ThumbnailPath(oldPath)));
        var filesBefore = Directory.GetFiles(workspace.Root, "*", SearchOption.AllDirectories)
            .OrderBy(f => f, StringComparer.Ordinal).ToArray();

        await WithPhotoPathUpdateFailureAsync(workspace.Host, async () =>
        {
            var response = await PutAsync(admin, created.Id, Form(
                name: Unique("Must roll back"), categoryId: category.Id.ToString(),
                status: AssetStatuses.NeedsMaintenance,
                lat: JeddahLat.ToString(CultureInfo.InvariantCulture),
                lng: JeddahLng.ToString(CultureInfo.InvariantCulture),
                notes: "must roll back", version: created.Version.ToString(CultureInfo.InvariantCulture),
                photo: PhotoFixtures.Jpeg(400, 300, quadrants: true)));
            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
            Assert.Equal(ErrorCodes.InternalError, (await ProblemAsync(response)).GetProperty("code").GetString());
        });

        // The whole edit rolled back: same details, version and old stored path; the new file was removed.
        var after = await GetAsync(admin, created.Id);
        Assert.Equal(created, after);
        Assert.True(after.HasPhoto);
        Assert.Equal(oldPath, await StoredPhotoPathAsync(workspace.Host, created.Id));
        var filesAfter = Directory.GetFiles(workspace.Root, "*", SearchOption.AllDirectories)
            .OrderBy(f => f, StringComparer.Ordinal).ToArray();
        Assert.Equal(filesBefore, filesAfter);

        // The old photo and thumbnail are still stored and served byte-for-byte.
        var photoResponse = await admin.GetAsync($"/api/assets/{created.Id}/photo");
        Assert.Equal(HttpStatusCode.OK, photoResponse.StatusCode);
        Assert.Equal(oldPhoto, await photoResponse.Content.ReadAsByteArrayAsync());
        var thumbnailResponse = await admin.GetAsync($"/api/assets/{created.Id}/thumbnail");
        Assert.Equal(HttpStatusCode.OK, thumbnailResponse.StatusCode);
        Assert.Equal(oldThumbnail, await thumbnailResponse.Content.ReadAsByteArrayAsync());
    }

    private static async Task WithPhotoPathUpdateFailureAsync(AuthHost host, Func<Task> body)
    {
        await host.ExecuteAsync("""
            CREATE OR REPLACE FUNCTION geoassets_test_fail_photo_path() RETURNS trigger AS $func$
            BEGIN
                RAISE EXCEPTION 'forced photo_path update failure';
            END;
            $func$ LANGUAGE plpgsql;
            DROP TRIGGER IF EXISTS geoassets_test_fail_photo_path ON assets;
            CREATE TRIGGER geoassets_test_fail_photo_path BEFORE UPDATE OF photo_path ON assets
            FOR EACH ROW EXECUTE FUNCTION geoassets_test_fail_photo_path();
            """);
        try
        {
            await body();
        }
        finally
        {
            await host.ExecuteAsync("""
                DROP TRIGGER IF EXISTS geoassets_test_fail_photo_path ON assets;
                DROP FUNCTION IF EXISTS geoassets_test_fail_photo_path();
                """);
        }
    }

    private static Task<long> AssetCountAsync(AuthHost host) =>
        Db.ScalarAsync<long>(host.ConnectionString, "SELECT count(*) FROM assets");

    private static Task<string> StoredPhotoPathAsync(AuthHost host, long id) =>
        Db.ScalarAsync<string>(host.ConnectionString, $"SELECT photo_path FROM assets WHERE id = {id}");

    private static string FullPath(string root, string relative) =>
        Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));

    private sealed class PhotoWorkspace(AuthHost host, string root) : IDisposable
    {
        public AuthHost Host { get; } = host;
        public string Root { get; } = root;

        public static async Task<PhotoWorkspace> StartAsync(PostGisFixture db)
        {
            var root = Path.Combine(Path.GetTempPath(), "geoassets-tests", "photos-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            var host = await AuthHost.StartAsync(db,
                settings: new Dictionary<string, string?> { ["Photos:Root"] = root });
            return new PhotoWorkspace(host, root);
        }

        public void Dispose()
        {
            Host.Dispose();
            try
            {
                if (Directory.Exists(Root)) Directory.Delete(Root, recursive: true);
            }
            catch (IOException)
            {
            }
        }
    }
}
