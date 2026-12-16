using System.Security.Cryptography.X509Certificates;
using GeoAssets.Api.Data;
using Microsoft.AspNetCore.DataProtection;

namespace GeoAssets.Api.Infrastructure;

/// <summary>
/// Data Protection keys in table <c>data_protection_keys</c>, encrypted with the certificate of scripts/dev/setup
/// (ADR-007 v2.2, task-specs T-02 Q10). Without a certificate (Development only — outside Development T-01 refuses to
/// start) the keys are stored unencrypted and a warning is logged.
/// </summary>
public static class DataProtectionSetup
{
    public const string ApplicationName = "GeoAssets";

    public static void AddGeoAssetsDataProtection(this WebApplicationBuilder builder)
    {
        var dataProtection = builder.Services.AddDataProtection()
            .SetApplicationName(ApplicationName)
            .PersistKeysToDbContext<AppDbContext>();

        var path = builder.Configuration["DataProtection:CertificatePath"];
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return; // Development without a certificate; T-01 StartupChecks refuses this outside Development
        }
        var certificate = X509CertificateLoader.LoadPkcs12FromFile(path, builder.Configuration["DataProtection:CertificatePassword"]);
        // A certificate that is not in a certificate store must also be named for decryption.
        dataProtection.ProtectKeysWithCertificate(certificate).UnprotectKeysWithAnyCertificate(certificate);
    }

    /// <summary>Logged once at start when the key ring is not encrypted.</summary>
    public static void WarnWhenUnencrypted(WebApplication app)
    {
        if (string.IsNullOrWhiteSpace(app.Configuration["DataProtection:CertificatePath"]))
        {
            app.Logger.LogWarning("DataProtection__CertificatePath is not set: Data Protection keys are stored unencrypted (Development only).");
        }
    }
}
