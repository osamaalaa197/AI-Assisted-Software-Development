using GeoAssets.Api.Data;
using GeoAssets.Api.Shared.Domain;
using Microsoft.EntityFrameworkCore;

namespace GeoAssets.Api.Features.Dashboard;

/// <summary>
/// <c>GET /api/dashboard</c> of api-contract v1.4 (FR-31; task-specs T-14, D-58): counts of <b>active</b> assets
/// in total, per status and per category, for every signed-in user. Counts only; no drill-down (OE-03 is future).
/// One statement: every category × status pair is joined to the active assets with a <c>GROUP BY</c>, so
/// categories without assets and statuses with zero count come back as 0 and the query uses the partial index
/// <c>(category_id, status) WHERE NOT is_archived</c> (data-model §Indexes).
/// </summary>
public static class DashboardEndpoints
{
    /// <summary>The three statuses of FR-20, always present in <c>byStatus</c> (D-58 Q1).</summary>
    public static readonly string[] Statuses =
    [
        AssetStatuses.Good,
        AssetStatuses.NeedsMaintenance,
        AssetStatuses.OutOfService,
    ];

    public sealed record CategoryCount(int Id, string NameAr, string NameEn, int Count);

    public sealed record DashboardResponse(
        int Total,
        IReadOnlyDictionary<string, int> ByStatus,
        IReadOnlyList<CategoryCount> ByCategory);

    /// <summary>One row of the GROUP BY: a category and one status with its active-asset count.</summary>
    public sealed class CountRow
    {
        public int CategoryId { get; set; }
        public string NameAr { get; set; } = "";
        public string NameEn { get; set; } = "";
        public string Status { get; set; } = "";
        public long Count { get; set; }
    }

    // The status list comes from the constants above, never from the request, so the interpolation is safe.
    private static readonly string CountSql = $"""
        SELECT c.id AS category_id, c.name_ar AS name_ar, c.name_en AS name_en,
               s.status AS status, COUNT(a.id) AS count
        FROM categories c
        CROSS JOIN (VALUES {string.Join(", ", Statuses.Select(s => $"('{s}')"))}) AS s(status)
        LEFT JOIN assets a ON a.category_id = c.id AND a.status = s.status AND NOT a.is_archived
        GROUP BY c.id, c.name_ar, c.name_en, s.status
        """;

    public static IEndpointRouteBuilder MapDashboardEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/dashboard", GetAsync)
            .RequireAuthorization()
            .Produces<DashboardResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);
        return app;
    }

    private static async Task<IResult> GetAsync(AppDbContext db, CancellationToken cancel)
    {
        var rows = await db.Database.SqlQueryRaw<CountRow>(CountSql).ToListAsync(cancel);
        return Results.Ok(Build(rows));
    }

    /// <summary>Folds the rows into the contract shape; categories sorted by count descending, then id ascending.</summary>
    public static DashboardResponse Build(IEnumerable<CountRow> rows)
    {
        var list = rows.ToList();
        var byStatus = Statuses.ToDictionary(s => s, s => (int)list.Where(r => r.Status == s).Sum(r => r.Count));
        var byCategory = list
            .GroupBy(r => r.CategoryId)
            .Select(g => new CategoryCount(
                g.Key, g.First().NameAr, g.First().NameEn, (int)g.Sum(r => r.Count)))
            .OrderByDescending(c => c.Count)
            .ThenBy(c => c.Id)
            .ToList();
        return new DashboardResponse(byStatus.Values.Sum(), byStatus, byCategory);
    }
}
