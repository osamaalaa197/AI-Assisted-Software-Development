using System.Net;
using System.Net.Http.Json;
using GeoAssets.Api.Shared;
using GeoAssets.Api.Shared.Domain;
using GeoAssets.Tests.Integration.Auth;
using Npgsql;

namespace GeoAssets.Tests.Integration.Search;

/// <summary>Helpers for the T-12 search API tests: query strings, DTOs and controlled fixture rows.</summary>
public static class SearchHost
{
    public sealed record AssetListItemDto(
        long Id, string AssetNumber, string Name, int CategoryId, string Status, DateTime RegisteredAt, bool HasPhoto);

    public sealed record SearchResponseDto(List<AssetListItemDto> Items, int Total, int Page);

    /// <summary>Repeated keys, no brackets (AI Lead answer 2026-12-20): <c>categoryIds=1&amp;categoryIds=2</c>.</summary>
    public static string Query(params (string Key, string Value)[] pairs) =>
        string.Join("&", pairs.Select(p => $"{Uri.EscapeDataString(p.Key)}={Uri.EscapeDataString(p.Value)}"));

    public static Task<HttpResponseMessage> GetAsync(TestBrowser browser, string query = "") =>
        browser.GetAsync("/api/assets" + (query.Length == 0 ? "" : "?" + query));

    public static async Task<SearchResponseDto> SearchOkAsync(TestBrowser browser, params (string Key, string Value)[] pairs)
    {
        var response = await GetAsync(browser, Query(pairs));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<SearchResponseDto>())!;
    }

    /// <summary>Inserts an asset with a controlled registration time and the production <c>search_text</c>.</summary>
    public static async Task<(long Id, string AssetNumber)> InsertAssetAsync(
        AuthHost host, int categoryId, string name, string status, DateTime registeredAtUtc, bool archived = false)
    {
        await using var connection = new NpgsqlConnection(host.ConnectionString);
        await connection.OpenAsync();
        await using var insert = new NpgsqlCommand(
            "INSERT INTO assets (name, category_id, status, location, search_text, registered_at, is_archived, archived_at) " +
            "VALUES (@name, @category, @status, ST_SetSRID(ST_MakePoint(46.6753, 24.7136), 4326)::geography, " +
            "@search, @registered, @archived, @archivedAt) RETURNING id, asset_number", connection);
        insert.Parameters.AddWithValue("name", name);
        insert.Parameters.AddWithValue("category", categoryId);
        insert.Parameters.AddWithValue("status", status);
        insert.Parameters.AddWithValue("search", ArabicText.Normalise(name));
        insert.Parameters.AddWithValue("registered", registeredAtUtc);
        insert.Parameters.AddWithValue("archived", archived);
        insert.Parameters.AddWithValue("archivedAt", archived ? registeredAtUtc : DBNull.Value);

        long id;
        string assetNumber;
        await using (var reader = await insert.ExecuteReaderAsync())
        {
            await reader.ReadAsync();
            id = reader.GetInt64(0);
            assetNumber = reader.GetString(1);
        }

        await using var update = new NpgsqlCommand("UPDATE assets SET search_text = @search WHERE id = @id", connection);
        update.Parameters.AddWithValue("search", $"{ArabicText.Normalise(name)} {ArabicText.Normalise(assetNumber)}");
        update.Parameters.AddWithValue("id", id);
        await update.ExecuteNonQueryAsync();
        return (id, assetNumber);
    }

    public static Task SetRegisteredAtAsync(AuthHost host, long id, DateTime registeredAtUtc) =>
        host.ExecuteAsync("UPDATE assets SET registered_at = @at WHERE id = @id", ("at", registeredAtUtc), ("id", id));

    public static Task ArchiveAsync(AuthHost host, long id) =>
        host.ExecuteAsync("UPDATE assets SET is_archived = true, archived_at = now() WHERE id = @id", ("id", id));
}
