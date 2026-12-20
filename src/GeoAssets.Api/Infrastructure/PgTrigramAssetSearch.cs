using GeoAssets.Api.Data;
using GeoAssets.Api.Shared;
using Microsoft.EntityFrameworkCore;

namespace GeoAssets.Api.Infrastructure;

/// <summary>
/// PostgreSQL trigram search behind <see cref="IAssetSearch"/> (ADR-003, ADR-009 v1.1; task-specs T-12):
/// <c>search_text ILIKE '%' || normalised(q) || '%' ESCAPE '\'</c> on the stored normalised name and asset number,
/// filters AND-combined, active assets only, Riyadh calendar days with an inclusive <c>to</c>, ordered by
/// <c>registered_at DESC, id DESC</c> and 20 per page.
/// </summary>
public sealed class PgTrigramAssetSearch(AppDbContext db) : IAssetSearch
{
    private const string Escape = "\\";

    public async Task<AssetSearchResult> SearchAsync(AssetSearchRequest request, CancellationToken cancel)
    {
        var query = db.Assets.AsNoTracking().Where(a => !a.IsArchived);

        if (request.Query is not null)
        {
            var pattern = SearchPattern.Contains(request.Query);
            query = query.Where(a => EF.Functions.ILike(a.SearchText, pattern, Escape));
        }

        if (request.CategoryIds.Length > 0)
        {
            var categoryIds = request.CategoryIds;
            query = query.Where(a => categoryIds.Contains(a.CategoryId));
        }

        if (request.Statuses.Length > 0)
        {
            var statuses = request.Statuses;
            query = query.Where(a => statuses.Contains(a.Status));
        }

        if (request.From is { } from)
        {
            var start = RiyadhCalendar.DayStartUtc(from);
            query = query.Where(a => a.RegisteredAt >= start);
        }

        if (request.To is { } to && RiyadhCalendar.NextDayStartUtc(to) is { } end)
            query = query.Where(a => a.RegisteredAt < end);

        var total = await query.CountAsync(cancel);
        var items = await query
            .OrderByDescending(a => a.RegisteredAt)
            .ThenByDescending(a => a.Id)
            .Skip((request.Page - 1) * AssetSearchRequest.PageSize)
            .Take(AssetSearchRequest.PageSize)
            .Select(a => new AssetListItem(
                a.Id, a.AssetNumber, a.Name, a.CategoryId, a.Status, a.RegisteredAt, a.PhotoPath != null))
            .ToListAsync(cancel);

        return new AssetSearchResult(items, total, request.Page);
    }
}
