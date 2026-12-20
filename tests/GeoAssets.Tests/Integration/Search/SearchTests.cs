using System.Net;
using GeoAssets.Api.Shared;
using GeoAssets.Api.Shared.Domain;
using GeoAssets.Tests.Integration.Auth;
using GeoAssets.Tests.Integration.Categories;
using static GeoAssets.Tests.Integration.Assets.AssetHost;

namespace GeoAssets.Tests.Integration.Search;

/// <summary>
/// T-12 part 1 — Arabic-aware search, filters, Riyadh dates and paging on real PostGIS (FR-27–FR-30, FR-33;
/// ADR-009 v1.1; api-contract v1.4; task-specs T-12). Closes TC-054, TC-055, TC-056, the API part of TC-057,
/// TC-059 and the search cases of TC-077.
/// </summary>
[Collection(PostGisCollection.Name)]
public class SearchTests(PostGisFixture db)
{
    [Fact]
    public async Task TC054_PartOfNameOrAssetNumber_FindsMatchingActiveAssets_AndSkipsArchived()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var category = await CreateCategoryAsync(admin);

        var north = await CreateAsync(admin, category.Id, Unique("Street light north"));
        var south = await CreateAsync(admin, category.Id, Unique("Street light south"));
        var archived = await CreateAsync(admin, category.Id, Unique("Street light archived"));
        await SearchHost.ArchiveAsync(host, archived.Id);

        var byName = await SearchHost.SearchOkAsync(admin, ("q", "street light"));
        Assert.Contains(byName.Items, i => i.Id == north.Id);
        Assert.Contains(byName.Items, i => i.Id == south.Id);
        Assert.DoesNotContain(byName.Items, i => i.Id == archived.Id);

        var item = Assert.Single(byName.Items, i => i.Id == north.Id);
        Assert.Equal(north.AssetNumber, item.AssetNumber);
        Assert.Equal(north.Name, item.Name);
        Assert.Equal(north.Category.Id, item.CategoryId);
        Assert.Equal(north.Status, item.Status);
        Assert.Equal(north.RegisteredAt, item.RegisteredAt);
        Assert.False(item.HasPhoto);

