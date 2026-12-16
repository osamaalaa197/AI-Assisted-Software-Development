using NetTopologySuite.Geometries;

namespace GeoAssets.Api.Shared.Domain;

/// <summary>A location in WGS84 with named coordinates, never rounded (data-model §Coordinate rules, RV-GIS-02/06).</summary>
public readonly record struct GeoPoint(double Latitude, double Longitude);

/// <summary>
/// The one mapper between <see cref="GeoPoint"/> and a NetTopologySuite point (x = longitude, y = latitude, SRID 4326).
/// No other code builds points (RV-GIS-06, task-specs T-02 Q4).
/// </summary>
public static class GeoPointMapper
{
    public const int Wgs84 = 4326;

    public static Point ToPoint(GeoPoint point) => new(point.Longitude, point.Latitude) { SRID = Wgs84 };

    public static GeoPoint ToGeoPoint(Point point) => new(point.Y, point.X);
}
