using GeoAssets.Api.Shared;

namespace GeoAssets.Api.Infrastructure;

/// <summary>
/// File-system photo store on the photos volume (ADR-003, ADR-010): <c>Photos:Root</c> or <c>photos</c> under the
/// content root. Temporary files live in <c>.staging/</c>; final files in <c>{assetId}/{guid}.jpg|png</c> with the
/// thumbnail beside it as <c>{guid}_thumb.jpg|png</c>. Stored paths use '/' in the database.
/// </summary>
public sealed class FilePhotoStore : IPhotoStore
{
    private const string StagingFolder = ".staging";
    private readonly string _root;
    private readonly string _rootWithSeparator;

    public FilePhotoStore(IConfiguration configuration, IHostEnvironment environment)
    {
        var configured = configuration["Photos:Root"];
        _root = Path.GetFullPath(string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(environment.ContentRootPath, "photos")
            : Path.IsPathRooted(configured)
                ? configured
                : Path.Combine(environment.ContentRootPath, configured));
        _rootWithSeparator = _root.EndsWith(Path.DirectorySeparatorChar) ? _root : _root + Path.DirectorySeparatorChar;
    }

    public async Task<StagedPhoto> StageAsync(byte[] original, byte[] thumbnail, string extension, CancellationToken cancel)
    {
        var token = Guid.NewGuid().ToString("N");
        var staged = new StagedPhoto(token, extension);
        var originalTemp = StagingPath(token, extension);
        var thumbnailTemp = StagingPath(token + "_thumb", extension);
        Directory.CreateDirectory(Path.GetDirectoryName(originalTemp)!);
        try
        {
            await File.WriteAllBytesAsync(originalTemp, original, cancel);
            await File.WriteAllBytesAsync(thumbnailTemp, thumbnail, cancel);
            return staged;
        }
        catch
        {
            await TryDeleteAsync(originalTemp);
            await TryDeleteAsync(thumbnailTemp);
            throw;
        }
    }

    public Task<string> CommitAsync(StagedPhoto staged, long assetId, CancellationToken cancel)
    {
        cancel.ThrowIfCancellationRequested();
        var relative = $"{assetId}/{staged.Token}{staged.Extension}";
        var finalOriginal = Resolve(relative);
        var finalThumbnail = Resolve(ThumbnailPath(relative));
        var originalTemp = StagingPath(staged.Token, staged.Extension);
        var thumbnailTemp = StagingPath(staged.Token + "_thumb", staged.Extension);

        Directory.CreateDirectory(Path.GetDirectoryName(finalOriginal)!);
        try
        {
            File.Move(originalTemp, finalOriginal);
            File.Move(thumbnailTemp, finalThumbnail);
            return Task.FromResult(relative);
        }
        catch
        {
            TryDelete(finalOriginal);
            TryDelete(finalThumbnail);
            throw;
        }
    }

    public Task DiscardAsync(StagedPhoto staged, CancellationToken cancel)
    {
        TryDelete(StagingPath(staged.Token, staged.Extension));
        TryDelete(StagingPath(staged.Token + "_thumb", staged.Extension));
        return Task.CompletedTask;
    }

    public Task DeleteAsync(string photoPath, CancellationToken cancel)
    {
        TryDelete(Resolve(photoPath));
        TryDelete(Resolve(ThumbnailPath(photoPath)));
        return Task.CompletedTask;
    }

    public async Task<byte[]?> ReadAsync(string photoPath, bool thumbnail, CancellationToken cancel)
    {
        var fullPath = Resolve(thumbnail ? ThumbnailPath(photoPath) : photoPath);
        if (!File.Exists(fullPath)) return null;
        return await File.ReadAllBytesAsync(fullPath, cancel);
    }

    private string StagingPath(string name, string extension) => Resolve($"{StagingFolder}/{name}{extension}");

    /// <summary>The thumbnail sits beside the photo with <c>_thumb</c> before the extension.</summary>
    public static string ThumbnailPath(string photoPath)
    {
        var extension = Path.GetExtension(photoPath);
        return photoPath[..^extension.Length] + "_thumb" + extension;
    }

    private string Resolve(string relativePath)
    {
        var normalized = relativePath.Replace('/', Path.DirectorySeparatorChar);
        var full = Path.GetFullPath(Path.Combine(_root, normalized));
        if (!full.StartsWith(_rootWithSeparator, StringComparison.Ordinal) && full != _root)
            throw new InvalidOperationException("Photo path escapes the photo root.");
        return full;
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
            // Best-effort cleanup: a failed delete must not hide the original failure or fail a committed save.
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private static Task TryDeleteAsync(string path)
    {
        TryDelete(path);
        return Task.CompletedTask;
    }
}
