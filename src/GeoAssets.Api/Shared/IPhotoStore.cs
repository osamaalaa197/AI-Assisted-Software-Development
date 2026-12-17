namespace GeoAssets.Api.Shared;

/// <summary>
/// Stored-photo port (ADR-003, ADR-010): stage processed bytes under a temporary name, promote them to
/// <c>{assetId}/{guid}.jpg|png</c>, read the photo or its <c>_thumb</c> and delete both files. The implementation
/// lives in Infrastructure; asset code only sees this port.
/// </summary>
public interface IPhotoStore
{
    /// <summary>Writes the processed original and thumbnail under temporary names before the database work.</summary>
    Task<StagedPhoto> StageAsync(byte[] original, byte[] thumbnail, string extension, CancellationToken cancel);

    /// <summary>Moves a staged photo and its thumbnail to the asset's final generated names; returns the stored path.</summary>
    Task<string> CommitAsync(StagedPhoto staged, long assetId, CancellationToken cancel);

    /// <summary>Deletes the temporary files of a staged photo that will not be committed.</summary>
    Task DiscardAsync(StagedPhoto staged, CancellationToken cancel);

    /// <summary>Deletes the photo and its derived thumbnail; missing files are ignored.</summary>
    Task DeleteAsync(string photoPath, CancellationToken cancel);

    /// <summary>Reads the photo or its derived thumbnail, or null when the file does not exist.</summary>
    Task<byte[]?> ReadAsync(string photoPath, bool thumbnail, CancellationToken cancel);
}

/// <summary>The temporary files of one upload; the extension is <c>.jpg</c> or <c>.png</c>.</summary>
public sealed record StagedPhoto(string Token, string Extension);