        // Part of the asset number: the six digits without the AST- prefix are unique to this row.
        var byNumber = await SearchHost.SearchOkAsync(admin, ("q", north.AssetNumber[4..]));
        Assert.Contains(byNumber.Items, i => i.Id == north.Id);
        Assert.DoesNotContain(byNumber.Items, i => i.Id == archived.Id);
    }

    [Fact]
    public async Task TC055_ArabicVariants_DiacriticsTatweelAndLetterVariants_MatchStoredAssets()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var category = await CreateCategoryAsync(admin);

        var ishaara = await CreateAsync(admin, category.Id, "إشارة مرور");
        var school = await CreateAsync(admin, category.Id, "مدرسة الأمل");
        var schoolDiacritics = await CreateAsync(admin, category.Id, "مَدْرَسَةٌ النور");
        var schoolTatweel = await CreateAsync(admin, category.Id, "مــدرسة الشرق");
        var hospital = await CreateAsync(admin, category.Id, "مستشفى الملك");
        var official = await CreateAsync(admin, category.Id, "مسؤول الموقع");
        var head = await CreateAsync(admin, category.Id, "رئيس القسم");

        var categoryFilter = ("categoryIds", category.Id.ToString());

        var byIshaara = await SearchHost.SearchOkAsync(admin, ("q", "اشارة"), categoryFilter);
        Assert.Equal(new[] { ishaara.Id }, byIshaara.Items.Select(i => i.Id).ToArray());

        var bySchool = await SearchHost.SearchOkAsync(admin, ("q", "مدرسه"), categoryFilter);
        Assert.Equal(
            new[] { school.Id, schoolDiacritics.Id, schoolTatweel.Id }.Order(),
            bySchool.Items.Select(i => i.Id).Order().ToArray());

        Assert.Equal(new[] { hospital.Id },
            (await SearchHost.SearchOkAsync(admin, ("q", "مستشفي"), categoryFilter)).Items.Select(i => i.Id).ToArray());
        Assert.Equal(new[] { official.Id },
            (await SearchHost.SearchOkAsync(admin, ("q", "مسوول"), categoryFilter)).Items.Select(i => i.Id).ToArray());
        Assert.Equal(new[] { head.Id },
            (await SearchHost.SearchOkAsync(admin, ("q", "رييس"), categoryFilter)).Items.Select(i => i.Id).ToArray());

        // Searching never changes the stored text (FR-28).
        Assert.Equal("إشارة مرور", (await GetAsync(admin, ishaara.Id)).Name);
    }

    [Fact]
    public async Task TC055_DigitsInEveryForm_FindTheSameAssets()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var category = await CreateCategoryAsync(admin);

        var numbered = await CreateAsync(admin, category.Id, "لوحة رقم 12");
        var categoryFilter = ("categoryIds", category.Id.ToString());

        var latin = await SearchHost.SearchOkAsync(admin, ("q", "12"), categoryFilter);
        var arabicIndic = await SearchHost.SearchOkAsync(admin, ("q", "١٢"), categoryFilter);
        var easternIndic = await SearchHost.SearchOkAsync(admin, ("q", "۱۲"), categoryFilter);

        Assert.Contains(latin.Items, i => i.Id == numbered.Id);
        Assert.Equal(latin.Items.Select(i => i.Id).Order().ToArray(), arabicIndic.Items.Select(i => i.Id).Order().ToArray());
        Assert.Equal(latin.Items.Select(i => i.Id).Order().ToArray(), easternIndic.Items.Select(i => i.Id).Order().ToArray());
    }

    [Fact]
    public async Task TC055_ArabicDigitsInAnAssetNumber_FindTheLatinAssetNumber()
    {
        using var host = await AuthHost.StartFreshAsync(db);
        using var admin = await SignedInAsync(host);
        var category = await CreateCategoryAsync(admin);

        AssetDto? twelfth = null;
        for (var i = 1; i <= 12; i++)
            twelfth = await CreateAsync(admin, category.Id, i == 12 ? "لوحة اثنا عشر" : $"أصل {i}");
        Assert.Equal("AST-000012", twelfth!.AssetNumber);

        var found = await SearchHost.SearchOkAsync(admin, ("q", "AST-٠٠٠٠١٢"));
        var item = Assert.Single(found.Items);
        Assert.Equal(twelfth.Id, item.Id);
        Assert.Equal("AST-000012", item.AssetNumber);
        Assert.Equal(1, found.Total);
    }

    [Fact]
    public async Task TC056_LatinSearch_IsCaseInsensitive_AndStoredNameIsUnchanged()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var category = await CreateCategoryAsync(admin);

        var name = Unique("Street Light Alpha");
        var asset = await CreateAsync(admin, category.Id, name);
        var categoryFilter = ("categoryIds", category.Id.ToString());

        var lower = await SearchHost.SearchOkAsync(admin, ("q", name.ToLowerInvariant()), categoryFilter);
        var upper = await SearchHost.SearchOkAsync(admin, ("q", name.ToUpperInvariant()), categoryFilter);
        var mixed = await SearchHost.SearchOkAsync(admin, ("q", "sTrEeT lIgHt"), categoryFilter);

        Assert.Equal(new[] { asset.Id }, lower.Items.Select(i => i.Id).ToArray());
        Assert.Equal(new[] { asset.Id }, upper.Items.Select(i => i.Id).ToArray());
        Assert.Equal(new[] { asset.Id }, mixed.Items.Select(i => i.Id).ToArray());
        Assert.Equal(name, (await GetAsync(admin, asset.Id)).Name);
    }

    [Fact]
    public async Task TC057_CategoryStatusDateAndText_CombineAsIntersection_WithRepeatedKeys()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var categoryA = await CreateCategoryAsync(admin);
        var categoryB = await CreateCategoryAsync(admin);
        var firstOfMarch = new DateTime(2026, 2, 28, 21, 30, 0, DateTimeKind.Utc); // 00:30 Riyadh, 1 March
        var secondOfMarch = new DateTime(2026, 3, 1, 21, 30, 0, DateTimeKind.Utc); // 00:30 Riyadh, 2 March

        var matchA = await SearchHost.InsertAssetAsync(host, categoryA.Id, "Light beacon match", AssetStatuses.Good, firstOfMarch);
        var wrongStatusA = await SearchHost.InsertAssetAsync(host, categoryA.Id, "Light beacon out", AssetStatuses.OutOfService, firstOfMarch);
        var wrongDateA = await SearchHost.InsertAssetAsync(host, categoryA.Id, "Light beacon late", AssetStatuses.Good, secondOfMarch);
        var wrongNameA = await SearchHost.InsertAssetAsync(host, categoryA.Id, "Pump station", AssetStatuses.Good, firstOfMarch);
        var matchB = await SearchHost.InsertAssetAsync(host, categoryB.Id, "Light beacon other", AssetStatuses.Good, firstOfMarch);

        var intersection = await SearchHost.SearchOkAsync(admin,
            ("q", "light"), ("categoryIds", categoryA.Id.ToString()), ("statuses", AssetStatuses.Good),
            ("from", "2026-03-01"), ("to", "2026-03-01"));
        Assert.Equal(1, intersection.Total);
        Assert.Equal(new[] { matchA.Id }, intersection.Items.Select(i => i.Id).ToArray());

        var repeated = await SearchHost.SearchOkAsync(admin,
            ("q", "light"), ("categoryIds", categoryA.Id.ToString()), ("categoryIds", categoryB.Id.ToString()),
            ("statuses", AssetStatuses.Good), ("statuses", AssetStatuses.OutOfService),
            ("from", "2026-03-01"), ("to", "2026-03-01"));
        Assert.Equal(
            new[] { matchA.Id, wrongStatusA.Id, matchB.Id }.Order(),
            repeated.Items.Select(i => i.Id).Order().ToArray());
        Assert.DoesNotContain(repeated.Items, i => i.Id == wrongDateA.Id);
        Assert.DoesNotContain(repeated.Items, i => i.Id == wrongNameA.Id);
    }

    [Fact]
    public async Task TC057_RiyadhDayBoundaries_0030RiyadhBelongsToItsOwnDayOnly()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var category = await CreateCategoryAsync(admin);
        var filter = ("categoryIds", category.Id.ToString());

        var before = await SearchHost.InsertAssetAsync(host, category.Id, "Before midnight Riyadh",
            AssetStatuses.Good, new DateTime(2026, 2, 28, 20, 59, 59, DateTimeKind.Utc)); // 28/02 23:59:59 Riyadh
        var midnight = await SearchHost.InsertAssetAsync(host, category.Id, "Midnight Riyadh",
            AssetStatuses.Good, new DateTime(2026, 2, 28, 21, 0, 0, DateTimeKind.Utc)); // 01/03 00:00 Riyadh
        var at0030 = await SearchHost.InsertAssetAsync(host, category.Id, "Half past midnight Riyadh",
            AssetStatuses.Good, new DateTime(2026, 2, 28, 21, 30, 0, DateTimeKind.Utc)); // 01/03 00:30 Riyadh
        var late = await SearchHost.InsertAssetAsync(host, category.Id, "Late Riyadh",
            AssetStatuses.Good, new DateTime(2026, 3, 1, 20, 59, 59, DateTimeKind.Utc)); // 01/03 23:59:59 Riyadh
        var nextDay = await SearchHost.InsertAssetAsync(host, category.Id, "Next day Riyadh",
            AssetStatuses.Good, new DateTime(2026, 3, 1, 21, 0, 0, DateTimeKind.Utc)); // 02/03 00:00 Riyadh

        var marchFirst = await SearchHost.SearchOkAsync(admin, filter, ("from", "2026-03-01"), ("to", "2026-03-01"));
        Assert.Equal(
            new[] { midnight.Id, at0030.Id, late.Id }.Order(),
            marchFirst.Items.Select(i => i.Id).Order().ToArray());

        var february28 = await SearchHost.SearchOkAsync(admin, filter, ("from", "2026-02-28"), ("to", "2026-02-28"));
        Assert.Equal(new[] { before.Id }, february28.Items.Select(i => i.Id).ToArray());

        var fromFirst = await SearchHost.SearchOkAsync(admin, filter, ("from", "2026-03-01"));
        Assert.Equal(
            new[] { midnight.Id, at0030.Id, late.Id, nextDay.Id }.Order(),
            fromFirst.Items.Select(i => i.Id).Order().ToArray());

        var toFirst = await SearchHost.SearchOkAsync(admin, filter, ("to", "2026-03-01"));
        Assert.Equal(
            new[] { before.Id, midnight.Id, at0030.Id, late.Id }.Order(),
            toFirst.Items.Select(i => i.Id).Order().ToArray());

        var bothDays = await SearchHost.SearchOkAsync(admin, filter, ("from", "2026-02-28"), ("to", "2026-03-01"));
        Assert.Equal(
            new[] { before.Id, midnight.Id, at0030.Id, late.Id }.Order(),
            bothDays.Items.Select(i => i.Id).Order().ToArray());
    }

    [Fact]
    public async Task TC059_TwentyPerPage_NewestFirstWithIdTieBreak_StableAcrossPages()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var category = await CreateCategoryAsync(admin);
        var baseTime = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        var created = new List<(long Id, string AssetNumber)>();
        for (var i = 0; i < 25; i++)
        {
            // Rows 23 and 24 share a registration time so the id DESC tie-break decides their order.
            var at = baseTime.AddMinutes(Math.Min(i, 23));
            created.Add(await SearchHost.InsertAssetAsync(host, category.Id, $"Paged asset {i:D2}", AssetStatuses.Good, at));
        }

        var filter = ("categoryIds", category.Id.ToString());
        var page1 = await SearchHost.SearchOkAsync(admin, filter, ("page", "1"));
        Assert.Equal(25, page1.Total);
        Assert.Equal(1, page1.Page);
        Assert.Equal(20, page1.Items.Count);
        Assert.Equal(created[24].Id, page1.Items[0].Id); // higher id wins the tie at the same time
        Assert.Equal(created[23].Id, page1.Items[1].Id);
        Assert.Equal(created[5].Id, page1.Items[19].Id);

        var page2 = await SearchHost.SearchOkAsync(admin, filter, ("page", "2"));
        Assert.Equal(25, page2.Total);
        Assert.Equal(2, page2.Page);
        Assert.Equal(5, page2.Items.Count);
        Assert.Equal(created[4].Id, page2.Items[0].Id);
        Assert.Equal(created[0].Id, page2.Items[4].Id);

        var allIds = page1.Items.Concat(page2.Items).Select(i => i.Id).ToList();
        Assert.Equal(25, allIds.Distinct().Count());
        Assert.Equal(created.Select(c => c.Id).Order().ToArray(), allIds.Order().ToArray());

        // A valid page beyond the last one is an empty page with the true total (AI Lead answer 2026-12-20).
        var page3 = await SearchHost.SearchOkAsync(admin, filter, ("page", "3"));
        Assert.Empty(page3.Items);
        Assert.Equal(25, page3.Total);
        Assert.Equal(3, page3.Page);
    }

    [Fact]
    public async Task TC077_SearchParametersOutsideTheValidationTable_ReturnInvalidValue()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var category = await CreateCategoryAsync(admin);

        var longQ = await SearchHost.GetAsync(admin, SearchHost.Query(("q", new string('a', 101))));
        Assert.Equal(HttpStatusCode.BadRequest, longQ.StatusCode);
        Assert.Equal(new[] { ErrorCodes.InvalidValue }, FieldCodes(await ProblemAsync(longQ), "q"));

        foreach (var page in new[] { "0", "10001" })
        {
            var badPage = await SearchHost.GetAsync(admin, SearchHost.Query(("page", page)));
            Assert.Equal(HttpStatusCode.BadRequest, badPage.StatusCode);
            Assert.Equal(new[] { ErrorCodes.InvalidValue }, FieldCodes(await ProblemAsync(badPage), "page"));
        }

        var reversedDates = await SearchHost.GetAsync(admin,
            SearchHost.Query(("from", "2026-03-02"), ("to", "2026-03-01")));
        Assert.Equal(HttpStatusCode.BadRequest, reversedDates.StatusCode);
        var reversedProblem = await ProblemAsync(reversedDates);
        Assert.Equal(new[] { ErrorCodes.InvalidValue }, FieldCodes(reversedProblem, "from"));
        Assert.Equal(new[] { ErrorCodes.InvalidValue }, FieldCodes(reversedProblem, "to"));

        var badDate = await SearchHost.GetAsync(admin, SearchHost.Query(("from", "2026-02-30")));
        Assert.Equal(HttpStatusCode.BadRequest, badDate.StatusCode);
        Assert.Equal(new[] { ErrorCodes.InvalidValue }, FieldCodes(await ProblemAsync(badDate), "from"));

        var fiftyOneIds = string.Join("&", Enumerable.Range(1, 51).Select(i => $"categoryIds={i}"));
        var tooManyCategories = await SearchHost.GetAsync(admin, fiftyOneIds);
        Assert.Equal(HttpStatusCode.BadRequest, tooManyCategories.StatusCode);
        Assert.Equal(new[] { ErrorCodes.InvalidValue }, FieldCodes(await ProblemAsync(tooManyCategories), "categoryIds"));

        var unknownCategory = await SearchHost.GetAsync(admin,
            SearchHost.Query(("categoryIds", "999999999")));
        Assert.Equal(HttpStatusCode.BadRequest, unknownCategory.StatusCode);
        Assert.Equal(new[] { ErrorCodes.InvalidValue }, FieldCodes(await ProblemAsync(unknownCategory), "categoryIds"));

        var badStatus = await SearchHost.GetAsync(admin, SearchHost.Query(("statuses", "BROKEN")));
        Assert.Equal(HttpStatusCode.BadRequest, badStatus.StatusCode);
        Assert.Equal(new[] { ErrorCodes.InvalidValue }, FieldCodes(await ProblemAsync(badStatus), "statuses"));

        var fiftyOneStatuses = string.Join("&",
            Enumerable.Repeat($"statuses={AssetStatuses.Good}", 51));
        var tooManyStatuses = await SearchHost.GetAsync(admin, fiftyOneStatuses);
        Assert.Equal(HttpStatusCode.BadRequest, tooManyStatuses.StatusCode);
        Assert.Equal(new[] { ErrorCodes.InvalidValue }, FieldCodes(await ProblemAsync(tooManyStatuses), "statuses"));

        // Non-numeric values fail binding and still answer the contract's 400 INVALID_VALUE problem.
        var nonIntegerPage = await SearchHost.GetAsync(admin, "page=abc");
        Assert.Equal(HttpStatusCode.BadRequest, nonIntegerPage.StatusCode);
        Assert.Equal(ErrorCodes.InvalidValue,
            (await ProblemAsync(nonIntegerPage)).GetProperty("code").GetString());
        Assert.Equal(0, (await SearchHost.SearchOkAsync(admin, ("categoryIds", category.Id.ToString()))).Total);
    }

    [Fact]
    public async Task TC077_WildcardsBackslashAndQuotes_AreMatchedLiterally()
    {
        using var host = await AuthHost.StartAsync(db);
        using var admin = await SignedInAsync(host);
        var category = await CreateCategoryAsync(admin);

        var percent = await CreateAsync(admin, category.Id, "Valve 100% open");
        await CreateAsync(admin, category.Id, "Valve 100X open");
        var underscore = await CreateAsync(admin, category.Id, "Pump_A north");
        await CreateAsync(admin, category.Id, "PumpXA north");
        var backslash = await CreateAsync(admin, category.Id, @"Path C:\north");
        var quoted = await CreateAsync(admin, category.Id, "Pipe ' OR 1=1 -- line");
        var filter = ("categoryIds", category.Id.ToString());

        Assert.Equal(new[] { percent.Id },
            (await SearchHost.SearchOkAsync(admin, ("q", "%"), filter)).Items.Select(i => i.Id).ToArray());
        Assert.Equal(new[] { underscore.Id },
            (await SearchHost.SearchOkAsync(admin, ("q", "_"), filter)).Items.Select(i => i.Id).ToArray());
        Assert.Equal(new[] { backslash.Id },
            (await SearchHost.SearchOkAsync(admin, ("q", "\\"), filter)).Items.Select(i => i.Id).ToArray());
        Assert.Equal(new[] { quoted.Id },
            (await SearchHost.SearchOkAsync(admin, ("q", "' OR 1=1 --"), filter)).Items.Select(i => i.Id).ToArray());
    }
}
