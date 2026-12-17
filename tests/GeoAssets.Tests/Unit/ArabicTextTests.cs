using GeoAssets.Api.Shared;

namespace GeoAssets.Tests.Unit;

/// <summary>
/// TC-055 (part, T-06): one unit test per FR-28 rule and per digit / case rule of ADR-009 v1.1, exactly as
/// accepted for T-06 (Q5): digits folded, lower-cased, diacritics U+064B–U+065F and U+0670 and tatweel removed,
/// letter variants folded; nothing trimmed or collapsed.
/// </summary>
public class ArabicTextTests
{
    [Theory]
    [InlineData("إشارة")]
    [InlineData("أشارة")]
    [InlineData("آشارة")]
    public void TC055_HamzaAndMaddaAlefVariants_FoldToBareAlef(string variant) =>
        Assert.Equal(ArabicText.Normalise("اشاره"), ArabicText.Normalise(variant));

    [Fact]
    public void TC055_IshaaraWithAndWithoutHamza_Match() =>
        Assert.Equal(ArabicText.Normalise("اشارة"), ArabicText.Normalise("إشارة"));

    [Fact]
    public void TC055_TaMarbuta_FoldsToHa()
    {
        Assert.Equal("مدرسه", ArabicText.Normalise("مدرسة"));
        Assert.Equal(ArabicText.Normalise("مدرسه"), ArabicText.Normalise("مدرسة"));
    }

    [Fact]
    public void TC055_AlefMaqsura_FoldsToYa() =>
        Assert.Equal("مستشفي", ArabicText.Normalise("مستشفى"));

    [Fact]
    public void TC055_WawWithHamza_FoldsToWaw() =>
        Assert.Equal("مسوول", ArabicText.Normalise("مسؤول"));

    [Fact]
    public void TC055_YaWithHamza_FoldsToYa() =>
        Assert.Equal("رييس", ArabicText.Normalise("رئيس"));

    [Fact]
    public void TC055_Diacritics_AreRemoved() =>
        Assert.Equal("مدرسه", ArabicText.Normalise("مَدْرَسَةٌ"));

    [Fact]
    public void TC055_EveryDiacriticInTheRange_IsRemoved()
    {
        for (var c = '\u064B'; c <= '\u065F'; c++)
        {
            Assert.Equal("بب", ArabicText.Normalise($"ب{c}ب"));
        }
        Assert.Equal("هذا", ArabicText.Normalise("هٰذا")); // U+0670 superscript alef
    }

    [Fact]
    public void TC055_Tatweel_IsRemoved() =>
        Assert.Equal("شارع", ArabicText.Normalise("شــارع"));

    [Fact]
    public void TC055_ArabicIndicDigits_FoldToWestern() =>
        Assert.Equal("0123456789", ArabicText.Normalise("٠١٢٣٤٥٦٧٨٩"));

    [Fact]
    public void TC055_EasternArabicIndicDigits_FoldToWestern() =>
        Assert.Equal("0123456789", ArabicText.Normalise("۰۱۲۳۴۵۶۷۸۹"));

    [Fact]
    public void TC055_TwelveInEveryDigitForm_Matches()
    {
        Assert.Equal("12", ArabicText.Normalise("١٢"));
        Assert.Equal("12", ArabicText.Normalise("۱۲"));
        Assert.Equal("12", ArabicText.Normalise("12"));
    }

    [Fact]
    public void TC055_AssetNumberWithArabicDigits_MatchesLatinNumber() =>
        Assert.Equal(ArabicText.Normalise("AST-000012"), ArabicText.Normalise("AST-٠٠٠٠١٢"));

    [Fact]
    public void TC055_LatinLetters_AreLowerCased() =>
        Assert.Equal("street lights", ArabicText.Normalise("Street LIGHTS"));

    [Fact]
    public void TC055_OtherText_IsKeptAsTyped_NoTrimOrSpaceCollapse() =>
        Assert.Equal("  ب  ب - _ . 'x' ", ArabicText.Normalise("  ب  ب - _ . 'X' "));

    [Fact]
    public void TC055_InputString_IsNotChanged()
    {
        const string typed = "إشارةٌ";
        var copy = new string(typed.AsSpan());
        _ = ArabicText.Normalise(copy);
        Assert.Equal(typed, copy);
    }

    [Fact]
    public void TC055_EmptyString_StaysEmpty() => Assert.Equal("", ArabicText.Normalise(""));
}
