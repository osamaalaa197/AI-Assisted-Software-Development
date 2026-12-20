using GeoAssets.Api.Features.Search.Rules;
using GeoAssets.Api.Shared;
using GeoAssets.Api.Shared.Domain;

namespace GeoAssets.Tests.Unit.Search;

/// <summary>
/// T-12 part 1 — query-string validation of <c>GET /api/assets</c> without a database (api-contract v1.4
/// §Input validation; task-specs T-12, AI Lead answers 2026-12-20): q ≤ 100 chars (raw) and trimmed/normalised,
/// page 1–10,000, ISO calendar dates with from ≤ to (error on both when from > to), ≤ 50 category ids and statuses.
/// </summary>
public class SearchInputTests
{
    private static (SearchInput.Values? Values, Dictionary<string, string[]> Errors) Check(
        string? q = null, int[]? categoryIds = null, string[]? statuses = null,
        string? from = null, string? to = null, int? page = null) =>
        SearchInput.Check(q, categoryIds, statuses, from, to, page);

    [Fact]
    public void TC055_Query_IsTrimmedAndNormalised_BlankBecomesNoFilter()
    {
        var trimmed = Check(q: "  إشارة  ");
        Assert.Empty(trimmed.Errors);
        Assert.Equal("اشاره", trimmed.Values!.Query);

        var blank = Check(q: "   ");
        Assert.Empty(blank.Errors);
        Assert.Null(blank.Values!.Query);
    }

    [Fact]
    public void TC077_QueryOf100CharsIsValid_101IsInvalid()
    {
        Assert.Empty(Check(q: new string('a', 100)).Errors);
        Assert.Equal([ErrorCodes.InvalidValue], Check(q: new string('a', 101)).Errors["q"]);
        // The length rule applies to the raw parameter, before trimming (AI Lead answer 2026-12-20).
        Assert.Equal([ErrorCodes.InvalidValue], Check(q: " " + new string('a', 100)).Errors["q"]);
    }

    [Fact]
    public void TC077_Page_MustBeAnIntegerFrom1To10000_AndDefaultsTo1()
    {
        Assert.Equal(1, Check().Values!.Page);
        Assert.Equal(1, Check(page: 1).Values!.Page);
        Assert.Equal(10_000, Check(page: 10_000).Values!.Page);
        Assert.Equal([ErrorCodes.InvalidValue], Check(page: 0).Errors["page"]);
        Assert.Equal([ErrorCodes.InvalidValue], Check(page: -1).Errors["page"]);
        Assert.Equal([ErrorCodes.InvalidValue], Check(page: 10_001).Errors["page"]);
    }

    [Fact]
    public void TC057_FromAndTo_AreIsoCalendarDates()
    {
        var result = Check(from: "2026-03-01", to: "2026-03-31");
        Assert.Empty(result.Errors);
        Assert.Equal(new DateOnly(2026, 3, 1), result.Values!.From);
        Assert.Equal(new DateOnly(2026, 3, 31), result.Values.To);
        Assert.Null(Check().Values!.From);
        Assert.Null(Check().Values!.To);
    }

    [Theory]
    [InlineData("2026-02-30")]
    [InlineData("2026-3-1")]
    [InlineData("01/03/2026")]
    [InlineData("2026-03-01T00:00:00Z")]
    [InlineData("")]
    public void TC077_FromOrToNotAnIsoCalendarDate_IsInvalidValueOnThatField(string value)
    {
        Assert.Equal([ErrorCodes.InvalidValue], Check(from: value).Errors["from"]);
        Assert.Equal([ErrorCodes.InvalidValue], Check(to: value).Errors["to"]);
    }

    [Fact]
    public void TC077_FromAfterTo_IsInvalidValueOnBothFields()
    {
        var result = Check(from: "2026-03-02", to: "2026-03-01");
        Assert.Null(result.Values);
        Assert.Equal([ErrorCodes.InvalidValue], result.Errors["from"]);
        Assert.Equal([ErrorCodes.InvalidValue], result.Errors["to"]);

        Assert.Empty(Check(from: "2026-03-01", to: "2026-03-01").Errors); // same day is a valid one-day range
    }

    [Fact]
    public void TC077_CategoryIds_AtMost50AndPositive()
    {
        var fifty = Enumerable.Range(1, 50).ToArray();
        Assert.Equal(fifty, Check(categoryIds: fifty).Values!.CategoryIds);
        Assert.Equal([ErrorCodes.InvalidValue], Check(categoryIds: Enumerable.Range(1, 51).ToArray()).Errors["categoryIds"]);
        Assert.Equal([ErrorCodes.InvalidValue], Check(categoryIds: [0]).Errors["categoryIds"]);
        Assert.Equal([ErrorCodes.InvalidValue], Check(categoryIds: [-5]).Errors["categoryIds"]);
    }

    [Fact]
    public void TC077_Statuses_MustBeKnownEnumValues_AtMost50()
    {
        Assert.Equal([AssetStatuses.Good, AssetStatuses.OutOfService],
            Check(statuses: [AssetStatuses.Good, AssetStatuses.OutOfService]).Values!.Statuses);
        Assert.Equal([ErrorCodes.InvalidValue], Check(statuses: ["BROKEN"]).Errors["statuses"]);
        Assert.Equal([ErrorCodes.InvalidValue],
            Check(statuses: Enumerable.Repeat(AssetStatuses.Good, 51).ToArray()).Errors["statuses"]);
    }

    [Fact]
    public void TC077_AllInvalidFields_AreReportedTogether()
    {
        var result = Check(q: new string('a', 101), page: 0, from: "bad", to: "2026-03-01",
            categoryIds: [0], statuses: ["BROKEN"]);

        Assert.Null(result.Values);
        Assert.Equal([ErrorCodes.InvalidValue], result.Errors["q"]);
        Assert.Equal([ErrorCodes.InvalidValue], result.Errors["page"]);
        Assert.Equal([ErrorCodes.InvalidValue], result.Errors["from"]);
        Assert.Equal([ErrorCodes.InvalidValue], result.Errors["categoryIds"]);
        Assert.Equal([ErrorCodes.InvalidValue], result.Errors["statuses"]);
        Assert.False(result.Errors.ContainsKey("to"));
    }
}
