namespace GeoAssets.Api.Shared.Domain;

/// <summary>Where the loaded boundary comes from and the result of its source check (data-model §boundary_source; TC-085).</summary>
public class BoundarySource
{
    public short Id { get; set; }
    public string Name { get; set; } = "";
    public string SourceVersion { get; set; } = "";
    public DateTime ExtractedAt { get; set; }
    public string Licence { get; set; } = "";
    public string FilesSha256 { get; set; } = "";
    public string Notes { get; set; } = "";
    public DateTime LoadedAt { get; set; }
}
