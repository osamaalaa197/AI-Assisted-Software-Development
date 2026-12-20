namespace GeoAssets.Api.Features.Config;

/// <summary>GET /api/config — values the SPA needs at run time (task-specs T-09 Q1, D-53).</summary>
public static class ConfigEndpoints
{
    /// <summary>Only configuration the browser may read: the tile URL from <c>Map:TileUrl</c> (ADR-006).</summary>
    public sealed record ConfigResponse(string TileUrl);

    public static IEndpointRouteBuilder MapConfigEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/config", (IConfiguration configuration) => new ConfigResponse(configuration["Map:TileUrl"]!))
            .Produces<ConfigResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);
        return app;
    }
}
