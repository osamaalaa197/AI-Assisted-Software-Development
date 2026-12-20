using System.Globalization;
using GeoAssets.Api.Shared;
using GeoAssets.Api.Shared.Domain;

namespace GeoAssets.Api.Features.Search.Rules;

/// <summary>
/// Query-string validation of <c>GET /api/assets</c> (api-contract v1.4 §Input validation; task-specs T-12):
/// <c>q</c> ≤ 100 chars on the raw parameter and trimmed/normalised; <c>page</c> 1–10,000 (default 1); <c>from</c> and
/// <c>to</c> ISO calendar dates <c>YYYY-MM-DD</c> with <c>from ≤ to</c> — when <c>from &gt; to</c> both fields carry
/// <c>INVALID_VALUE</c> (AI Lead answer 2026-12-20); at most 50 category ids and 50 statuses, statuses are the three
/// enum values. Category existence is checked by the endpoint against the database.
/// </summary>
public static class SearchInput
{
    public sealed record Values(
        string? Query, int[] CategoryIds, string[] Statuses, DateOnly? From, DateOnly? To, int Page);

    public static (Values? Values, Dictionary<string, string[]> Errors) Check(
        string? q, int[]? categoryIds, string[]? statuses, string? from, string? to, int? page)
    {
        var errors = new Dictionary<string, string[]>();

        if (q is { Length: > SearchPattern.QueryMaxLength }) errors["q"] = [ErrorCodes.InvalidValue];

        var cleanPage = page ?? 1;
        if (cleanPage < 1 || cleanPage > SearchPattern.PageMax) errors["page"] = [ErrorCodes.InvalidValue];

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
            ? (new Values(SearchPattern.NormaliseQuery(q), cleanCategoryIds, cleanStatuses, fromDay, toDay, cleanPage), errors)
            : (null, errors);
    }

    private static bool TryParseIsoDate(string text, out DateOnly day) =>
        DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out day);
}
