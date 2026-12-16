using System.Security.Cryptography;

namespace GeoAssets.Tests.Integration;

/// <summary>Reads committed files of the repository (found from the test binaries by GeoAssets.sln).</summary>
public static class RepoFiles
{
    public static string Root { get; } = FindRoot();

    public static string PathOf(string relative) => Path.Combine(Root, relative);

    public static string Sha256(string relative) =>
        Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(PathOf(relative))));

    private static string FindRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "GeoAssets.sln"))) return dir.FullName;
        }
        throw new InvalidOperationException("GeoAssets.sln not found above the test binaries.");
    }
}
