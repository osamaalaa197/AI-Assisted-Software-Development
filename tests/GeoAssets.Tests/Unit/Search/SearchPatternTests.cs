using GeoAssets.Api.Shared;

namespace GeoAssets.Tests.Unit.Search;

/// <summary>
/// T-12 part 1 — text-search rules without a database (ADR-009 v1.1, FR-27/FR-28, task-specs T-12): the query is
/// trimmed and normalised, blank means no text filter (AI Lead answer 2026-12-20), and the ILIKE pattern matches the
/// query literally — \, % and _ are escaped (TC-055, TC-056, TC-077).
/// </summary>
public class SearchPatternTests
{
    [Fact]
    public void TC055_NormaliseQuery_TrimsAndNormalisesArabicVariants()
    {
        Assert.Equal("اشاره", SearchPattern.NormaliseQuery("  إشارة  "));
        Assert.Equal("مدرسه", SearchPattern.NormaliseQuery("مَدْرَسَةٌ"));
        Assert.Equal("مدرسه", SearchPattern.NormaliseQuery("مــدرسة"));
        Assert.Equal("مستشفي", SearchPattern.NormaliseQuery("مستشفى"));
    }

    [Fact]
    public void TC055_NormaliseQuery_FoldsDigitsAndLowerCaseLatin()
    {
        Assert.Equal("12", SearchPattern.NormaliseQuery("١٢"));
        Assert.Equal("12", SearchPattern.NormaliseQuery("۱۲"));
        Assert.Equal("ast-000012", SearchPattern.NormaliseQuery("AST-٠٠٠٠١٢"));
        Assert.Equal("street lights", SearchPattern.NormaliseQuery("  Street LIGHTS "));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void TC055_NormaliseQuery_BlankIsNoTextFilter(string? query) =>
        Assert.Null(SearchPattern.NormaliseQuery(query));

    [Fact]
    public void TC077_Contains_EscapesBackslashPercentAndUnderscore()
    {
        Assert.Equal(@"%100\%\_\\%", SearchPattern.Contains(@"100%_\"));
        Assert.Equal("%اشاره%", SearchPattern.Contains("اشاره"));
    }

    [Fact]
    public void TC077_Contains_LeavesQuotesAndSqlTextLiteral()
    {
        Assert.Equal("%' or 1=1 --%", SearchPattern.Contains("' or 1=1 --"));
    }

    [Fact]
    public void TC057_RiyadhDayStart_IsMidnightRiyadhAsUtc()
    {
        Assert.Equal(new DateTime(2026, 2, 28, 21, 0, 0, DateTimeKind.Utc),
            RiyadhCalendar.DayStartUtc(new DateOnly(2026, 3, 1)));
        Assert.Equal(new DateTime(2026, 2, 28, 21, 0, 0, DateTimeKind.Utc),
            RiyadhCalendar.NextDayStartUtc(new DateOnly(2026, 2, 28)));
    }

    [Fact]
    public void TC057_0030RiyadhOnFirstOfMarch_BelongsToThatDayAndNotTheDayBefore()
    {
        var at0030Riyadh = new DateTime(2026, 2, 28, 21, 30, 0, DateTimeKind.Utc);
        var firstOfMarch = new DateOnly(2026, 3, 1);
        var lastOfFebruary = new DateOnly(2026, 2, 28);

        Assert.True(at0030Riyadh >= RiyadhCalendar.DayStartUtc(firstOfMarch));
        Assert.True(at0030Riyadh < RiyadhCalendar.NextDayStartUtc(firstOfMarch));
        Assert.False(at0030Riyadh >= RiyadhCalendar.DayStartUtc(lastOfFebruary) &&
                     at0030Riyadh < RiyadhCalendar.NextDayStartUtc(lastOfFebruary));
    }
}
