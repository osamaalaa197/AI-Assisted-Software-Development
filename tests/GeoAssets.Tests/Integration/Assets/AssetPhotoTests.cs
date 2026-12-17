using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using GeoAssets.Api.Infrastructure;
using GeoAssets.Api.Shared;
using GeoAssets.Api.Shared.Domain;
using GeoAssets.Tests.Integration.Auth;
using SkiaSharp;
using static GeoAssets.Tests.Integration.Assets.AssetHost;

namespace GeoAssets.Tests.Integration.Assets;

/// <summary>
/// T-08 part 3 - photo storage, re-encode, serving and upload/replace/remove (ADR-010 v1.1, FR-13, FR-15, FR-25):
/// TC-029, TC-030, TC-034 (API), TC-066, TC-067 (photo headers) and TC-075.
/// </summary>
[Collection(PostGisCollection.Name)]
public class AssetPhotoTests(PostGisFixture db)
{
    private const int FiveMiB = 5 * 1024 * 1024;
    private const int SixMiB = 6 * 1024 * 1024;

    [Fact]
    public async Task TC029_InvalidImages_ArePhotoType_OversizedHeadersArePhotoDimensions_AndStoredPhotoIsReencoded()
    {
        using var workspace = await PhotoWorkspace.StartAsync(db);
        using var admin = await SignedInAsync(workspace.Host);
        var category = await CreateCategoryAsync(admin);
        var before = await AssetCountAsync(workspace.Host);

        byte[] exe = [.. Encoding.ASCII.GetBytes("MZ"), .. new byte[200]];
        byte[] gif = [.. Encoding.ASCII.GetBytes("GIF89a"), .. new byte[200]];
        byte[] gifWithJpeg = [.. Encoding.ASCII.GetBytes("GIF89a"), .. PhotoFixtures.Jpeg(32, 32)];
        foreach (var (bytes, name, contentType) in new[]
                 {
                     (exe, "renamed.exe.jpg", "image/jpeg"),
                     (gif, "picture.jpg", "image/jpeg"),
                     (gifWithJpeg, "polyglot.png", "image/png"),
                 })
        {
            var response = await PostPhotoAsync(admin, category.Id, bytes, name, contentType);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal([ErrorCodes.PhotoType], FieldCodes(await ProblemAsync(response), "photo"));
        }

        foreach (var huge in new[] { PhotoFixtures.PngWithDimensions(8001, 1), PhotoFixtures.PngWithDimensions(7000, 7000) })
        {
            var response = await PostPhotoAsync(admin, category.Id, huge, "huge.png", "image/png");
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal([ErrorCodes.PhotoDimensions], FieldCodes(await ProblemAsync(response), "photo"));
        }

        Assert.Equal(before, await AssetCountAsync(workspace.Host));
        Assert.Empty(Directory.EnumerateFiles(workspace.Root, "*", SearchOption.AllDirectories));

        var baseJpeg = PhotoFixtures.Jpeg(640, 480);
        var withTrailer = PhotoFixtures.PadTo(baseJpeg, baseJpeg.Length + 512);
        Encoding.ASCII.GetBytes("PAYLOAD").CopyTo(withTrailer, withTrailer.Length - 7);
        var createdResponse = await PostPhotoAsync(admin, category.Id, withTrailer, "clean.jpg", "image/jpeg");
        Assert.Equal(HttpStatusCode.Created, createdResponse.StatusCode);
        var created = (await createdResponse.Content.ReadFromJsonAsync<AssetDto>())!;
        Assert.True(created.HasPhoto);

        var storedPath = await StoredPhotoPathAsync(workspace.Host, created.Id);
        var stored = await File.ReadAllBytesAsync(FullPath(workspace.Root, storedPath));
        Assert.False(stored.AsSpan().SequenceEqual(withTrailer));
        Assert.False(PhotoFixtures.ContainsAscii(stored, "PAYLOAD"));
        Assert.Equal((byte)0xFF, stored[0]);
        Assert.Equal((byte)0xD8, stored[1]);
        using var decoded = SKBitmap.Decode(stored);
        Assert.NotNull(decoded);
        Assert.Equal((640, 480), (decoded.Width, decoded.Height));
    }

