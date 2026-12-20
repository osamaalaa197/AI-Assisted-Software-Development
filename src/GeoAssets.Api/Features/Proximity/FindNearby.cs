using GeoAssets.Api.Data;
using GeoAssets.Api.Shared.Domain;
using Microsoft.EntityFrameworkCore;

namespace GeoAssets.Api.Features.Proximity;

/// <summary>
/// FR-26 / R-03 / ADR-008: active assets of the same category within 10 m of a point, nearest first (ties by id),
/// at most 20 (task-specs T-10, Q8). <c>ST_DWithin</c> and <c>ST_Distance</c> on the geography, so both use the same
/// metric; <c>NOT is_archived</c> is written literally so the partial GiST index is used (RV-GIS-09).
/// </summary>
public static class FindNearby
{
    public const double RadiusMeters = 10;
    public const int MaxItems = 20;

    public sealed record Row(long Id, string AssetNumber, string Name, double Lat, double Lng, double DistanceM);

    public static Task<List<Row>> RunAsync(
        AppDbContext db, GeoPoint point, int categoryId, long? excludeId, CancellationToken cancel) =>
        db.Database.SqlQuery<Row>($"""
            SELECT a.id, a.asset_number, a.name,
                   ST_Y(a.location::geometry) AS lat, ST_X(a.location::geometry) AS lng,
                   ST_Distance(a.location, q.p) AS distance_m
            FROM assets AS a
            CROSS JOIN (SELECT ST_SetSRID(ST_MakePoint({point.Longitude}, {point.Latitude}), 4326)::geography AS p) AS q
            WHERE NOT a.is_archived
              AND a.category_id = {categoryId}
              AND ST_DWithin(a.location, q.p, {RadiusMeters})
              AND ({excludeId}::bigint IS NULL OR a.id <> {excludeId}::bigint)
            ORDER BY distance_m, a.id
            LIMIT {MaxItems}
            """).ToListAsync(cancel);
}
