using NetTopologySuite.Geometries;

namespace GeoAssets.Api.Shared.Domain;

/// <summary>A field asset (data-model §assets; FR-09–FR-14, FR-20–FR-22).</summary>
public class Asset
{
    public long Id { get; set; }
    /// <summary><c>AST-nnnnnn</c>, set by the database from <c>asset_number_seq</c>; never updated (R-01).</summary>
    public string AssetNumber { get; set; } = "";
    public string Name { get; set; } = "";
    public int CategoryId { get; set; }
    public Category? Category { get; set; }
    public string Status { get; set; } = AssetStatuses.Good;
    /// <summary>WGS84 point (x = longitude, y = latitude); build it only with <see cref="GeoPointMapper"/>.</summary>
    public Point Location { get; set; } = null!;
    public string? PhotoPath { get; set; }
    public string? Notes { get; set; }
    public string SearchText { get; set; } = "";
    public DateTime RegisteredAt { get; set; }
    public bool IsArchived { get; set; }
    public DateTime? ArchivedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    /// <summary>PostgreSQL <c>xmin</c>, the optimistic concurrency token (TC-082).</summary>
    public uint Version { get; set; }
}

/// <summary>The three statuses of FR-20, as stored in <c>assets.status</c>.</summary>
public static class AssetStatuses
{
    public const string Good = "GOOD";
    public const string NeedsMaintenance = "NEEDS_MAINTENANCE";
    public const string OutOfService = "OUT_OF_SERVICE";
}