    [Fact]
    public async Task TC030_PhotoOfExactly5MiB_IsAccepted_5MiBPlusOne_IsPhotoSize_AndRequestOver6MiB_Is413()
    {
        using var workspace = await PhotoWorkspace.StartAsync(db);
        using var admin = await SignedInAsync(workspace.Host);
        var category = await CreateCategoryAsync(admin);
        var baseJpeg = PhotoFixtures.Jpeg(320, 240);
        var before = await AssetCountAsync(workspace.Host);

        var exactlyFive = PhotoFixtures.PadTo(baseJpeg, FiveMiB);
        var accepted = await PostPhotoAsync(admin, category.Id, exactlyFive, "five.jpg", "image/jpeg");
        Assert.Equal(HttpStatusCode.Created, accepted.StatusCode);
        var asset = (await accepted.Content.ReadFromJsonAsync<AssetDto>())!;
        Assert.True(asset.HasPhoto);
        Assert.Equal(before + 1, await AssetCountAsync(workspace.Host));

        var overFive = PhotoFixtures.PadTo(baseJpeg, FiveMiB + 1);
        var tooBig = await PostPhotoAsync(admin, category.Id, overFive, "over.jpg", "image/jpeg");
        Assert.Equal(HttpStatusCode.BadRequest, tooBig.StatusCode);
        Assert.Equal([ErrorCodes.PhotoSize], FieldCodes(await ProblemAsync(tooBig), "photo"));
        Assert.Equal(before + 1, await AssetCountAsync(workspace.Host));

        var overSix = new byte[SixMiB];
        baseJpeg.CopyTo(overSix, 0);
        var tooLargeRequest = await PostPhotoAsync(admin, category.Id, overSix, "six.jpg", "image/jpeg");
        Assert.Equal((HttpStatusCode)413, tooLargeRequest.StatusCode);
        var problem = await ProblemAsync(tooLargeRequest);
        Assert.Equal(ErrorCodes.InvalidValue, problem.GetProperty("code").GetString());
        Assert.Equal(before + 1, await AssetCountAsync(workspace.Host));

        // The refused uploads must not leave even a temporary file behind.
        var files = Directory.EnumerateFiles(workspace.Root, "*", SearchOption.AllDirectories).ToList();
        var storedPath = await StoredPhotoPathAsync(workspace.Host, asset.Id);
        Assert.Equal(2, files.Count); // original + thumbnail of the one accepted asset only
        Assert.All(files, f => Assert.StartsWith(Path.GetDirectoryName(FullPath(workspace.Root, storedPath))!, f));
    }

