using System.Text.Json;

namespace GeoAssets.Api.Data;

/// <summary>
/// The pinned boundary files from <c>data/boundary/</c>, embedded in the assembly (task-specs T-02 Q5):
/// the built polygon, its source row and the result of the TC-085 source check.
/// </summary>
public static class BoundaryFiles
{
    private const string Prefix = "GeoAssets.Boundary.";

    /// <summary>The MultiPolygon geometry of <c>ksa-boundary.geojson</c>, as GeoJSON text.</summary>
    public static string GeometryJson()
    {
        using var doc = JsonDocument.Parse(Read("ksa-boundary.geojson")!);
        return doc.RootElement.GetProperty("features")[0].GetProperty("geometry").GetRawText();
    }

    public static BoundarySourceFile Source()
    {
        using var doc = JsonDocument.Parse(Read("boundary-source.json")!);
        var root = doc.RootElement;
        var hashes = string.Join("; ", root.GetProperty("files_sha256").EnumerateObject()
            .Select(file => $"{file.Name} {file.Value.GetString()}"));
        return new BoundarySourceFile(
            root.GetProperty("name").GetString()!,
            root.GetProperty("source_version").GetString()!,
            root.GetProperty("extracted_at").GetDateTime(),
            root.GetProperty("licence").GetString()!,
            hashes,
            CheckNotes());
    }

    /// <summary>The TC-085 result as text for <c>boundary_source.notes</c> (task-specs T-02 Q7).</summary>
    private static string CheckNotes()
    {
        var text = Read("check-result.json");
        if (text is null) return "TC-085 source check: not run.";
        using var doc = JsonDocument.Parse(text);
        var root = doc.RootElement;
        var lines = new List<string> { $"TC-085 source check (ADR-008 v3.1): {root.GetProperty("result").GetString()}" };
        foreach (var item in root.GetProperty("items").EnumerateArray())
        {
            var value = item.TryGetProperty("value_m", out var v) && v.ValueKind == JsonValueKind.Number ? $" {v.GetInt64()} m" : "";
            var detail = item.TryGetProperty("detail", out var d) ? $" — {d.GetString()}" : "";
            var excepted = item.TryGetProperty("excepted", out var x) && x.GetBoolean();
            var state = excepted ? "EXCEPTED" : item.GetProperty("pass").GetBoolean() ? "PASS" : "FAIL";
            lines.Add($"{state} ({item.GetProperty("rule").GetString()}) " +
                      $"{item.GetProperty("item").GetString()}{value}{detail}");
        }
        return string.Join("\n", lines);
    }

    private static string? Read(string file)
    {
        using var stream = typeof(BoundaryFiles).Assembly.GetManifestResourceStream(Prefix + file);
        if (stream is null) return null;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}

public sealed record BoundarySourceFile(
    string Name, string SourceVersion, DateTime ExtractedAt, string Licence, string FilesSha256, string Notes);
