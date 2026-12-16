using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace GeoAssets.Api.Data;

/// <summary>
/// Runs before the app serves requests (task-specs T-02 Q2): apply migrations, seed, then make sure the Data
/// Protection key ring exists in the database. An unreachable database or invalid admin variables stop the start.
/// </summary>
public static class DatabaseStartup
{
    public static async Task RunAsync(IServiceProvider services, CancellationToken cancel = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync(cancel);
        await Seed.CategoriesAsync(db, cancel);
        await Seed.FirstAdminAsync(db, scope.ServiceProvider.GetRequiredService<IConfiguration>(), cancel);

        // The key ring is created lazily; protecting once writes the first key row on the first start.
        services.GetRequiredService<IDataProtectionProvider>().CreateProtector("GeoAssets.Startup").Protect([1]);
    }
}
