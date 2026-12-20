namespace GeoAssets.Api.Shared;

/// <summary>
/// Asset-list search port (ADR-003 v4.1, ADR-009; task-specs T-12): pg_trgm is PostgreSQL-specific, so the query
/// lives in Infrastructure behind this port and the Search feature only validates input and shapes the HTTP answer.
/// </summary>
public interface IAssetSearch
{
    Task<AssetSearchResult> SearchAsync(AssetSearchRequest request, CancellationToken cancel);
}

/// <summary>
/// One validated search request: the normalised query text (already trimmed and normalised; null = no text filter),
/// filters combined with AND, Riyadh calendar days (both inclusive) and a 1-based page.
/// </summary>
public sealed record AssetSearchRequest(
    string? Query,
    int[] CategoryIds,
    string[] Statuses,
    DateOnly? From,
    DateOnly? To,
    int Page)
{
    public const int PageSize = 20;
}

/// <summary>The <c>AssetListItem</c> DTO of api-contract v1.4 (never photo path, archive fields or search text).</summary>
public sealed record AssetListItem(
    long Id, string AssetNumber, string Name, int CategoryId, string Status, DateTime RegisteredAt, bool HasPhoto);

/// <summary>The answer of <c>GET /assets</c>: one page plus the total match count for the same filters.</summary>
public sealed record AssetSearchResult(IReadOnlyList<AssetListItem> Items, int Total, int Page);
