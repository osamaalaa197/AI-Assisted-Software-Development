using Npgsql;

namespace GeoAssets.Api.Features.Health;

/// <summary>GET /api/health — liveness for compose (api-contract; T-01 D-42 Q5).</summary>
public static class HealthEndpoints
{
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/health", CheckAsync).AllowAnonymous();
        return app;
    }

    /// <summary>200 when a database connection opens and answers, 503 otherwise.</summary>
    private static async Task<IResult> CheckAsync(IConfiguration configuration, ILoggerFactory loggers, CancellationToken cancel)
    {
        try
        {
            await using var connection = new NpgsqlConnection(configuration.GetConnectionString("Default"));
            await connection.OpenAsync(cancel);
            // A pooled connection opens without reaching the server; a round trip proves the database answers.
            await using var ping = new NpgsqlCommand("SELECT 1", connection);
            await ping.ExecuteScalarAsync(cancel);
            return Results.Ok();
        }
        catch (Exception error) when (error is NpgsqlException or TimeoutException or System.Net.Sockets.SocketException)
        {
            loggers.CreateLogger(typeof(HealthEndpoints)).LogWarning("Health check: database unavailable ({ErrorType})", error.GetType().Name);
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }
    }
}
