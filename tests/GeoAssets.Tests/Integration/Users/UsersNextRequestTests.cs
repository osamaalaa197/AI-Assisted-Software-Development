using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GeoAssets.Api.Shared.Domain;
using GeoAssets.Tests.Integration.Auth;

namespace GeoAssets.Tests.Integration.Users;

/// <summary>
/// T-07 part 2 — FR-08 through the users endpoints (T-07 Q8: integration tests, as test-cases lists them):
/// TC-018 (deactivated user → 401 on the next request) and TC-019 (Admin changed to Viewer → 401, then Viewer rights).
/// </summary>
[Collection(PostGisCollection.Name)]
public class UsersNextRequestTests(PostGisFixture db)
{
    [Fact]
    public async Task TC018_UserSignedIn_AdminDeactivatesThem_TheirNextRequestIs401()
    {
        using var host = await AuthHost.StartAsync(db);
        var admin = await host.CreateUserAsync(UserRoles.Admin);
        var x = await host.CreateUserAsync(UserRoles.Viewer);
        using var adminBrowser = host.Browser();
        using var xBrowser = host.Browser();
        await adminBrowser.SignInAsync(admin);
        await xBrowser.SignInAsync(x);
        Assert.Equal(HttpStatusCode.OK, (await xBrowser.GetAsync("/api/auth/me")).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await adminBrowser.PostJsonAsync($"/api/users/{x.Id}/deactivate", new { })).StatusCode);
        var next = await xBrowser.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, next.StatusCode);
        Assert.Equal("UNAUTHENTICATED", (await next.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
        Assert.Equal(0L, await Db.ScalarAsync<long>(host.ConnectionString,
            $"SELECT count(*) FROM user_sessions WHERE user_id = {x.Id} AND revoked_at IS NULL"));
    }

    [Fact]
    public async Task TC019_AdminChangedToViewer_TheirNextRequestIs401_AfterSigningInAgainAWriteIs403()
    {
        using var host = await AuthHost.StartAsync(db);
        var admin = await host.CreateUserAsync(UserRoles.Admin);
        var x = await host.CreateUserAsync(UserRoles.Admin);
        using var adminBrowser = host.Browser();
        using var xBrowser = host.Browser();
        await adminBrowser.SignInAsync(admin);
        await xBrowser.SignInAsync(x);
        Assert.Equal(HttpStatusCode.OK, (await xBrowser.GetAsync("/api/users")).StatusCode); // Admin rights before

        var demote = await UsersApiTests.PutJsonAsync(adminBrowser, $"/api/users/{x.Id}",
            new { fullName = "Full " + x.Username, username = x.Username, role = "VIEWER" });
        var next = await xBrowser.GetAsync("/api/users");
        await xBrowser.SignInAsync(x);
        await xBrowser.FetchAntiforgeryAsync();
        var me = await (await xBrowser.GetAsync("/api/auth/me")).Content.ReadFromJsonAsync<JsonElement>();
        var write = await xBrowser.PostJsonAsync("/api/users",
            new { fullName = "Nope", username = "n" + Guid.NewGuid().ToString("N")[..10], role = "VIEWER", password = "12345678" });

        Assert.Equal(HttpStatusCode.OK, demote.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, next.StatusCode);
        Assert.Equal("VIEWER", me.GetProperty("role").GetString());
        Assert.Equal(HttpStatusCode.Forbidden, write.StatusCode);
        Assert.Equal("FORBIDDEN", (await write.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
    }
}