    [Fact]
    public async Task TC034_ReplaceAndRemovePhoto_UpdateDetailsAndDeleteOldFilesAfterCommit()
    {
        using var workspace = await PhotoWorkspace.StartAsync(db);
        using var admin = await SignedInAsync(workspace.Host);
        var category = await CreateCategoryAsync(admin);
        var created = await CreateWithPhotoAsync(admin, category.Id, PhotoFixtures.Jpeg(640, 480));
        Assert.True(created.HasPhoto);

        var oldPath = await StoredPhotoPathAsync(workspace.Host, created.Id);
        Assert.True(File.Exists(FullPath(workspace.Root, oldPath)));
        Assert.True(File.Exists(FullPath(workspace.Root, FilePhotoStore.ThumbnailPath(oldPath))));
        Assert.Equal(HttpStatusCode.OK, (await GetPhotoAsync(admin, created.Id)).StatusCode);

        // An edit without photo/removePhoto keeps the existing photo and file.
        var keepResponse = await UpdateAsync(admin, created, category.Id);
        Assert.Equal(HttpStatusCode.OK, keepResponse.StatusCode);
        var kept = (await keepResponse.Content.ReadFromJsonAsync<AssetDto>())!;
        Assert.True(kept.HasPhoto);
        Assert.Equal(oldPath, await StoredPhotoPathAsync(workspace.Host, created.Id));

        // Replace with a PNG: details point at the new image, the old files are gone after commit.
        var replacedResponse = await UpdateAsync(admin, kept, category.Id, PhotoFixtures.Png(320, 240), "new.png", "image/png");
        Assert.Equal(HttpStatusCode.OK, replacedResponse.StatusCode);
        var replaced = (await replacedResponse.Content.ReadFromJsonAsync<AssetDto>())!;
        Assert.True(replaced.HasPhoto);
        Assert.True(replaced.Version != kept.Version);
        var pngPath = await StoredPhotoPathAsync(workspace.Host, created.Id);
        Assert.NotEqual(oldPath, pngPath);
        Assert.EndsWith(".png", pngPath);
        Assert.False(File.Exists(FullPath(workspace.Root, oldPath)));
        Assert.False(File.Exists(FullPath(workspace.Root, FilePhotoStore.ThumbnailPath(oldPath))));
        Assert.True(File.Exists(FullPath(workspace.Root, pngPath)));
        Assert.True(File.Exists(FullPath(workspace.Root, FilePhotoStore.ThumbnailPath(pngPath))));

        var photo = await GetPhotoAsync(admin, created.Id);
        Assert.Equal(HttpStatusCode.OK, photo.StatusCode);
        Assert.Equal("image/png", photo.Content.Headers.ContentType?.MediaType);
        Assert.Equal("image/png", (await GetThumbnailAsync(admin, created.Id)).Content.Headers.ContentType?.MediaType);

        // Both photo and removePhoto=true: the new photo wins (T-08 Q5).
        var bothResponse = await UpdateAsync(admin, replaced, category.Id, PhotoFixtures.Jpeg(400, 300), "winner.jpg", "image/jpeg", removePhoto: true);
        Assert.Equal(HttpStatusCode.OK, bothResponse.StatusCode);
        var both = (await bothResponse.Content.ReadFromJsonAsync<AssetDto>())!;
        Assert.True(both.HasPhoto);
        var winnerPath = await StoredPhotoPathAsync(workspace.Host, created.Id);
        Assert.NotEqual(pngPath, winnerPath);
        Assert.False(File.Exists(FullPath(workspace.Root, pngPath)));
        Assert.True(File.Exists(FullPath(workspace.Root, winnerPath)));
        Assert.Equal(HttpStatusCode.OK, (await GetPhotoAsync(admin, created.Id)).StatusCode);

        // Remove: details show no photo, endpoints return 404 and the old files are gone.
        var removedResponse = await UpdateAsync(admin, both, category.Id, removePhoto: true);
        Assert.Equal(HttpStatusCode.OK, removedResponse.StatusCode);
        var removed = (await removedResponse.Content.ReadFromJsonAsync<AssetDto>())!;
        Assert.False(removed.HasPhoto);
        Assert.Equal("", await Db.ScalarAsync<string>(workspace.Host.ConnectionString, $"SELECT coalesce(photo_path, '') FROM assets WHERE id = {created.Id}"));
        Assert.False(File.Exists(FullPath(workspace.Root, winnerPath)));
        Assert.False(File.Exists(FullPath(workspace.Root, FilePhotoStore.ThumbnailPath(winnerPath))));
        Assert.Equal(HttpStatusCode.NotFound, (await GetPhotoAsync(admin, created.Id)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await GetThumbnailAsync(admin, created.Id)).StatusCode);
        Assert.False((await GetAsync(admin, created.Id)).HasPhoto);
    }

