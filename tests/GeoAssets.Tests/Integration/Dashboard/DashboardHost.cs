using System.Net;
using System.Net.Http.Json;
using GeoAssets.Tests.Integration.Auth;

namespace GeoAssets.Tests.Integration.Dashboard;

/// <summary>Helpers for the T-14 dashboard tests: the response DTO and a checked GET.</summary>
public static class DashboardHost
{
    public sealed record CategoryCountDto(int Id, string NameAr, string NameEn, int Count);

    public sealed record DashboardDto(int Total, Dictionary<string, int> ByStatus, List<CategoryCountDto> ByCategory);

    public static async Task<DashboardDto> GetOkAsync(TestBrowser browser)
    {
        var response = await browser.GetAsync("/api/dashboard");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<DashboardDto>())!;
    }
}
