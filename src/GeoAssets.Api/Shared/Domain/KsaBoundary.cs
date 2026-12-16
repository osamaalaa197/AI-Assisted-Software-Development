using NetTopologySuite.Geometries;

namespace GeoAssets.Api.Shared.Domain;

/// <summary>One subdivided piece (≤ 256 vertices) of the Kingdom's boundary (data-model §ksa_boundary; ADR-008).</summary>
public class KsaBoundary
{
    public int Id { get; set; }
    public MultiPolygon Geom { get; set; } = null!;
}
