namespace GeoAssets.Tests.Integration;

/// <summary>
/// TC-073 (partial) — the app fails fast with a clear message when a required setting is missing
/// (ADR-011 v1.1) and, outside Development, when a certificate file is missing (T-01, D-42 Q3).
/// </summary>
[Collection(PostGisCollection.Name)]
public class StartupTests(PostGisFixture db) : IDisposable
{
    private const string AnyConnectionString = "Host=127.0.0.1;Port=1;Database=none;Username=none;Password=none";
    private readonly string _dir = Directory.CreateTempSubdirectory("geoassets-certs-").FullName;

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    [Fact]
    public void TC073_App_RefusesToStart_WithoutCertificates_OutsideDevelopment()
    {
        using var factory = new ApiFactory(AnyConnectionString, "Production");

        var error = Assert.ThrowsAny<InvalidOperationException>(() => factory.CreateClient());

        Assert.Contains("Kestrel__Certificates__Default__Path", error.Message);
        Assert.Contains("Kestrel__Certificates__Default__KeyPath", error.Message);
        Assert.Contains("DataProtection__CertificatePath", error.Message);
        Assert.Contains("scripts/dev/setup", error.Message);
    }

    [Fact]
    public void TC073_App_RefusesToStart_WhenACertificateFileDoesNotExist()
    {
        var settings = CertificateSettings();
        settings["DataProtection:CertificatePath"] = Path.Combine(_dir, "missing.pfx");
        using var factory = new ApiFactory(AnyConnectionString, "Production", settings);

        var error = Assert.ThrowsAny<InvalidOperationException>(() => factory.CreateClient());

        Assert.Contains("DataProtection__CertificatePath", error.Message);
        Assert.DoesNotContain("Kestrel__Certificates__Default__Path", error.Message);
    }

    [Fact]
    public void TC073_App_Starts_WithCertificateFiles_OutsideDevelopment()
    {
        using var factory = new ApiFactory(db.ConnectionString, "Production", CertificateSettings());

        using var client = factory.CreateClient();

        Assert.NotNull(client);
    }

    [Fact]
    public void TC073_App_RefusesToStart_WithoutConnectionString()
    {
        using var factory = new ApiFactory(connectionString: null);

        var error = Assert.ThrowsAny<InvalidOperationException>(() => factory.CreateClient());

        Assert.Contains("ConnectionStrings__Default", error.Message);
    }

    private Dictionary<string, string?> CertificateSettings()
    {
        string File(string name)
        {
            var path = Path.Combine(_dir, name);
            System.IO.File.WriteAllText(path, "placeholder");
            return path;
        }

        return new Dictionary<string, string?>
        {
            ["Kestrel:Certificates:Default:Path"] = File("tls.pem"),
            ["Kestrel:Certificates:Default:KeyPath"] = File("tls-key.pem"),
            ["DataProtection:CertificatePath"] = TestCertificate.WritePfx(_dir),
            ["DataProtection:CertificatePassword"] = TestCertificate.Password,
        };
    }
}
