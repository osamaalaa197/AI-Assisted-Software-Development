using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GeoAssets.Api.Shared;
using GeoAssets.Api.Shared.Domain;
using GeoAssets.Tests.Integration.Auth;
using GeoAssets.Tests.Integration.Categories;
using static GeoAssets.Tests.Integration.Assets.AssetHost;

namespace GeoAssets.Tests.Integration.Assets;

/// <summary>
/// T-08 part 1 — create, edit and read assets (api-contract v1.4, FR-09–FR-13, FR-20, FR-22, FR-28, R-01–R-03;
/// task-specs T-08). Closes TC-026, TC-027 (API), TC-028, TC-031, TC-032 and the API-contract 404 cases.
/// </summary>
[Collection(PostGisCollection.Name)]
public class AssetTests(PostGisFixture db)
{
    [Fact]
    public async Task TC026_ValidAsset_GetsTheNextNumberAndServerRegistrationDate_AndStoresSearchText()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var category = await CreateCategoryAsync(admin);
        var name = Unique("Street light");
        var before = DateTime.UtcNow.AddSeconds(-2);

        var response = await PostAsync(admin, Form(
            name: $"  {name}  ", categoryId: category.Id.ToString(), status: AssetStatuses.Good,
            lat: RiyadhLat.ToString(System.Globalization.CultureInfo.InvariantCulture),
            lng: RiyadhLng.ToString(System.Globalization.CultureInfo.InvariantCulture),
            notes: "  near the gate  "));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = (await response.Content.ReadFromJsonAsync<AssetDto>())!;
        var after = DateTime.UtcNow.AddSeconds(2);

        Assert.Equal($"/api/assets/{created.Id}", response.Headers.Location?.OriginalString);
        Assert.Equal(name, created.Name); // trimmed, like category names (T-06 Q4)
        Assert.Equal("near the gate", created.Notes);
        Assert.Equal(AssetStatuses.Good, created.Status);
        Assert.Equal(category.Id, created.Category.Id);
        Assert.Equal((category.NameAr, category.NameEn), (created.Category.NameAr, created.Category.NameEn));
        Assert.Equal((RiyadhLat, RiyadhLng), (created.Lat, created.Lng));
        Assert.False(created.HasPhoto);
        Assert.Matches(@"^AST-\d{6}$", created.AssetNumber);
        Assert.InRange(created.RegisteredAt, before, after);
        Assert.True(created.UpdatedAt >= created.RegisteredAt);
        Assert.True(created.Version > 0);

        var sequence = await Db.ScalarAsync<long>(host.ConnectionString, "SELECT last_value FROM asset_number_seq");
        Assert.Equal($"AST-{sequence:D6}", created.AssetNumber);
        var stored = await Db.ScalarAsync<string>(host.ConnectionString,
            "SELECT search_text || '|' || ST_X(location::geometry) || '|' || ST_Y(location::geometry) " +
            $"FROM assets WHERE id = {created.Id}");
        var expectedSearch = $"{ArabicText.Normalise(name)} {ArabicText.Normalise(created.AssetNumber)}";
        Assert.StartsWith($"{expectedSearch}|", stored);
        Assert.Contains($"|{RiyadhLng}|{RiyadhLat}", stored);

