using System.Net;
using System.Net.Http.Json;
using GeoAssets.Api.Shared;
using GeoAssets.Api.Shared.Domain;
using GeoAssets.Tests.Integration.Auth;
using static GeoAssets.Tests.Integration.Categories.CategoryHost;

namespace GeoAssets.Tests.Integration.Categories;

/// <summary>
/// T-06 part 2 — <c>/api/categories</c> (api-contract v1.4; FR-17, FR-18, R-04; data-model §categories) on real
/// PostGIS: TC-020 required names, TC-021 uniqueness per language, TC-022 rename keeps assets, TC-023 delete guard,
/// TC-024 delete unused. Error bodies as accepted for T-06 (Q1–Q4, Q6).
/// </summary>
[Collection(PostGisCollection.Name)]
public class CategoryTests(PostGisFixture db)
{
    // ---- TC-020: add with both names; missing either → REQUIRED ----

    [Fact]
    public async Task TC020_AddWithBothNames_IsSaved_AsTyped_WithItsNormalisedArabicName()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var ar = Unique("إشارةٌ مرورية");
        var en = Unique("Traffic Signs");

        var response = await PostAsync(admin, new { nameAr = ar, nameEn = en });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = (await response.Content.ReadFromJsonAsync<CategoryDto>())!;
        Assert.Equal(new CategoryDto(created.Id, ar, en, 0), created);
        Assert.Equal($"/api/categories/{created.Id}", response.Headers.Location?.OriginalString);
        Assert.Contains(created, await ListAsync(admin));
        var stored = await Db.ScalarAsync<string>(host.ConnectionString,
            $"SELECT name_ar || '|' || name_ar_norm || '|' || name_en FROM categories WHERE id = {created.Id}");
        Assert.Equal($"{ar}|{ArabicText.Normalise(ar)}|{en}", stored); // FR-28: stored text unchanged
    }

    [Fact]
    public async Task TC020_NamesAreTrimmed_BeforeTheyAreSaved()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var ar = Unique("حدائق");
        var en = Unique("Gardens");

        var created = await CreateAsync(admin, $"  {ar} ", $"\t{en}  ");

        Assert.Equal((ar, en), (created.NameAr, created.NameEn));
    }

    [Theory]
    [InlineData(null, "Lamps", "nameAr")]
    [InlineData("", "Lamps", "nameAr")]
    [InlineData("   ", "Lamps", "nameAr")]
    [InlineData("مصابيح", null, "nameEn")]
    [InlineData("مصابيح", " ", "nameEn")]
    public async Task TC020_MissingEitherName_IsRefusedWithRequired_OnThatField(string? ar, string? en, string field)
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var before = await CountAsync(host);

        var response = await PostAsync(admin, new { nameAr = ar, nameEn = en });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await ProblemAsync(response);
        Assert.Equal(ErrorCodes.Required, problem.GetProperty("code").GetString());
        Assert.Equal([ErrorCodes.Required], FieldCodes(problem, field));
        Assert.Equal(before, await CountAsync(host));
    }

    [Fact]
    public async Task TC020_BothMissing_ListsBothFields()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);

        var problem = await ProblemAsync(await PostAsync(admin, new { }));

        Assert.Equal([ErrorCodes.Required], FieldCodes(problem, "nameAr"));
        Assert.Equal([ErrorCodes.Required], FieldCodes(problem, "nameEn"));
    }

    [Fact]
    public async Task TC020_NameLongerThan100_IsRefusedWithMaxLength_AndExactly100IsAccepted()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var hundred = Unique("ن") + new string('ن', 100);
        hundred = hundred[..100];

        var tooLong = await PostAsync(admin, new { nameAr = Unique("ل"), nameEn = new string('x', 101) });
        var problem = await ProblemAsync(tooLong);

        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
        Assert.Equal(ErrorCodes.MaxLength, problem.GetProperty("code").GetString());
        Assert.Equal([ErrorCodes.MaxLength], FieldCodes(problem, "nameEn"));
        Assert.Equal(100, (await CreateAsync(admin, hundred)).NameAr.Length);
    }

    [Fact]
    public async Task TC020_TwoDifferentErrors_TopLevelCodeIsTheFirstFieldsCode_AndEachFieldHasItsOwn()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);

        var problem = await ProblemAsync(await PostAsync(admin, new { nameAr = "", nameEn = new string('x', 101) }));

        Assert.Equal(ErrorCodes.Required, problem.GetProperty("code").GetString());
        Assert.Equal([ErrorCodes.Required], FieldCodes(problem, "nameAr"));
        Assert.Equal([ErrorCodes.MaxLength], FieldCodes(problem, "nameEn"));
    }

    [Fact]
    public async Task TC020_EditWithAMissingName_IsRefusedWithRequired_AndNothingChanges()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var category = await CreateAsync(admin);

        var response = await PutAsync(admin, category.Id, new { nameAr = category.NameAr, nameEn = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal([ErrorCodes.Required], FieldCodes(await ProblemAsync(response), "nameEn"));
        Assert.Contains(category, await ListAsync(admin));
    }

    // ---- TC-021: duplicate name in the same language → CATEGORY_NAME_TAKEN ----

    [Theory]
    [InlineData("اشارة", "إشارة")]   // hamza
    [InlineData("مدرسه", "مدرسة")]   // ta marbuta
    [InlineData("مستشفى", "مستشفي")] // alef maqsura
    [InlineData("شارع", "شـارِع")]   // tatweel + diacritic
    public async Task TC021_ArabicNameEqualAfterNormalisation_IsTaken_OnTheArabicField(string first, string second)
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var suffix = Guid.NewGuid().ToString("N")[..10];
        await CreateAsync(admin, $"{first} {suffix}");

        var response = await PostAsync(admin, new { nameAr = $"{second} {suffix}", nameEn = Unique("Other") });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await ProblemAsync(response);
        Assert.Equal(ErrorCodes.CategoryNameTaken, problem.GetProperty("code").GetString());
        Assert.Equal([ErrorCodes.CategoryNameTaken], FieldCodes(problem, "nameAr"));
        Assert.Empty(FieldCodes(problem, "nameEn"));
    }

    [Fact]
    public async Task TC021_EnglishNameDifferingOnlyInCase_IsTaken_OnTheEnglishField()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var en = Unique("Water Meters");
        await CreateAsync(admin, en: en);

        var response = await PostAsync(admin, new { nameAr = Unique("عدادات"), nameEn = en.ToUpperInvariant() });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await ProblemAsync(response);
        Assert.Equal(ErrorCodes.CategoryNameTaken, problem.GetProperty("code").GetString());
        Assert.Equal([ErrorCodes.CategoryNameTaken], FieldCodes(problem, "nameEn"));
        Assert.Empty(FieldCodes(problem, "nameAr"));
    }

    [Fact]
    public async Task TC021_BothNamesTaken_ListsBothFields()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var existing = await CreateAsync(admin);

        var problem = await ProblemAsync(await PostAsync(admin, new { nameAr = existing.NameAr, nameEn = existing.NameEn.ToLowerInvariant() }));

        Assert.Equal([ErrorCodes.CategoryNameTaken], FieldCodes(problem, "nameAr"));
        Assert.Equal([ErrorCodes.CategoryNameTaken], FieldCodes(problem, "nameEn"));
    }

    [Fact]
    public async Task TC021_RenameToAnotherCategorysName_IsTaken()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var first = await CreateAsync(admin);
        var second = await CreateAsync(admin);

        var response = await PutAsync(admin, second.Id, new { nameAr = second.NameAr, nameEn = first.NameEn.ToUpperInvariant() });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal([ErrorCodes.CategoryNameTaken], FieldCodes(await ProblemAsync(response), "nameEn"));
        Assert.Contains(second, await ListAsync(admin));
    }

    [Fact]
    public async Task TC021_RenameToItsOwnName_OrOnlyChangingCaseOrHamza_IsAllowed()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var suffix = Guid.NewGuid().ToString("N")[..10];
        var category = await CreateAsync(admin, $"اشارة {suffix}", $"signs {suffix}");

        var same = await PutAsync(admin, category.Id, new { nameAr = category.NameAr, nameEn = category.NameEn });
        var variant = await PutAsync(admin, category.Id, new { nameAr = $"إشارة {suffix}", nameEn = $"Signs {suffix}" });

        Assert.Equal(HttpStatusCode.OK, same.StatusCode);
        Assert.Equal(HttpStatusCode.OK, variant.StatusCode);
        Assert.Equal(new CategoryDto(category.Id, $"إشارة {suffix}", $"Signs {suffix}", 0),
            await variant.Content.ReadFromJsonAsync<CategoryDto>());
    }

    [Fact]
    public async Task TC021_ConcurrentAddsOfTheSameName_OneIsSaved_TheOtherIsTaken_NeverA500()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var ar = Unique("متزامن");

        var responses = await Task.WhenAll(Enumerable.Range(0, 6).Select(i =>
            PostAsync(admin, new { nameAr = ar, nameEn = Unique("Concurrent") })));

        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.All(responses.Where(r => r.StatusCode != HttpStatusCode.Created),
            r => Assert.Equal(HttpStatusCode.Conflict, r.StatusCode));
    }

    // ---- TC-022: rename → its assets show the new name ----

    [Fact]
    public async Task TC022_Rename_KeepsItsAssets_WhichNowShowTheNewName()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var category = await CreateAsync(admin);
        var active = await InsertAssetAsync(host, category.Id);
        var archived = await InsertAssetAsync(host, category.Id, archived: true);
        var newAr = Unique("اسم جديد");
        var newEn = Unique("New name");

        var response = await PutAsync(admin, category.Id, new { nameAr = newAr, nameEn = newEn });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new CategoryDto(category.Id, newAr, newEn, 1), await response.Content.ReadFromJsonAsync<CategoryDto>());
        var shown = await Db.ListAsync<string>(host.ConnectionString,
            "SELECT c.name_ar || '|' || c.name_en FROM assets a JOIN categories c ON c.id = a.category_id " +
            $"WHERE a.id IN ({active}, {archived}) ORDER BY a.id");
        Assert.Equal([$"{newAr}|{newEn}", $"{newAr}|{newEn}"], shown);
        Assert.Equal(ArabicText.Normalise(newAr), await Db.ScalarAsync<string>(host.ConnectionString,
            $"SELECT name_ar_norm FROM categories WHERE id = {category.Id}"));
    }

    [Fact]
    public async Task TC022_List_CountsActiveAssetsOnly_InIdOrder()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var first = await CreateAsync(admin);
        var second = await CreateAsync(admin);
        await InsertAssetAsync(host, second.Id);
        await InsertAssetAsync(host, second.Id);
        await InsertAssetAsync(host, second.Id, archived: true);

        var list = await ListAsync(admin);

        Assert.Equal(list.OrderBy(c => c.Id).Select(c => c.Id), list.Select(c => c.Id));
        Assert.Equal(0, list.Single(c => c.Id == first.Id).AssetCount);
        Assert.Equal(2, list.Single(c => c.Id == second.Id).AssetCount);
    }

    [Fact]
    public async Task TC022_Viewer_CanListCategories()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var category = await CreateAsync(admin);
        using var viewer = await SignedInAsync(host, UserRoles.Viewer);

        var list = await ListAsync(viewer);

        Assert.Contains(category, list);
    }

    [Fact]
    public async Task TC022_EditOrDeleteOfAnUnknownCategory_Is404()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);

        var edit = await PutAsync(admin, int.MaxValue, new { nameAr = Unique("س"), nameEn = Unique("S") });
        var delete = await DeleteAsync(admin, int.MaxValue);

        Assert.Equal(HttpStatusCode.NotFound, edit.StatusCode);
        Assert.Equal(ErrorCodes.InvalidValue, (await ProblemAsync(edit)).GetProperty("code").GetString());
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
        Assert.Equal(ErrorCodes.InvalidValue, (await ProblemAsync(delete)).GetProperty("code").GetString());
    }

    // ---- TC-023: delete a category used by an active or archived asset → CATEGORY_IN_USE with count ----

    [Fact]
    public async Task TC023_DeleteUsedByActiveAsset_IsRefusedWithCount()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var category = await CreateAsync(admin);
        await InsertAssetAsync(host, category.Id);
        await InsertAssetAsync(host, category.Id);

        await AssertInUseAsync(admin, category, expectedCount: 2);
    }

    [Fact]
    public async Task TC023_DeleteUsedOnlyByArchivedAsset_IsRefused_AndTheCountIncludesArchived()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var category = await CreateAsync(admin);
        await InsertAssetAsync(host, category.Id);
        await InsertAssetAsync(host, category.Id, archived: true);
        var archivedOnly = await CreateAsync(admin);
        await InsertAssetAsync(host, archivedOnly.Id, archived: true);

        await AssertInUseAsync(admin, category, expectedCount: 2);
        await AssertInUseAsync(admin, archivedOnly, expectedCount: 1);
        Assert.Equal(0, (await ListAsync(admin)).Single(c => c.Id == archivedOnly.Id).AssetCount);
    }

    // ---- TC-024: delete an unused category → removed ----

    [Fact]
    public async Task TC024_DeleteUnusedCategory_IsRemoved()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var category = await CreateAsync(admin);

        var response = await DeleteAsync(admin, category.Id);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.DoesNotContain(await ListAsync(admin), c => c.Id == category.Id);
        Assert.Equal(HttpStatusCode.NotFound, (await DeleteAsync(admin, category.Id)).StatusCode);
    }

    [Fact]
    public async Task TC024_DeletedCategorysNames_CanBeUsedAgain()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var category = await CreateAsync(admin);
        await DeleteAsync(admin, category.Id);

        var again = await PostAsync(admin, new { nameAr = category.NameAr, nameEn = category.NameEn });

        Assert.Equal(HttpStatusCode.Created, again.StatusCode);
    }

    private static async Task AssertInUseAsync(TestBrowser admin, CategoryDto category, int expectedCount)
    {
        var response = await DeleteAsync(admin, category.Id);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await ProblemAsync(response);
        Assert.Equal(ErrorCodes.CategoryInUse, problem.GetProperty("code").GetString());
        Assert.Equal(expectedCount, problem.GetProperty("count").GetInt32());
        Assert.Contains(await ListAsync(admin), c => c.Id == category.Id);
    }

    private static Task<long> CountAsync(AuthHost host) =>
        Db.ScalarAsync<long>(host.ConnectionString, "SELECT count(*) FROM categories");
}
