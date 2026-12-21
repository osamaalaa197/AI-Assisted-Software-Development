using System.Globalization;
using GeoAssets.Api.Shared;
using GeoAssets.Api.Shared.Domain;

namespace GeoAssets.Api.Features.Map.Rules;

/// <summary>
/// Query-string validation of <c>GET /api/assets/points</c> (api-contract v1.6 §Input validation; task-specs T-13
/// Q1): the same filter rules as the list search — <c>q</c> ≤ 100 chars on the raw parameter and trimmed/normalised,
/// <c>from</c> and <c>to</c> ISO calendar dates <c>YYYY-MM-DD</c> with <c>from ≤ to</c> (when <c>from &gt; to</c>
/// both fields carry <c>INVALID_VALUE</c>), at most 50 category ids and 50 statuses — without <c>page</c>, which the
/// map endpoint ignores (Q2). Category existence is checked by the endpoint against the database. Search keeps its
/// own copy so T-13 does not edit <c>Features/Search</c> (TC-074).
/// </summary>
public static class PointsInput
{
    public sealed record Values(
        string? Query, int[] CategoryIds, string[] Statuses, DateOnly? From, DateOnly? To);

    public static (Values? Values, Dictionary<string, string[]> Errors) Check(
        string? q, int[]? categoryIds, string[]? statuses, string? from, string? to)
    {
        var errors = new Dictionary<string, string[]>();

        if (q is { Length: > SearchPattern.QueryMaxLength }) errors["q"] = [ErrorCodes.InvalidValue];

        DateOnly? fromDay = null;
        DateOnly? toDay = null;
        if (from is not null)
        {
            if (TryParseIsoDate(from, out var parsedFrom)) fromDay = parsedFrom;
            else errors["from"] = [ErrorCodes.InvalidValue];
        }
        if (to is not null)
        {
            if (TryParseIsoDate(to, out var parsedTo)) toDay = parsedTo;
            else errors["to"] = [ErrorCodes.InvalidValue];
        }
        if (fromDay is { } f && toDay is { } t && f > t)
        {
            errors["from"] = [ErrorCodes.InvalidValue];
            errors["to"] = [ErrorCodes.InvalidValue];
        }

        var rawCategoryIds = categoryIds ?? [];
        var cleanCategoryIds = rawCategoryIds.Distinct().ToArray();
        if (rawCategoryIds.Length > SearchPattern.CategoryIdsMax || rawCategoryIds.Any(id => id <= 0))
            errors["categoryIds"] = [ErrorCodes.InvalidValue];

        var rawStatuses = statuses ?? [];
        var cleanStatuses = rawStatuses.Distinct().ToArray();
        if (rawStatuses.Length > SearchPattern.StatusesMax || rawStatuses.Any(status =>
                status is not (AssetStatuses.Good or AssetStatuses.NeedsMaintenance or AssetStatuses.OutOfService)))
            errors["statuses"] = [ErrorCodes.InvalidValue];

        return errors.Count == 0
            ? (new Values(SearchPattern.NormaliseQuery(q), cleanCategoryIds, cleanStatuses, fromDay, toDay), errors)
            : (null, errors);
    }

    private static bool TryParseIsoDate(string text, out DateOnly day) =>
        DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out day);
}
