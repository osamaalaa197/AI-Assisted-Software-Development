namespace GeoAssets.Api.Shared;

/// <summary>
/// Map-points port (ADR-003, ADR-009; task-specs T-13): the active-asset filter and point projection live behind
/// this port in Infrastructure, so the Map feature only validates input and shapes the HTTP answer.
/// </summary>
public interface IAssetPoints
{
    Task<IReadOnlyList<AssetPoint>> PointsAsync(AssetPointsRequest request, CancellationToken cancel);
}

/// <summary>
/// One validated points request: the same filter values as <see cref="AssetSearchRequest"/> without a page, so the
/// map and the list select the same assets (TC-058).
/// </summary>
public sealed record AssetPointsRequest(
    string? Query,
    int[] CategoryIds,
    string[] Statuses,
    DateOnly? From,
    DateOnly? To);

/// <summary>One active asset on the map, coordinates as stored (WGS84); the endpoint rounds them to 7 decimals.</summary>
public sealed record AssetPoint(long Id, double Lat, double Lng, string Status, int CategoryId);
