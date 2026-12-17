namespace GeoAssets.Api.Features.Assets.Rules;

/// <summary>
/// Photo limits of ADR-010 v1.1 and task-specs T-08: 5 MiB photo, 6 MiB request, 8,000 px per side, 40 MP and a
/// 320 px thumbnail on the long side. Kept without ASP.NET Core or Npgsql types for the architecture rule (TC-074).
/// </summary>
public static class PhotoRules
{
    public const int MaxBytes = 5 * 1024 * 1024;
    public const int MaxRequestBytes = 6 * 1024 * 1024;
    public const int MaxSide = 8000;
    public const long MaxPixels = 40_000_000;
    public const int ThumbnailLongSide = 320;
    public const int JpegQuality = 85;
}
