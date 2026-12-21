using GeoAssets.Api.Data;
using GeoAssets.Api.Shared;
using Microsoft.EntityFrameworkCore;

namespace GeoAssets.Api.Infrastructure;

/// <summary>
/// PostgreSQL points query behind <see cref="IAssetPoints"/> (task-specs T-13 part 1): the same active-asset
/// filter as search, every matching row (no paging), ordered <c>registered_at DESC, id DESC</c> like the list and
/// projected to the five map fields. Coordinates stay as stored here; the endpoint rounds them to 7 decimals.
/// </summary>
public sealed class PgAssetPoints(AppDbContext db) : IAssetPoints
{
    public async Task<IReadOnlyList<AssetPoint>> PointsAsync(AssetPointsRequest request, CancellationToken cancel)
    {
        var rows = await db.Assets.AsNoTracking()
            .Matching(request.Query, request.CategoryIds, request.Statuses, request.From, request.To)
            .OrderByDescending(a => a.RegisteredAt)
            .ThenByDescending(a => a.Id)
            .Select(a => new { a.Id, a.Location, a.Status, a.CategoryId })
            .ToListAsync(cancel);

        return rows
            .Select(r => new AssetPoint(r.Id, r.Location.Y, r.Location.X, r.Status, r.CategoryId))
            .ToList();
    }
}
