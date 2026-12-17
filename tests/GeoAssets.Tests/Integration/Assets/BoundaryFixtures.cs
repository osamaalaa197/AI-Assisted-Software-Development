using System.Globalization;
using System.Text.Json;
using GeoAssets.Api.Data;

namespace GeoAssets.Tests.Integration.Assets;

/// <summary>
/// Fixtures of TC-038 generated from the pinned boundary (ADR-008 v3.1, task-specs T-08 part 2). The polygon is
/// read from the embedded <c>ksa-boundary.geojson</c> only to find vertices and edges; every projected point is
/// made by PostGIS <c>ST_Project</c> and its side is asserted with <c>ST_Covers</c> against the loaded boundary.
/// </summary>
public static class BoundaryFixtures
{
    public readonly record struct Pt(double Lat, double Lng);

    public readonly record struct Vertex(int Ring, int Index, double Lat, double Lng);

    private static readonly Lazy<List<Pt[]>> Rings = new(LoadRings);

    /// <summary>First vertex of the pinned boundary (the point the "exactly on a boundary vertex" case uses).</summary>
    public static Pt BoundaryVertex() => Rings.Value[0][0];

    public static async Task<(Pt Inside, Pt Outside)> NearestBorderVertexPairAsync(
        string connectionString, double anchorLat, double anchorLng)
    {
        var vertex = NearestVertex(anchorLat, anchorLng);
        var ring = Rings.Value[vertex.Ring];
        var previous = ring[(vertex.Index - 1 + ring.Length) % ring.Length];
        var next = ring[(vertex.Index + 1) % ring.Length];

        // The border turns at a vertex, so try the tangent of both adjacent edges before giving up.
        var bearings = new[]
        {
            Bearing(previous, next),
            Bearing(previous, new Pt(vertex.Lat, vertex.Lng)),
            Bearing(new Pt(vertex.Lat, vertex.Lng), next),
        };
        foreach (var bearing in bearings)
        {
            foreach (var azimuth in new[] { bearing + 90, bearing - 90 })
            {
                var pair = await SplitPairAsync(connectionString, new Pt(vertex.Lat, vertex.Lng), 50, azimuth);
                if (pair is not null) return pair.Value;
            }
        }
        throw new InvalidOperationException($"No 50 m inside/outside pair at the vertex {vertex.Lat},{vertex.Lng}");
    }

    public static async Task<(Pt Inside, Pt Outside)> MidEdgePairAsync(
        string connectionString, double anchorLat, double anchorLng)
    {
        var anchor = new Pt(anchorLat, anchorLng);
        var edges = new List<(Pt P, Pt Q, double Length, double AnchorDistance)>();
        foreach (var ring in Rings.Value)
        {
            for (var i = 0; i < ring.Length; i++)
            {
                var p = ring[i];
                var q = ring[(i + 1) % ring.Length];
                var length = DistanceMeters(p, q);
                if (length < 5000) continue;
                edges.Add((p, q, length, DistanceMeters(anchor, Midpoint(p, q))));
            }
        }

        foreach (var edge in edges.OrderBy(e => e.AnchorDistance))
        {
            var bearing = Bearing(edge.P, edge.Q);
            var midpoint = await ProjectAsync(connectionString, edge.P.Lat, edge.P.Lng, edge.Length / 2, bearing);
            var pair = await SplitPairAsync(connectionString, midpoint, 50, bearing + 90);
            if (pair is not null) return pair.Value;
        }
        throw new InvalidOperationException($"No long straight edge near {anchorLat},{anchorLng}");
    }

    /// <summary>
    /// 1 km either side of a sea-limit point along the line from the city through that point. Jeddah and Farasan
    /// use the nearest sea point recorded by the T-02 source check; Dammam uses the nearest boundary point.
    /// </summary>
    public static async Task<(Pt Inside, Pt Outside)> SeaLimitPairAsync(
        string connectionString, Pt city, Pt limit)
    {
        var bearing = Bearing(city, limit);
        var inside = await ProjectAsync(connectionString, limit.Lat, limit.Lng, 1000, bearing + 180);
        var outside = await ProjectAsync(connectionString, limit.Lat, limit.Lng, 1000, bearing);
        return (inside, outside);
    }

    public static async Task<Pt> ClosestBoundaryPointAsync(string connectionString, Pt point)
    {
        var sql =
            "SELECT ST_Y(p)::text || ',' || ST_X(p)::text FROM (" +
            "SELECT ST_ClosestPoint(ST_Boundary(ST_Union(geom)), " +
            $"ST_SetSRID(ST_MakePoint({D(point.Lng)}, {D(point.Lat)}), 4326)) AS p FROM ksa_boundary) s";
        return ParsePoint(await Db.ScalarAsync<string>(connectionString, sql));
    }

