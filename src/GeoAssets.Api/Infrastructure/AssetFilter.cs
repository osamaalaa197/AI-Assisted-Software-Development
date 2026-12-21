using GeoAssets.Api.Data;
using GeoAssets.Api.Shared;
using GeoAssets.Api.Shared.Domain;
using Microsoft.EntityFrameworkCore;

namespace GeoAssets.Api.Infrastructure;

/// <summary>
/// The active-asset filter shared by search (T-12) and map points (T-13, TC-058): active rows only and the query,
/// category, status and Riyadh calendar day filters combined with AND. One predicate for both endpoints so the list
/// and the map always select the same assets for the same filters. <c>NOT is_archived</c> is written literally so
/// the partial indexes are used (RV-GIS-09).
/// </summary>
internal static class AssetFilter
{
    private const string Escape = "\\";

    public static IQueryable<Asset> Matching(
        this IQueryable<Asset> assets, string? query, int[] categoryIds, string[] statuses, DateOnly? from, DateOnly? to)
    {
        var filtered = assets.Where(a => !a.IsArchived);

        if (query is not null)
        {
            var pattern = SearchPattern.Contains(query);
            filtered = filtered.Where(a => EF.Functions.ILike(a.SearchText, pattern, Escape));
        }

        if (categoryIds.Length > 0)
        {
            var ids = categoryIds;
            filtered = filtered.Where(a => ids.Contains(a.CategoryId));
        }

        if (statuses.Length > 0)
        {
            var values = statuses;
            filtered = filtered.Where(a => values.Contains(a.Status));
        }

        if (from is { } fromDay)
        {
            var start = RiyadhCalendar.DayStartUtc(fromDay);
            filtered = filtered.Where(a => a.RegisteredAt >= start);
        }

        if (to is { } toDay && RiyadhCalendar.NextDayStartUtc(toDay) is { } end)
            filtered = filtered.Where(a => a.RegisteredAt < end);

        return filtered;
    }
}