        var fetched = await GetAsync(admin, created.Id);
        Assert.Equal(created, fetched);
    }

    [Fact]
    public async Task TC027_MissingNameCategoryStatusAndLocation_AreEachExplained()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var category = await CreateCategoryAsync(admin);
        var before = await AssetCountAsync(host);

        // Everything missing.
        var allMissing = await PostAsync(admin, Form());
        Assert.Equal(HttpStatusCode.BadRequest, allMissing.StatusCode);
        var problem = await ProblemAsync(allMissing);
        Assert.Equal([ErrorCodes.Required], FieldCodes(problem, "name"));
        Assert.Equal([ErrorCodes.Required], FieldCodes(problem, "categoryId"));
        Assert.Equal([ErrorCodes.Required], FieldCodes(problem, "status"));
        Assert.Equal([ErrorCodes.InvalidCoordinate], FieldCodes(problem, "lat"));
        Assert.Equal([ErrorCodes.InvalidCoordinate], FieldCodes(problem, "lng"));
        Assert.Equal(before, await AssetCountAsync(host));

        // One field missing or invalid at a time, the rest valid.
        string[] form = [category.Id.ToString(), AssetStatuses.Good, "24.7136", "46.6753"];

        var noName = await PostAsync(admin, Form(categoryId: form[0], status: form[1], lat: form[2], lng: form[3]));
        Assert.Equal([ErrorCodes.Required], FieldCodes(await ProblemAsync(noName), "name"));

        var blankName = await PostAsync(admin, Form(
            name: "   ", categoryId: form[0], status: form[1], lat: form[2], lng: form[3]));
        Assert.Equal([ErrorCodes.Required], FieldCodes(await ProblemAsync(blankName), "name"));

        var noCategory = await PostAsync(admin, Form(
            name: Unique("Asset"), status: form[1], lat: form[2], lng: form[3]));
        Assert.Equal([ErrorCodes.Required], FieldCodes(await ProblemAsync(noCategory), "categoryId"));

        var unknownCategory = await PostAsync(admin, Form(
            name: Unique("Asset"), categoryId: "999999999", status: form[1], lat: form[2], lng: form[3]));
        Assert.Equal(HttpStatusCode.BadRequest, unknownCategory.StatusCode);
        Assert.Equal([ErrorCodes.InvalidValue], FieldCodes(await ProblemAsync(unknownCategory), "categoryId"));

        var noStatus = await PostAsync(admin, Form(
            name: Unique("Asset"), categoryId: form[0], lat: form[2], lng: form[3]));
        Assert.Equal([ErrorCodes.Required], FieldCodes(await ProblemAsync(noStatus), "status"));

        var badStatus = await PostAsync(admin, Form(
            name: Unique("Asset"), categoryId: form[0], status: "BROKEN", lat: form[2], lng: form[3]));
        Assert.Equal([ErrorCodes.InvalidValue], FieldCodes(await ProblemAsync(badStatus), "status"));

        var noLat = await PostAsync(admin, Form(
            name: Unique("Asset"), categoryId: form[0], status: form[1], lng: form[3]));
        Assert.Equal([ErrorCodes.InvalidCoordinate], FieldCodes(await ProblemAsync(noLat), "lat"));

        var noLng = await PostAsync(admin, Form(
            name: Unique("Asset"), categoryId: form[0], status: form[1], lat: form[2]));
        Assert.Equal([ErrorCodes.InvalidCoordinate], FieldCodes(await ProblemAsync(noLng), "lng"));

        Assert.Equal(before, await AssetCountAsync(host));
    }

    [Fact]
    public async Task TC028_NameAndNotesBoundaries_100And1000Accepted_101And1001Refused()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var category = await CreateCategoryAsync(admin);
        var categoryId = category.Id.ToString();

        var name100 = ("N" + Guid.NewGuid().ToString("N")).PadRight(100, 'x');
        var notes1000 = ("T" + Guid.NewGuid().ToString("N")).PadRight(1000, 'y');
        var ok = await PostAsync(admin, Form(
            name: name100, categoryId: categoryId, status: AssetStatuses.Good, lat: "24.7136", lng: "46.6753",
            notes: notes1000));
        Assert.Equal(HttpStatusCode.Created, ok.StatusCode);
        var created = (await ok.Content.ReadFromJsonAsync<AssetDto>())!;
        Assert.Equal((name100, notes1000), (created.Name, created.Notes));

        var name101 = await PostAsync(admin, Form(
            name: name100 + "z", categoryId: categoryId, status: AssetStatuses.Good, lat: "24.7136", lng: "46.6753"));
        Assert.Equal(HttpStatusCode.BadRequest, name101.StatusCode);
        Assert.Equal([ErrorCodes.MaxLength], FieldCodes(await ProblemAsync(name101), "name"));

        var notes1001 = await PostAsync(admin, Form(
            name: Unique("Asset"), categoryId: categoryId, status: AssetStatuses.Good, lat: "24.7136", lng: "46.6753",
            notes: notes1000 + "z"));
        Assert.Equal(HttpStatusCode.BadRequest, notes1001.StatusCode);
        Assert.Equal([ErrorCodes.MaxLength], FieldCodes(await ProblemAsync(notes1001), "notes"));
    }

    [Fact]
    public async Task TC031_TwoAssetsMayHaveTheSameName()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var category = await CreateCategoryAsync(admin);
        var name = Unique("Shared name");

        var first = await CreateAsync(admin, category.Id, name);
        var second = await CreateAsync(admin, category.Id, name);

        Assert.Equal(name, first.Name);
        Assert.Equal(name, second.Name);
        Assert.NotEqual(first.AssetNumber, second.AssetNumber);
        Assert.NotEqual(first.Id, second.Id);
    }

    [Fact]
    public async Task TC032_EditSavesAllFields_AndIgnoresNumberAndRegistrationDateSentByClient()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var categoryA = await CreateCategoryAsync(admin);
        var categoryB = await CreateCategoryAsync(admin);
        var created = await CreateAsync(admin, categoryA.Id, notes: "old notes");

        var newName = Unique("Edited asset");
        var response = await PutAsync(admin, created.Id, Form(
            name: newName, categoryId: categoryB.Id.ToString(), status: AssetStatuses.NeedsMaintenance,
            lat: JeddahLat.ToString(System.Globalization.CultureInfo.InvariantCulture),
            lng: JeddahLng.ToString(System.Globalization.CultureInfo.InvariantCulture),
            notes: "new notes", version: created.Version.ToString(),
            extra:
            [
                new KeyValuePair<string, string>("assetNumber", "AST-999999"),
                new KeyValuePair<string, string>("registeredAt", "2000-01-01T00:00:00Z"),
            ]));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = (await response.Content.ReadFromJsonAsync<AssetDto>())!;

        Assert.Equal(created.Id, updated.Id);
        Assert.Equal(created.AssetNumber, updated.AssetNumber); // R-01: never updated
        Assert.Equal(created.RegisteredAt, updated.RegisteredAt); // server time, never updated
        Assert.Equal(newName, updated.Name);
        Assert.Equal(categoryB.Id, updated.Category.Id);
        Assert.Equal(AssetStatuses.NeedsMaintenance, updated.Status);
        Assert.Equal((JeddahLat, JeddahLng), (updated.Lat, updated.Lng));
        Assert.Equal("new notes", updated.Notes);
        Assert.True(updated.Version != created.Version);
        Assert.Equal(updated, await GetAsync(admin, created.Id));

        var stored = await Db.ScalarAsync<string>(host.ConnectionString,
            $"SELECT asset_number || '|' || search_text || '|' || registered_at::text FROM assets WHERE id = {created.Id}");
        var expectedSearch = $"{ArabicText.Normalise(newName)} {ArabicText.Normalise(created.AssetNumber)}";
        Assert.StartsWith($"{created.AssetNumber}|{expectedSearch}|", stored);
    }

    [Fact]
    public async Task TC032_PutWithoutVersion_IsRefusedWithInvalidValue()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var category = await CreateCategoryAsync(admin);
        var created = await CreateAsync(admin, category.Id);

        var response = await PutAsync(admin, created.Id, Form(
            name: Unique("Asset"), categoryId: category.Id.ToString(), status: AssetStatuses.Good,
            lat: "24.7136", lng: "46.6753"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal([ErrorCodes.InvalidValue], FieldCodes(await ProblemAsync(response), "version"));
    }

    [Fact]
    public async Task TC032_UnknownOrArchivedAsset_Returns404_OnReadAndEdit()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var category = await CreateCategoryAsync(admin);
        var archivedId = await CategoryHost.InsertAssetAsync(host, category.Id, archived: true);
        const long unknownId = 2_000_000_000;

        Assert.Equal(HttpStatusCode.NotFound, (await GetAssetAsync(admin, unknownId)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await GetAssetAsync(admin, archivedId)).StatusCode);
        Assert.Equal("INVALID_VALUE", (await ProblemAsync(await GetAssetAsync(admin, archivedId))).GetProperty("code").GetString());

        foreach (var id in new[] { unknownId, archivedId })
        {
            var response = await PutAsync(admin, id, Form(
                name: Unique("Asset"), categoryId: category.Id.ToString(), status: AssetStatuses.Good,
                lat: "24.7136", lng: "46.6753", version: "1"));
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
    }

    private static Task<long> AssetCountAsync(AuthHost host) =>
        Db.ScalarAsync<long>(host.ConnectionString, "SELECT count(*) FROM assets");
}
