using System.Globalization;
using GeoAssets.Api.Data;
using GeoAssets.Api.Shared.Domain;
using Microsoft.EntityFrameworkCore;

namespace GeoAssets.Api.Shared;

/// <summary>
/// Spatial helpers used by more than one feature (Assets and Proximity): the coordinate text rule of the API
/// contract and the inside-KSA check of ADR-008. Lives in <c>Shared</c> so no feature references another (TC-074).
/// </summary>
public static class Spatial
{
    /// <summary>
    /// A coordinate of the API contract (finite and in range) from its text form, or null when invalid. Used for
    /// the asset forms and <c>GET /assets/nearby</c>, so every path reports the same <c>INVALID_COORDINATE</c>.
    /// </summary>
    public static double? Coordinate(string? text, double min, double max) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
        && double.IsFinite(value) && value >= min && value <= max
            ? value
            : null;

    /// <summary>Inside check of FR-22 / ADR-008: <c>ST_Covers</c> of a boundary piece on the point, no tolerance.</summary>
    public static Task<bool> InsideKsaAsync(AppDbContext db, GeoPoint location, CancellationToken cancel)
    {
        var point = GeoPointMapper.ToPoint(location);
        return db.KsaBoundaries.AnyAsync(b => b.Geom.Covers(point), cancel);
    }
}
