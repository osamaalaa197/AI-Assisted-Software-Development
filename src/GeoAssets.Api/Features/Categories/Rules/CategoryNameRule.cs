using GeoAssets.Api.Shared;

namespace GeoAssets.Api.Features.Categories.Rules;

/// <summary>
/// Category names (FR-17; api-contract §Input validation: nameAr / nameEn 1–100 chars each). As accepted for T-06
/// (Q4): trimmed first; blank → <c>REQUIRED</c>; length counted after the trim in UTF-16 characters, &gt; 100 →
/// <c>MAX_LENGTH</c>. Nothing else is changed in the text.
/// </summary>
public static class CategoryNameRule
{
    public const int MaxLength = 100;
    public const string ArabicField = "nameAr";
    public const string EnglishField = "nameEn";

    public sealed record Names(string Ar, string En);

    /// <summary>The trimmed names, or the field errors in field order (nameAr first).</summary>
    public static (Names? Names, Dictionary<string, string[]> Errors) Check(string? nameAr, string? nameEn)
    {
        var errors = new Dictionary<string, string[]>();
        var ar = Clean(nameAr, ArabicField, errors);
        var en = Clean(nameEn, EnglishField, errors);
        return errors.Count == 0 ? (new Names(ar, en), errors) : (null, errors);
    }

    private static string Clean(string? value, string field, Dictionary<string, string[]> errors)
    {
        var trimmed = value?.Trim() ?? "";
        if (trimmed.Length == 0) errors[field] = [ErrorCodes.Required];
        else if (trimmed.Length > MaxLength) errors[field] = [ErrorCodes.MaxLength];
        return trimmed;
    }
}
