using System.Globalization;
using GeoAssets.Api.Shared;
using GeoAssets.Api.Shared.Domain;

namespace GeoAssets.Api.Features.Assets.Rules;

/// <summary>
/// Input rules of <c>/assets</c> (api-contract v1.4 §Input validation; task-specs T-08): name trimmed 1–100,
/// notes trimmed 0–1,000 (blank becomes null), status one of the three enum values, lat/lng finite and in range.
/// Coordinates arrive as text (multipart fields and query strings) and are parsed invariantly, so a non-numeric
/// value gets the same <c>INVALID_COORDINATE</c> as a missing, non-finite or out-of-range one (TC-077).
/// One code per field; the category existence check is done by the endpoint against the database.
/// </summary>
public static class AssetInput
{
    public const int NameMaxLength = 100;
    public const int NotesMaxLength = 1000;

    public sealed record Values(string Name, string? Notes, string Status, int CategoryId, GeoPoint Location);

    public static (Values? Values, Dictionary<string, string[]> Errors) Check(
        string? name, int? categoryId, string? status, string? lat, string? lng, string? notes)
    {
        var errors = new Dictionary<string, string[]>();

        var cleanName = name?.Trim() ?? "";
        if (cleanName.Length == 0) errors["name"] = [ErrorCodes.Required];
        else if (cleanName.Length > NameMaxLength) errors["name"] = [ErrorCodes.MaxLength];

        if (categoryId is null) errors["categoryId"] = [ErrorCodes.Required];
        else if (categoryId <= 0) errors["categoryId"] = [ErrorCodes.InvalidValue];

        var cleanStatus = status?.Trim() ?? "";
        if (cleanStatus.Length == 0) errors["status"] = [ErrorCodes.Required];
        else if (cleanStatus is not (AssetStatuses.Good or AssetStatuses.NeedsMaintenance or AssetStatuses.OutOfService))
            errors["status"] = [ErrorCodes.InvalidValue];

        var latitude = Coordinate(lat, -90, 90);
        var longitude = Coordinate(lng, -180, 180);
        if (latitude is null) errors["lat"] = [ErrorCodes.InvalidCoordinate];
        if (longitude is null) errors["lng"] = [ErrorCodes.InvalidCoordinate];

        var cleanNotes = notes?.Trim();
        if (cleanNotes is { Length: 0 }) cleanNotes = null;
        if (cleanNotes is { Length: > NotesMaxLength }) errors["notes"] = [ErrorCodes.MaxLength];

        return errors.Count == 0
            ? (new Values(cleanName, cleanNotes, cleanStatus, categoryId!.Value, new GeoPoint(latitude!.Value, longitude!.Value)), errors)
            : (null, errors);
    }

    /// <summary>
    /// A coordinate of the API contract (finite and in range) from its text form, or null when invalid. Used for
    /// the asset forms and <c>GET /assets/nearby</c>, so every path reports the same <c>INVALID_COORDINATE</c>.
    /// </summary>
    public static double? Coordinate(string? text, double min, double max) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
        && double.IsFinite(value) && value >= min && value <= max
            ? value
            : null;

    /// <summary>FR-28 / ADR-009: <c>Normalise(name) + ' ' + Normalise(asset_number)</c>, recomputed on every save.</summary>
    public static string SearchText(string name, string assetNumber) =>
        $"{ArabicText.Normalise(name)} {ArabicText.Normalise(assetNumber)}";
}
