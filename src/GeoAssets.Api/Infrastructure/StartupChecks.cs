namespace GeoAssets.Api.Infrastructure;

/// <summary>
/// Fail fast with a clear message when a required setting is missing or invalid (ADR-011 v1.1) and, outside
/// Development, when a certificate file is missing (T-01, D-42 Q3). Names are given as the
/// environment variables of .env.example.
/// </summary>
public static class StartupChecks
{
    private static readonly string[] CertificateSettings =
    [
        "Kestrel:Certificates:Default:Path",
        "Kestrel:Certificates:Default:KeyPath",
        "DataProtection:CertificatePath",
    ];

    public static void EnsureRequiredSettings(IConfiguration configuration, IHostEnvironment environment)
    {
        var problems = new List<string>();

        if (string.IsNullOrWhiteSpace(configuration.GetConnectionString("Default")))
        {
            problems.Add("ConnectionStrings__Default is not set.");
        }

        if (SecurityHeaders.TileOrigin(configuration["Map:TileUrl"]) is null)
        {
            problems.Add("Map__TileUrl is not an http(s) tile URL (e.g. https://tile.openstreetmap.org/{z}/{x}/{y}.png).");
        }

        // Behind a TLS-terminating proxy (e.g. Render) Kestrel never binds its own HTTPS endpoint, and the Data
        // Protection key ring is stored unencrypted (WarnWhenUnencrypted logs this) until a certificate is added
        // some other way — a deliberate trade-off for that hosting mode, not a Development-only relaxation.
        var behindTlsProxy = configuration.GetValue<bool>("Hosting:BehindTlsProxy");

        if (!environment.IsDevelopment() && !behindTlsProxy)
        {
            foreach (var key in CertificateSettings)
            {
                var path = configuration[key];
                if (string.IsNullOrWhiteSpace(path))
                {
                    problems.Add($"{EnvName(key)} is not set.");
                }
                else if (!File.Exists(path))
                {
                    problems.Add($"{EnvName(key)}: file not found ({path}).");
                }
            }
        }

        if (problems.Count > 0)
        {
            throw new InvalidOperationException(
                "GeoAssets cannot start:" + Environment.NewLine + "- " +
                string.Join(Environment.NewLine + "- ", problems) + Environment.NewLine +
                "Copy .env.example to .env, then run: bash scripts/dev/setup (README, Run).");
        }
    }

    private static string EnvName(string key) => key.Replace(":", "__", StringComparison.Ordinal);
}
