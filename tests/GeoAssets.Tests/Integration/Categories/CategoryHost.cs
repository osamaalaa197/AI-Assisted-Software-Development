using System.Net.Http.Json;
using System.Text.Json;
using GeoAssets.Api.Shared.Domain;
using GeoAssets.Tests.Integration.Auth;

namespace GeoAssets.Tests.Integration.Categories;

/// <summary>Helpers for the category tests: a signed-in browser, unique names and direct asset inserts.</summary>
public static class CategoryHost
{
    public sealed record CategoryDto(int Id, string NameAr, string NameEn, int AssetCount);

    public static async Task<TestBrowser> SignedInAsync(AuthHost host, string role = UserRoles.Admin)
    {
        var user = await host.CreateUserAsync(role);
        var browser = host.Browser();
        await browser.SignInAsync(user);
        return browser;
    }

    /// <summary>A name no other test uses (the PostGIS database is shared by the test run).</summary>
    public static string Unique(string prefix) => $"{prefix} {Guid.NewGuid().ToString("N")[..10]}";

    public static Task<HttpResponseMessage> PostAsync(TestBrowser browser, object body) =>
        browser.PostJsonAsync("/api/categories", body);

    public static Task<HttpResponseMessage> PutAsync(TestBrowser browser, int id, object body) =>
        browser.SendAsync(new HttpRequestMessage(HttpMethod.Put, $"/api/categories/{id}") { Content = JsonContent.Create(body) });

    public static Task<HttpResponseMessage> DeleteAsync(TestBrowser browser, int id) =>
        browser.SendAsync(new HttpRequestMessage(HttpMethod.Delete, $"/api/categories/{id}"));

    public static async Task<CategoryDto> CreateAsync(TestBrowser browser, string? ar = null, string? en = null)
    {
        var response = await PostAsync(browser, new { nameAr = ar ?? Unique("تصنيف"), nameEn = en ?? Unique("Category") });
        Assert.Equal(System.Net.HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CategoryDto>())!;
    }

    public static async Task<List<CategoryDto>> ListAsync(TestBrowser browser)
    {
        var response = await browser.GetAsync("/api/categories");
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<List<CategoryDto>>())!;
    }

    public static async Task<JsonElement> ProblemAsync(HttpResponseMessage response)
    {
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    public static string[] FieldCodes(JsonElement problem, string field) =>
        problem.TryGetProperty("errors", out var errors) && errors.TryGetProperty(field, out var codes)
            ? codes.EnumerateArray().Select(c => c.GetString()!).ToArray()
            : [];

    /// <summary>Inserts an asset straight into the table (the assets API comes with T-08); returns its id.</summary>
    public static async Task<long> InsertAssetAsync(AuthHost host, int categoryId, bool archived = false)
    {
        var id = await Db.ScalarAsync<long>(host.ConnectionString,
            "INSERT INTO assets (name, category_id, status, location, search_text, is_archived, archived_at) " +
            $"VALUES ('test asset', {categoryId}, 'GOOD', ST_SetSRID(ST_MakePoint(46.6753, 24.7136), 4326)::geography, " +
            $"'test asset', {(archived ? "true, now()" : "false, null")}) RETURNING id");
        return id;
    }
}