    [Fact]
    public async Task TC066_PhotoAndAssetEndpoints_EnforceSessionRoleAndArchivedAccess()
    {
        using var workspace = await PhotoWorkspace.StartAsync(db);
        using var admin = await SignedInAsync(workspace.Host);
        var category = await CreateCategoryAsync(admin);
        var created = await CreateWithPhotoAsync(admin, category.Id, PhotoFixtures.Jpeg(320, 240));

        using var anonymous = workspace.Host.Browser();
        foreach (var response in new[]
                 {
                     await anonymous.GetAsync($"/api/assets/{created.Id}"),
                     await anonymous.GetAsync($"/api/assets/{created.Id}/photo"),
                     await anonymous.GetAsync($"/api/assets/{created.Id}/thumbnail"),
                 })
        {
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.Equal(ErrorCodes.Unauthenticated, (await ProblemAsync(response)).GetProperty("code").GetString());
        }

        using var viewer = await SignedInAsync(workspace.Host, UserRoles.Viewer);
        Assert.Equal(HttpStatusCode.OK, (await GetPhotoAsync(viewer, created.Id)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await GetThumbnailAsync(viewer, created.Id)).StatusCode);

        // A viewer cannot change another record's photo, even with the right id and version.
        var forbidden = await UpdateAsync(viewer, created, category.Id, PhotoFixtures.Png(64, 64), "viewer.png", "image/png");
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        Assert.Equal(ErrorCodes.Forbidden, (await ProblemAsync(forbidden)).GetProperty("code").GetString());
        var storedPath = await StoredPhotoPathAsync(workspace.Host, created.Id);
        Assert.True(File.Exists(FullPath(workspace.Root, storedPath)));

        // Archived assets keep their files for backup but return 404 on the photo endpoints.
        await workspace.Host.ExecuteAsync($"UPDATE assets SET is_archived = true, archived_at = now() WHERE id = {created.Id}");
        foreach (var browser in new[] { admin, viewer })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await GetPhotoAsync(browser, created.Id)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await GetThumbnailAsync(browser, created.Id)).StatusCode);
        }
        Assert.True(File.Exists(FullPath(workspace.Root, storedPath)));
    }

    [Fact]
    public async Task TC067_PhotoEndpoints_SendContentTypeDispositionPrivateCacheAndSecurityHeaders()
    {
        using var workspace = await PhotoWorkspace.StartAsync(db);
        using var admin = await SignedInAsync(workspace.Host);
        var category = await CreateCategoryAsync(admin);
        var cases = new[]
        {
            (Asset: await CreateWithPhotoAsync(admin, category.Id, PhotoFixtures.Jpeg(640, 480)), ContentType: "image/jpeg", Extension: ".jpg"),
            (Asset: await CreateWithPhotoAsync(admin, category.Id, PhotoFixtures.Png(640, 480), "photo.png", "image/png"), ContentType: "image/png", Extension: ".png"),
        };

        foreach (var (asset, contentType, extension) in cases)
        {
            foreach (var thumbnail in new[] { false, true })
            {
                var response = thumbnail
                    ? await GetThumbnailAsync(admin, asset.Id)
                    : await GetPhotoAsync(admin, asset.Id);
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                Assert.Equal(contentType, response.Content.Headers.ContentType?.MediaType);
                Assert.Equal($"inline; filename=\"{asset.AssetNumber}{extension}\"", Header(response, "Content-Disposition"));
                Assert.True(response.Headers.CacheControl?.Private);
                Assert.Equal(TimeSpan.FromMinutes(5), response.Headers.CacheControl?.MaxAge);
                Assert.Equal("nosniff", Header(response, "X-Content-Type-Options"));
                Assert.Equal("strict-origin-when-cross-origin", Header(response, "Referrer-Policy"));
                var csp = Header(response, "Content-Security-Policy");
                Assert.Contains("img-src 'self' data: https://tile.openstreetmap.org", csp);
                Assert.Contains("frame-ancestors 'none'", csp);
                Assert.NotEmpty(await response.Content.ReadAsByteArrayAsync());
            }
        }
    }

    [Fact]
    public async Task TC075_ExifMetadata_IsStrippedFromStoredPhotoAndThumbnail_WhileOrientationIsPreserved()
    {
        using var workspace = await PhotoWorkspace.StartAsync(db);
        using var admin = await SignedInAsync(workspace.Host);
        var category = await CreateCategoryAsync(admin);

        var baseJpeg = PhotoFixtures.Jpeg(640, 320, quadrants: true);
        var withExif = PhotoFixtures.JpegWithExif(baseJpeg, orientation: 6);
        Assert.True(PhotoFixtures.ContainsAscii(withExif, "Exif"));
        Assert.True(PhotoFixtures.ContainsAscii(withExif, "GeoCam"));
        Assert.True(PhotoFixtures.ContainsAscii(withExif, "GeoPhone 1"));
        Assert.True(PhotoFixtures.ContainsAscii(withExif, "2025:01:02 03:04:05"));

        var created = await CreateWithPhotoAsync(admin, category.Id, withExif, "exif.jpg", "image/jpeg");
        var storedPath = await StoredPhotoPathAsync(workspace.Host, created.Id);
        var original = await File.ReadAllBytesAsync(FullPath(workspace.Root, storedPath));
        var thumbnail = await File.ReadAllBytesAsync(FullPath(workspace.Root, FilePhotoStore.ThumbnailPath(storedPath)));

        foreach (var bytes in new[] { original, thumbnail })
        {
            Assert.False(PhotoFixtures.ContainsAscii(bytes, "Exif"));
            Assert.False(PhotoFixtures.ContainsAscii(bytes, "GeoCam"));
            Assert.False(PhotoFixtures.ContainsAscii(bytes, "GeoPhone 1"));
            Assert.False(PhotoFixtures.ContainsAscii(bytes, "2025:01:02 03:04:05"));
            Assert.NotEmpty(bytes);
        }

        // Orientation 6 (rotate 90 CW) swaps the 640x320 fixture to 320x640; the thumbnail is 160x320.
        using (var decodedOriginal = SKBitmap.Decode(original))
        {
            Assert.NotNull(decodedOriginal);
            Assert.Equal((320, 640), (decodedOriginal.Width, decodedOriginal.Height));
            var topRight = decodedOriginal.GetPixel(240, 160); // original top-left red quadrant
            Assert.True(topRight.Red > 150 && topRight.Red > topRight.Green + 60 && topRight.Red > topRight.Blue + 60,
                $"Expected the rotated red quadrant at top-right, got {topRight}.");
        }
        using (var decodedThumbnail = SKBitmap.Decode(thumbnail))
        {
            Assert.NotNull(decodedThumbnail);
            Assert.Equal((160, 320), (decodedThumbnail.Width, decodedThumbnail.Height));
            var topRight = decodedThumbnail.GetPixel(120, 80);
            Assert.True(topRight.Red > 150 && topRight.Red > topRight.Green + 60 && topRight.Red > topRight.Blue + 60,
                $"Expected the rotated red quadrant in the thumbnail, got {topRight}.");
        }
    }

    private static async Task<HttpResponseMessage> PostPhotoAsync(
        TestBrowser admin, int categoryId, byte[] photo, string fileName = "photo.jpg", string contentType = "image/jpeg")
    {
        return await PostAsync(admin, Form(
            name: Unique("Photo asset"), categoryId: categoryId.ToString(), status: AssetStatuses.Good,
            lat: RiyadhLat.ToString(CultureInfo.InvariantCulture), lng: RiyadhLng.ToString(CultureInfo.InvariantCulture),
            photo: photo, photoFileName: fileName, photoContentType: contentType));
    }

    private static async Task<AssetDto> CreateWithPhotoAsync(
        TestBrowser admin, int categoryId, byte[] photo, string fileName = "photo.jpg", string contentType = "image/jpeg")
    {
        var response = await PostPhotoAsync(admin, categoryId, photo, fileName, contentType);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AssetDto>())!;
    }

    private static Task<HttpResponseMessage> UpdateAsync(
        TestBrowser browser, AssetDto asset, int categoryId, byte[]? photo = null, string fileName = "photo.jpg",
        string contentType = "image/jpeg", bool? removePhoto = null)
    {
        return PutAsync(browser, asset.Id, Form(
            name: asset.Name, categoryId: categoryId.ToString(), status: asset.Status,
            lat: asset.Lat.ToString(CultureInfo.InvariantCulture), lng: asset.Lng.ToString(CultureInfo.InvariantCulture),
            notes: asset.Notes, version: asset.Version.ToString(CultureInfo.InvariantCulture),
            removePhoto: removePhoto is null ? null : removePhoto.Value ? "true" : "false",
            photo: photo, photoFileName: fileName, photoContentType: contentType));
    }

    private static Task<HttpResponseMessage> GetPhotoAsync(TestBrowser browser, long id) =>
        browser.GetAsync($"/api/assets/{id}/photo");

    private static Task<HttpResponseMessage> GetThumbnailAsync(TestBrowser browser, long id) =>
        browser.GetAsync($"/api/assets/{id}/thumbnail");

    private static Task<string> StoredPhotoPathAsync(AuthHost host, long id) =>
        Db.ScalarAsync<string>(host.ConnectionString, $"SELECT photo_path FROM assets WHERE id = {id}");

    private static Task<long> AssetCountAsync(AuthHost host) =>
        Db.ScalarAsync<long>(host.ConnectionString, "SELECT count(*) FROM assets");

    private static string FullPath(string root, string relative) =>
        Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));

    private static string Header(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out var values) ? string.Join(",", values)
        : response.Content.Headers.TryGetValues(name, out var contentValues) ? string.Join(",", contentValues)
        : "";

    private sealed class PhotoWorkspace(AuthHost host, string root) : IDisposable
    {
        public AuthHost Host { get; } = host;
        public string Root { get; } = root;

        public static async Task<PhotoWorkspace> StartAsync(PostGisFixture db)
        {
            var root = Path.Combine(Path.GetTempPath(), "geoassets-tests", "photos-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            var host = await AuthHost.StartAsync(db, settings: new Dictionary<string, string?> { ["Photos:Root"] = root });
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
