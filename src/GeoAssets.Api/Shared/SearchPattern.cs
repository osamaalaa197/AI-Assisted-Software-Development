using System.Text;

namespace GeoAssets.Api.Shared;

/// <summary>
/// Text-search rules of ADR-009 v1.1 / api-contract v1.4 (task-specs T-12, AI Lead answer 2026-12-20): the query is
/// trimmed, a blank query means no text filter, otherwise it is normalised with <see cref="ArabicText.Normalise"/>.
/// The ILIKE pattern matches the query literally: backslash, % and _ are escaped with a backslash.
/// </summary>
public static class SearchPattern
{
    public const int QueryMaxLength = 100;
    public const int CategoryIdsMax = 50;
    public const int StatusesMax = 50;
    public const int PageMax = 10_000;

    /// <summary>Trims and normalises the query; null when absent or blank (no text filter).</summary>
    public static string? NormaliseQuery(string? query) =>
        string.IsNullOrWhiteSpace(query) ? null : ArabicText.Normalise(query.Trim());

    /// <summary>Wraps a normalised query in %...% with \, % and _ escaped for <c>ILIKE ... ESCAPE '\'</c>.</summary>
    public static string Contains(string normalisedQuery)
    {
        var pattern = new StringBuilder(normalisedQuery.Length + 2);
        pattern.Append('%');
        foreach (var c in normalisedQuery)
        {
            if (c is '\\' or '%' or '_') pattern.Append('\\');
            pattern.Append(c);
        }
        pattern.Append('%');
        return pattern.ToString();
    }
}
