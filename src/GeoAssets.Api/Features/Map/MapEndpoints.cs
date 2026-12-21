using GeoAssets.Api.Data;
using GeoAssets.Api.Features.Map.Rules;
using GeoAssets.Api.Infrastructure;
using GeoAssets.Api.Shared;
using Microsoft.EntityFrameworkCore;

namespace GeoAssets.Api.Features.Map;

/// <summary>
/// <c>GET /api/assets/points</c> of api-contract v1.6 (FR-23, FR-24; task-specs T-13): every active asset matching
/// the list filters, as <c>[[id, lat, lng, status, categoryId], …]</c>, ordered like the list
/// (<c>registered_at DESC, id DESC</c>, so page 1 + page 2 + … of <c>GET /api/assets</c> is the same sequence) and
/// with coordinates rounded to 7 decimals. <c>page</c> is ignored and nothing is paged (Q2).
/// </summary>
public static class MapEndpoints
{
    public static IEndpointRouteBuilder MapMapEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/assets/points", PointsAsync).RequireAuthorization()
            .Produces<IReadOnlyList<object[]>>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized);
        return app;
    }

    private static async Task<IResult> PointsAsync(
        string? q, int[]? categoryIds, string[]? statuses, string? from, string? to,
        IAssetPoints points, AppDbContext db, CancellationToken cancel)
    {
        var (values, errors) = PointsInput.Check(q, categoryIds, statuses, from, to);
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

        var request = new AssetPointsRequest(values.Query, values.CategoryIds, values.Statuses, values.From, values.To);
        var rows = (await points.PointsAsync(request, cancel))
            .Select(p => new object[] { p.Id, Math.Round(p.Lat, 7), Math.Round(p.Lng, 7), p.Status, p.CategoryId })
            .ToArray();
        return Results.Ok(rows);
    }
}
