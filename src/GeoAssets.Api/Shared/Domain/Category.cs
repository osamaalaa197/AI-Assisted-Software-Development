namespace GeoAssets.Api.Shared.Domain;

/// <summary>A type of asset in Arabic and English (data-model §categories; FR-17–FR-19).</summary>
public class Category
{
    public int Id { get; set; }
    /// <summary>As typed.</summary>
    public string NameAr { get; set; } = "";
    /// <summary>Normalised Arabic name, unique (TC-021); written by the API on every save (T-06).</summary>
    public string NameArNorm { get; set; } = "";
    public string NameEn { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}
