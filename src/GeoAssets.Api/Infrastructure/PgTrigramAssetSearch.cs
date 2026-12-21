using GeoAssets.Api.Data;
using GeoAssets.Api.Shared;
using Microsoft.EntityFrameworkCore;

namespace GeoAssets.Api.Infrastructure;

/// <summary>
/// PostgreSQL trigram search behind <see cref="IAssetSearch"/> (ADR-003, ADR-009 v1.1; task-specs T-12):
/// <c>search_text ILIKE '%' || normalised(q) || '%' ESCAPE '\'</c> on the stored normalised name and asset number,
/// filters AND-combined (the shared <see cref="AssetFilter"/> of T-12/T-13), active assets only, Riyadh calendar
/// days with an inclusive <c>to</c>, ordered by <c>registered_at DESC, id DESC</c> and 20 per page.
/// </summary>
public sealed class PgTrigramAssetSearch(AppDbContext db) : IAssetSearch
{
    public async Task<AssetSearchResult> SearchAsync(AssetSearchRequest request, CancellationToken cancel)
    {
        var query = db.Assets.AsNoTracking()
            .Matching(request.Query, request.CategoryIds, request.Statuses, request.From, request.To);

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
