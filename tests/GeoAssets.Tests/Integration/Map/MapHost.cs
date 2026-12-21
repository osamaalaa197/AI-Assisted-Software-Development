using System.Net;
using System.Text.Json;
using GeoAssets.Tests.Integration.Auth;
using Npgsql;

namespace GeoAssets.Tests.Integration.Map;

/// <summary>Helpers for the T-13 map-points API tests: request URLs, the five-field tuple and its parser.</summary>
public static class MapHost
{
    public sealed record PointDto(long Id, double Lat, double Lng, string Status, int CategoryId);

    /// <summary>Repeated keys, no brackets, exactly like the list filters (T-12).</summary>
    public static string Query(params (string Key, string Value)[] pairs) =>
        string.Join("&", pairs.Select(p => $"{Uri.EscapeDataString(p.Key)}={Uri.EscapeDataString(p.Value)}"));

    public static Task<HttpResponseMessage> GetAsync(TestBrowser browser, string query = "") =>
        browser.GetAsync("/api/assets/points" + (query.Length == 0 ? "" : "?" + query));

    public static async Task<List<PointDto>> PointsOkAsync(TestBrowser browser, params (string Key, string Value)[] pairs)
    {
        var response = await GetAsync(browser, Query(pairs));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return Parse(await response.Content.ReadAsStringAsync());
    }

    /// <summary>Every row must be the five-element tuple of api-contract v1.6 ([id, lat, lng, status, categoryId]).</summary>
    public static List<PointDto> Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        Assert.Equal(JsonValueKind.Array, document.RootElement.ValueKind);
        var points = new List<PointDto>();
        foreach (var row in document.RootElement.EnumerateArray())
        {
            Assert.Equal(JsonValueKind.Array, row.ValueKind);
            Assert.Equal(5, row.GetArrayLength());
            points.Add(new PointDto(
                row[0].GetInt64(), row[1].GetDouble(), row[2].GetDouble(), row[3].GetString()!, row[4].GetInt32()));
        }
        return points;
    }

    public static Task SetLocationAsync(AuthHost host, long id, double lat, double lng) =>
        host.ExecuteAsync(
            "UPDATE assets SET location = ST_SetSRID(ST_MakePoint(@lng, @lat), 4326)::geography WHERE id = @id",
            ("lat", lat), ("lng", lng), ("id", id));

    /// <summary>Reads a stored coordinate (never rounded on input or storage, api-contract §Conventions).</summary>
    public static async Task<double> StoredOrdinateAsync(AuthHost host, long id, char axis)
    {
        var function = axis == 'x' ? "ST_X" : "ST_Y";
        await using var connection = new NpgsqlConnection(host.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"SELECT {function}(location::geometry) FROM assets WHERE id = @id", connection);
        command.Parameters.AddWithValue("id", id);
        return (double)(await command.ExecuteScalarAsync())!;
    }
}
