using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using GeoAssets.Api.Shared;
using GeoAssets.Api.Shared.Domain;
using GeoAssets.Tests.Integration.Auth;
using static GeoAssets.Tests.Integration.Assets.AssetHost;

namespace GeoAssets.Tests.Integration.Assets;

/// <summary>
/// T-11 part 1 - archive (soft delete) and archived-asset 404s on the real database (FR-14, R-01, R-02, NFR-05):
/// TC-046 (API), TC-047, TC-048 and the parallel case of TC-083.
/// </summary>
[Collection(PostGisCollection.Name)]
public class AssetArchiveTests(PostGisFixture db)
{
    [Fact]
    public async Task TC046_Archive_Returns204_HidesTheAsset_KeepsItsPhotoFile_AndMarksTheRow()
    {
        using var workspace = await ArchiveWorkspace.StartAsync(db);
        using var admin = await SignedInAsync(workspace.Host);
        var category = await CreateCategoryAsync(admin);
        var created = await CreateWithPhotoAsync(admin, category.Id);
        Assert.NotEmpty(PhotoFiles(workspace.Root, created.Id));

        var response = await DeleteAsync(admin, created.Id, created.Version);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await GetAssetAsync(admin, created.Id)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/api/assets/{created.Id}/photo")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/api/assets/{created.Id}/thumbnail")).StatusCode);

        var row = await Db.ScalarAsync<string>(workspace.Host.ConnectionString,
            $"SELECT is_archived::text || '|' || (archived_at IS NOT NULL)::text || '|' || (photo_path IS NOT NULL)::text " +
            $"FROM assets WHERE id = {created.Id}");
        Assert.Equal("true|true|true", row); // archived, archived_at set, photo path kept (no restore UI, nothing deleted)
        Assert.NotEmpty(PhotoFiles(workspace.Root, created.Id));
    }

    [Fact]
    public async Task TC046_Archive_WithoutIfMatch_IsInvalidValue_AndAStaleVersionIsConflict()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var category = await CreateCategoryAsync(admin);
        var created = await CreateAsync(admin, category.Id);

        var withoutHeader = await DeleteAsync(admin, created.Id, ifMatch: null);
        Assert.Equal(HttpStatusCode.BadRequest, withoutHeader.StatusCode);
        Assert.Equal([ErrorCodes.InvalidValue], FieldCodes(await ProblemAsync(withoutHeader), "version"));

        // Someone saves the asset, so the version the admin holds is stale.
        var saved = await PutAsync(admin, created.Id, Form(
            name: Unique("Saved first"), categoryId: category.Id.ToString(), status: AssetStatuses.NeedsMaintenance,
            lat: RiyadhLat.ToString(CultureInfo.InvariantCulture), lng: RiyadhLng.ToString(CultureInfo.InvariantCulture),
            version: created.Version.ToString(CultureInfo.InvariantCulture)));
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);

        var stale = await DeleteAsync(admin, created.Id, created.Version);
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        Assert.Equal(ErrorCodes.Conflict, (await ProblemAsync(stale)).GetProperty("code").GetString());
        Assert.Equal(HttpStatusCode.OK, (await GetAssetAsync(admin, created.Id)).StatusCode); // still active

        var current = (await GetAsync(admin, created.Id)).Version;
        Assert.Equal(HttpStatusCode.NoContent, (await DeleteAsync(admin, created.Id, current)).StatusCode);
    }

    [Fact]
    public async Task TC046_ArchiveOfAnUnknownOrAlreadyArchivedAsset_Returns404()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var category = await CreateCategoryAsync(admin);
        var created = await CreateAsync(admin, category.Id);
        const long unknownId = 2_000_000_000;

        Assert.Equal(HttpStatusCode.NotFound, (await DeleteAsync(admin, unknownId, 1)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await DeleteAsync(admin, created.Id, created.Version)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await DeleteAsync(admin, created.Id, created.Version)).StatusCode);
    }

    [Fact]
    public async Task TC067_PhotoWithAVersionQuery_IsServedLikeThePlainPhoto_WithTheSameCacheHeaders()
    {
        // The SPA adds ?v=<version> so a replaced photo is not served from the browser cache (D-57 choice b).
        // The endpoint ignores the query; the cache headers of ADR-010 stay as they are (TC-067).
        using var workspace = await ArchiveWorkspace.StartAsync(db);
        using var admin = await SignedInAsync(workspace.Host);
        var category = await CreateCategoryAsync(admin);
        var created = await CreateWithPhotoAsync(admin, category.Id);

        var plain = await admin.GetAsync($"/api/assets/{created.Id}/photo");
        var versioned = await admin.GetAsync($"/api/assets/{created.Id}/photo?v={created.Version}");

        Assert.Equal(HttpStatusCode.OK, plain.StatusCode);
        Assert.Equal(HttpStatusCode.OK, versioned.StatusCode);
        Assert.Equal(await plain.Content.ReadAsByteArrayAsync(), await versioned.Content.ReadAsByteArrayAsync());
        Assert.Equal("image/jpeg", versioned.Content.Headers.ContentType?.MediaType);
        Assert.Equal(plain.Headers.GetValues("Cache-Control"), versioned.Headers.GetValues("Cache-Control"));
        var cacheControl = versioned.Headers.CacheControl;
        Assert.NotNull(cacheControl);
        Assert.True(cacheControl!.Private);
        Assert.Equal(TimeSpan.FromSeconds(300), cacheControl.MaxAge);
    }

    [Fact]
    public async Task TC047_TheNumberOfAnArchivedAsset_IsNeverGivenToAnotherAsset()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var category = await CreateCategoryAsync(admin);
        var archived = await CreateAsync(admin, category.Id);
        Assert.Equal(HttpStatusCode.NoContent, (await DeleteAsync(admin, archived.Id, archived.Version)).StatusCode);

        var next = await CreateAsync(admin, category.Id);
        var after = await CreateAsync(admin, category.Id);

        Assert.NotEqual(archived.AssetNumber, next.AssetNumber);
        Assert.NotEqual(archived.AssetNumber, after.AssetNumber);
        Assert.True(int.Parse(next.AssetNumber["AST-".Length..], CultureInfo.InvariantCulture) >
                    int.Parse(archived.AssetNumber["AST-".Length..], CultureInfo.InvariantCulture));
        var stillStored = await Db.ScalarAsync<string>(host.ConnectionString,
            $"SELECT asset_number FROM assets WHERE id = {archived.Id} AND is_archived");
        Assert.Equal(archived.AssetNumber, stillStored); // R-01: the number stays with the archived row
    }

    [Fact]
    public async Task TC048_ArchivedAsset_Returns404_OnRead_Photo_Thumbnail_Edit_AndArchiveAgain()
    {
        using var workspace = await ArchiveWorkspace.StartAsync(db);
        using var admin = await SignedInAsync(workspace.Host);
        var category = await CreateCategoryAsync(admin);
        var created = await CreateWithPhotoAsync(admin, category.Id);
        Assert.Equal(HttpStatusCode.NoContent, (await DeleteAsync(admin, created.Id, created.Version)).StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await GetAssetAsync(admin, created.Id)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/api/assets/{created.Id}/photo")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/api/assets/{created.Id}/thumbnail")).StatusCode);

        var edit = await PutAsync(admin, created.Id, Form(
            name: Unique("Edit archived"), categoryId: category.Id.ToString(), status: AssetStatuses.Good,
            lat: RiyadhLat.ToString(CultureInfo.InvariantCulture), lng: RiyadhLng.ToString(CultureInfo.InvariantCulture),
            version: created.Version.ToString(CultureInfo.InvariantCulture)));
        Assert.Equal(HttpStatusCode.NotFound, edit.StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await DeleteAsync(admin, created.Id, created.Version)).StatusCode);
    }

    [Fact]
    public async Task TC083_ArchiveAndStatusChangeInParallel_LeaveOneConsistentRow()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var category = await CreateCategoryAsync(admin);

        for (var round = 0; round < 5; round++)
        {
            var created = await CreateAsync(admin, category.Id);
            var edit = PutAsync(admin, created.Id, Form(
                name: created.Name, categoryId: category.Id.ToString(), status: AssetStatuses.OutOfService,
                lat: RiyadhLat.ToString(CultureInfo.InvariantCulture), lng: RiyadhLng.ToString(CultureInfo.InvariantCulture),
                version: created.Version.ToString(CultureInfo.InvariantCulture)));
            var archive = DeleteAsync(admin, created.Id, created.Version);
            var responses = await Task.WhenAll(edit, archive);

            // Both writes carry the same version, so exactly one of them can win (TC-083, task-specs T-11).
            var editWon = responses[0].StatusCode == HttpStatusCode.OK;
            var archiveWon = responses[1].StatusCode == HttpStatusCode.NoContent;
            Assert.True(editWon ^ archiveWon, $"round {round}: edit {responses[0].StatusCode}, archive {responses[1].StatusCode}");
            Assert.True(responses[editWon ? 1 : 0].StatusCode is HttpStatusCode.Conflict or HttpStatusCode.NotFound);

            var row = await Db.ScalarAsync<string>(host.ConnectionString,
                $"SELECT is_archived::text || '|' || status FROM assets WHERE id = {created.Id}");
            Assert.Equal(editWon ? $"false|{AssetStatuses.OutOfService}" : $"true|{AssetStatuses.Good}", row);
        }
    }

    private static async Task<AssetDto> CreateWithPhotoAsync(TestBrowser admin, int categoryId)
    {
        var response = await PostAsync(admin, Form(
            name: Unique("Photo asset"), categoryId: categoryId.ToString(), status: AssetStatuses.Good,
            lat: RiyadhLat.ToString(CultureInfo.InvariantCulture), lng: RiyadhLng.ToString(CultureInfo.InvariantCulture),
            photo: PhotoFixtures.Jpeg(64, 64)));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AssetDto>())!;
    }

    /// <summary>DELETE with an <c>If-Match</c> header of the given version (task-specs T-11 Q5, D-57 Q4); null sends none.</summary>
    private static Task<HttpResponseMessage> DeleteAsync(TestBrowser browser, long id, uint? version) =>
        DeleteAsync(browser, id, version?.ToString(CultureInfo.InvariantCulture));

    private static Task<HttpResponseMessage> DeleteAsync(TestBrowser browser, long id, string? ifMatch)
    {
        var request = new HttpRequestMessage(HttpMethod.Delete, $"/api/assets/{id}");
        if (ifMatch is not null) request.Headers.TryAddWithoutValidation("If-Match", ifMatch);
        return browser.SendAsync(request);
    }

    private static string[] PhotoFiles(string root, long assetId)
    {
        var folder = Path.Combine(root, assetId.ToString(CultureInfo.InvariantCulture));
        return Directory.Exists(folder) ? Directory.GetFiles(folder) : [];
    }

    /// <summary>A photo root for one test, as in the photo tests: the file system store is real, the folder is temporary.</summary>
    private sealed class ArchiveWorkspace(AuthHost host, string root) : IDisposable
    {
        public AuthHost Host { get; } = host;
        public string Root { get; } = root;

        public static async Task<ArchiveWorkspace> StartAsync(PostGisFixture db)
        {
            var root = Path.Combine(Path.GetTempPath(), "geoassets-tests", "archive-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            var host = await AuthHost.StartAsync(db, settings: new Dictionary<string, string?> { ["Photos:Root"] = root });
            return new ArchiveWorkspace(host, root);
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
