using System.Globalization;
using GeoAssets.Api.Data;
using GeoAssets.Api.Infrastructure;
using GeoAssets.Api.Shared;
using GeoAssets.Api.Shared.Domain;
using Microsoft.EntityFrameworkCore;

namespace GeoAssets.Api.Features.Proximity;

/// <summary>
/// <c>GET /api/assets/nearby</c> of api-contract v1.4 (FR-22, FR-26; task-specs T-08, T-10). The route moved here from
/// Features/Assets in its own PR (T-10 Q2, approved) so that Proximity owns the nearby answer; the URL and the
/// validation are unchanged. The inside check is built in T-08; the <c>nearby</c> list is filled by T-10.
/// </summary>
public static class ProximityEndpoints
{
    public sealed record NearbyItem(long Id, string AssetNumber, string Name, double DistanceM);

    /// <summary>The answer of <c>GET /assets/nearby</c>. <c>nearby</c> is always empty until T-10 Part 1 fills it.</summary>
    public sealed record NearbyResponse(bool InsideKsa, NearbyItem[] Nearby);

    public static IEndpointRouteBuilder MapProximityEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/assets/nearby", NearbyAsync).RequireAuthorization(AuthSetup.AdminPolicy)
            .Produces<NearbyResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);
        return app;
    }

    /// <summary>
    /// Inside check for the map and the asset form (FR-22, FR-26; task-specs T-08 part 2). Coordinates arrive as
    /// text so a non-numeric value is reported as <c>INVALID_COORDINATE</c> like a missing or out-of-range one
    /// (TC-077). Without <c>categoryId</c> only <c>insideKsa</c> is answered.
    /// </summary>
    private static async Task<IResult> NearbyAsync(
        string? lat, string? lng, string? categoryId, string? excludeId,
        AppDbContext db, CancellationToken cancel)
    {
        var errors = new Dictionary<string, string[]>();
        var latitude = Spatial.Coordinate(lat, -90, 90);
        var longitude = Spatial.Coordinate(lng, -180, 180);
        if (latitude is null) errors["lat"] = [ErrorCodes.InvalidCoordinate];
        if (longitude is null) errors["lng"] = [ErrorCodes.InvalidCoordinate];

        int? parsedCategoryId = null;
        if (categoryId is not null)
        {
            if (int.TryParse(categoryId, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id) && id > 0)
                parsedCategoryId = id;
            else
                errors["categoryId"] = [ErrorCodes.InvalidValue];
        }

        if (excludeId is not null &&
            !(long.TryParse(excludeId, NumberStyles.Integer, CultureInfo.InvariantCulture, out var excluded) && excluded > 0))
            errors["excludeId"] = [ErrorCodes.InvalidValue];

        if (parsedCategoryId is int category && !await db.Categories.AnyAsync(c => c.Id == category, cancel))
            errors["categoryId"] = [ErrorCodes.InvalidValue];

        if (errors.Count > 0) return Problems.FieldErrors(StatusCodes.Status400BadRequest, errors);

        var inside = await Spatial.InsideKsaAsync(db, new GeoPoint(latitude!.Value, longitude!.Value), cancel);
        return Results.Ok(new NearbyResponse(inside, []));
    }
}
