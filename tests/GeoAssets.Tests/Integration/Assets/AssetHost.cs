using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using GeoAssets.Api.Shared.Domain;
using GeoAssets.Tests.Integration.Auth;
using GeoAssets.Tests.Integration.Categories;

namespace GeoAssets.Tests.Integration.Assets;

/// <summary>Helpers for the asset API tests: a signed-in browser, multipart forms, JSON DTOs and problem helpers.</summary>
public static class AssetHost
{
    public const double RiyadhLat = 24.7136;
    public const double RiyadhLng = 46.6753;
    public const double JeddahLat = 21.4858;
    public const double JeddahLng = 39.1925;

    public sealed record CategoryRefDto(int Id, string NameAr, string NameEn);

    public sealed record AssetDto(
        long Id, string AssetNumber, string Name, CategoryRefDto Category, string Status,
        double Lat, double Lng, string? Notes, DateTime RegisteredAt, DateTime UpdatedAt,
        bool HasPhoto, uint Version);

    public sealed record NearbyDto(bool InsideKsa, List<JsonElement> Nearby);

    public static async Task<TestBrowser> SignedInAsync(AuthHost host, string role = UserRoles.Admin)
    {
        var user = await host.CreateUserAsync(role);
        var browser = host.Browser();
        await browser.SignInAsync(user);
        return browser;
    }

    public static async Task<CategoryHost.CategoryDto> CreateCategoryAsync(TestBrowser admin) =>
        await CategoryHost.CreateAsync(admin);

    public static string Unique(string prefix) => $"{prefix} {Guid.NewGuid().ToString("N")[..10]}";

    /// <summary>
    /// A multipart form as the SPA sends it. Null values are omitted (so a test can leave a field out); an empty
    /// string is sent as an empty field.
    /// </summary>
    public static MultipartFormDataContent Form(
        string? name = null,
        string? categoryId = null,
        string? status = null,
        string? lat = null,
        string? lng = null,
        string? notes = null,
        string? version = null,
        string? removePhoto = null,
        byte[]? photo = null,
        string photoFileName = "photo.jpg",
        string photoContentType = "image/jpeg",
        IEnumerable<KeyValuePair<string, string>>? extra = null)
    {
        var form = new MultipartFormDataContent();
        Add(form, "name", name);
        Add(form, "categoryId", categoryId);
        Add(form, "status", status);
        Add(form, "lat", lat);
        Add(form, "lng", lng);
        Add(form, "notes", notes);
        Add(form, "version", version);
        Add(form, "removePhoto", removePhoto);
        foreach (var (key, value) in extra ?? []) Add(form, key, value);
        if (photo is not null)
        {
            var content = new ByteArrayContent(photo);
            content.Headers.ContentType = new MediaTypeHeaderValue(photoContentType);
            form.Add(content, "photo", photoFileName);
        }
        // A zero-part MultipartFormDataContent serialises a section the server cannot parse; the optional notes
        // field keeps an "everything missing" form valid while leaving every required field out.
        if (!form.Any()) Add(form, "notes", "");
        return form;
    }

    private static void Add(MultipartFormDataContent form, string name, string? value)
    {
        if (value is not null) form.Add(new StringContent(value), name);
    }

    public static Task<HttpResponseMessage> PostAsync(TestBrowser browser, HttpContent form) =>
        browser.SendAsync(new HttpRequestMessage(HttpMethod.Post, "/api/assets") { Content = form });

    public static Task<HttpResponseMessage> PutAsync(TestBrowser browser, long id, HttpContent form) =>
        browser.SendAsync(new HttpRequestMessage(HttpMethod.Put, $"/api/assets/{id}") { Content = form });

    public static Task<HttpResponseMessage> GetAssetAsync(TestBrowser browser, long id) =>
        browser.GetAsync($"/api/assets/{id}");

    public static async Task<AssetDto> GetAsync(TestBrowser browser, long id)
    {
        var response = await GetAssetAsync(browser, id);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AssetDto>())!;
    }

    public static async Task<AssetDto> CreateAsync(TestBrowser admin, int categoryId, string? name = null,
        double lat = RiyadhLat, double lng = RiyadhLng, string? notes = null)
    {
        var response = await PostAsync(admin, Form(
            name: name ?? Unique("Asset"), categoryId: categoryId.ToString(), status: AssetStatuses.Good,
            lat: lat.ToString(System.Globalization.CultureInfo.InvariantCulture),
            lng: lng.ToString(System.Globalization.CultureInfo.InvariantCulture), notes: notes));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AssetDto>())!;
    }

    public static Task<HttpResponseMessage> NearbyAsync(TestBrowser browser, string? lat, string? lng,
        string? categoryId = null, string? excludeId = null)
    {
        var query = new List<string>();
        if (lat is not null) query.Add("lat=" + Uri.EscapeDataString(lat));
        if (lng is not null) query.Add("lng=" + Uri.EscapeDataString(lng));
        if (categoryId is not null) query.Add("categoryId=" + Uri.EscapeDataString(categoryId));
        if (excludeId is not null) query.Add("excludeId=" + Uri.EscapeDataString(excludeId));
        var suffix = query.Count == 0 ? "" : "?" + string.Join("&", query);
        return browser.GetAsync("/api/assets/nearby" + suffix);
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
}
