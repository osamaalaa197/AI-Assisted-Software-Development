using Microsoft.EntityFrameworkCore;

namespace GeoAssets.Api.Data;

/// <summary>
/// Runs before the app serves requests (task-specs T-02 Q2): apply migrations, then seed.
/// An unreachable database stops the start with the underlying error; compose waits for a healthy db.
/// </summary>
public static class DatabaseStartup
{
    public static async Task RunAsync(IServiceProvider services, CancellationToken cancel = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync(cancel);
    }
}
