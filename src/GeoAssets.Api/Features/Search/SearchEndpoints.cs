using GeoAssets.Api.Data;
using GeoAssets.Api.Features.Search.Rules;
using GeoAssets.Api.Infrastructure;
using GeoAssets.Api.Shared;
using Microsoft.EntityFrameworkCore;

namespace GeoAssets.Api.Features.Search;

/// <summary>
/// <c>GET /api/assets</c> of api-contract v1.4 (FR-27–FR-30, FR-33; task-specs T-12): every signed-in user lists
/// active assets with text search, category/status/date filters combined with AND, 20 per page, newest first.
/// Query arrays use repeated keys without brackets (AI Lead answer 2026-12-20).
/// </summary>
public static class SearchEndpoints
{
    public static IEndpointRouteBuilder MapSearchEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/assets", SearchAsync).RequireAuthorization()
            .Produces<AssetSearchResult>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized);
        return app;
    }

    private static async Task<IResult> SearchAsync(
        string? q, int[]? categoryIds, string[]? statuses, string? from, string? to, int? page,
        IAssetSearch search, AppDbContext db, CancellationToken cancel)
    {
        var (values, errors) = SearchInput.Check(q, categoryIds, statuses, from, to, page);
        if (values is null || errors.Count > 0)
            return Problems.FieldErrors(StatusCodes.Status400BadRequest, errors);

        if (values.CategoryIds.Length > 0)
        {
            var existing = await db.Categories.AsNoTracking()
                .Where(c => values.CategoryIds.Contains(c.Id))
                .Select(c => c.Id)
                .ToListAsync(cancel);
            if (existing.Count != values.CategoryIds.Length)
                return Problems.FieldErrors(StatusCodes.Status400BadRequest,
                    new Dictionary<string, string[]> { ["categoryIds"] = [ErrorCodes.InvalidValue] });
        }

        var request = new AssetSearchRequest(
            values.Query, values.CategoryIds, values.Statuses, values.From, values.To, values.Page);
        return Results.Ok(await search.SearchAsync(request, cancel));
    }
}
