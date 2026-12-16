using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace GeoAssets.Tests.Integration;

/// <summary>Starts the API in memory with the given environment and settings.</summary>
public sealed class ApiFactory(
    string? connectionString,
    string environment = "Development",
    IReadOnlyDictionary<string, string?>? settings = null) : WebApplicationFactory<Program>
{
    public const string DefaultTileUrl = "https://tile.openstreetmap.org/{z}/{x}/{y}.png";
    public const string AdminUsername = "admin";
    public const string AdminPassword = "test-admin-pass";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(environment);
        builder.UseSetting("ConnectionStrings:Default", connectionString);
        builder.UseSetting("Map:TileUrl", DefaultTileUrl);
        // First admin (FR-03): needed on every fresh database; tests override or clear them.
        builder.UseSetting("GEOASSETS_ADMIN_USERNAME", AdminUsername);
        builder.UseSetting("GEOASSETS_ADMIN_PASSWORD", AdminPassword);
        foreach (var (key, value) in settings ?? new Dictionary<string, string?>())
        {
            builder.UseSetting(key, value);
        }
    }
}
