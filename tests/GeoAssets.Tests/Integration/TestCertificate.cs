using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace GeoAssets.Tests.Integration;

/// <summary>A self-signed Data Protection certificate like the one scripts/dev/setup creates (.pfx with a password).</summary>
public static class TestCertificate
{
    public const string Password = "test-only-pfx-password";

    public static string WritePfx(string directory)
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest("CN=GeoAssets Data Protection (test)", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(1));
        var path = Path.Combine(directory, "dataprotection.pfx");
        File.WriteAllBytes(path, certificate.Export(X509ContentType.Pfx, Password));
        return path;
    }
}