    public static async Task<Pt> ProjectAsync(
        string connectionString, double lat, double lng, double distanceMeters, double azimuthDegrees)
    {
        var sql =
            "SELECT ST_Y(p)::text || ',' || ST_X(p)::text FROM (" +
            $"SELECT ST_Project(ST_SetSRID(ST_MakePoint({D(lng)}, {D(lat)}), 4326)::geography, " +
            $"{D(distanceMeters)}, radians({D(azimuthDegrees)}))::geometry AS p) s";
        return ParsePoint(await Db.ScalarAsync<string>(connectionString, sql));
    }

    public static Task<bool> CoveredAsync(string connectionString, double lat, double lng) =>
        Db.ScalarAsync<bool>(connectionString,
            "SELECT EXISTS (SELECT 1 FROM ksa_boundary WHERE ST_Covers(geom, " +
            $"ST_SetSRID(ST_MakePoint({D(lng)}, {D(lat)}), 4326)))");

    private static async Task<(Pt Inside, Pt Outside)?> SplitPairAsync(
        string connectionString, Pt center, double distanceMeters, double azimuth)
    {
        var a = await ProjectAsync(connectionString, center.Lat, center.Lng, distanceMeters, azimuth);
        var b = await ProjectAsync(connectionString, center.Lat, center.Lng, distanceMeters, azimuth + 180);
        var aInside = await CoveredAsync(connectionString, a.Lat, a.Lng);
        var bInside = await CoveredAsync(connectionString, b.Lat, b.Lng);
        if (aInside == bInside) return null;
        return aInside ? (a, b) : (b, a);
    }

    private static Vertex NearestVertex(double lat, double lng)
    {
        var best = new Vertex(0, 0, 0, 0);
        var bestDistance = double.MaxValue;
        var rings = Rings.Value;
        for (var r = 0; r < rings.Count; r++)
        {
            for (var i = 0; i < rings[r].Length; i++)
            {
                var d = DistanceMeters(new Pt(lat, lng), rings[r][i]);
                if (d >= bestDistance) continue;
                bestDistance = d;
                best = new Vertex(r, i, rings[r][i].Lat, rings[r][i].Lng);
            }
        }
        return best;
    }

    private static List<Pt[]> LoadRings()
    {
        using var doc = JsonDocument.Parse(BoundaryFiles.GeometryJson());
        var rings = new List<Pt[]>();
        foreach (var polygon in doc.RootElement.GetProperty("coordinates").EnumerateArray())
        {
            foreach (var ring in polygon.EnumerateArray())
            {
                var points = ring.EnumerateArray()
                    .Select(p => new Pt(p[1].GetDouble(), p[0].GetDouble()))
                    .ToList();
                // The GeoJSON ring repeats its first point at the end; the helpers use modulo neighbours.
                if (points.Count > 1 && points[0] == points[^1]) points.RemoveAt(points.Count - 1);
                rings.Add(points.ToArray());
            }
        }
        return rings;
    }

    private static Pt ParsePoint(string text)
    {
        var parts = text.Split(',');
        return new Pt(
            double.Parse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture),
            double.Parse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture));
    }

    private static Pt Midpoint(Pt a, Pt b)
    {
        // A short edge (5–40 km) is straight enough that the average is the midpoint; the exact midpoint is then
        // recomputed with ST_Project along the edge in MidEdgePairAsync.
        return new Pt((a.Lat + b.Lat) / 2, (a.Lng + b.Lng) / 2);
    }

    private static double Bearing(Pt from, Pt to)
    {
        var lat1 = DegreesToRadians(from.Lat);
        var lat2 = DegreesToRadians(to.Lat);
        var deltaLng = DegreesToRadians(to.Lng - from.Lng);
        var y = Math.Sin(deltaLng) * Math.Cos(lat2);
        var x = Math.Cos(lat1) * Math.Sin(lat2) - Math.Sin(lat1) * Math.Cos(lat2) * Math.Cos(deltaLng);
        return (RadiansToDegrees(Math.Atan2(y, x)) + 360) % 360;
    }

    private static double DistanceMeters(Pt a, Pt b)
    {
        const double earthRadius = 6_371_008.8;
        var lat1 = DegreesToRadians(a.Lat);
        var lat2 = DegreesToRadians(b.Lat);
        var deltaLat = DegreesToRadians(b.Lat - a.Lat);
        var deltaLng = DegreesToRadians(b.Lng - a.Lng);
        var h = Math.Sin(deltaLat / 2) * Math.Sin(deltaLat / 2) +
                Math.Cos(lat1) * Math.Cos(lat2) * Math.Sin(deltaLng / 2) * Math.Sin(deltaLng / 2);
        return 2 * earthRadius * Math.Atan2(Math.Sqrt(h), Math.Sqrt(1 - h));
    }

    private static double DegreesToRadians(double degrees) => degrees * Math.PI / 180;
    private static double RadiansToDegrees(double radians) => radians * 180 / Math.PI;
    private static string D(double value) => value.ToString("R", CultureInfo.InvariantCulture);
}
