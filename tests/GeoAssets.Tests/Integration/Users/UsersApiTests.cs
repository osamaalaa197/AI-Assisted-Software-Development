using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GeoAssets.Api.Features.Users;
using GeoAssets.Api.Shared.Domain;
using GeoAssets.Tests.Integration.Auth;
using Npgsql;

namespace GeoAssets.Tests.Integration.Users;

/// <summary>
/// T-07 part 1 — <c>/api/users</c> on real PostGIS: create (TC-011, TC-012), edit (TC-013), (de)activate (TC-014),
/// set password (TC-015), self rules (TC-016), last active admin incl. the concurrent case (TC-017) and the username
/// format (TC-077 part). Decisions: task-specs T-07 and its build decisions Q1–Q9.
/// </summary>
[Collection(PostGisCollection.Name)]
public class UsersApiTests(PostGisFixture db)
{
    private static string NewUsername() => "n" + Guid.NewGuid().ToString("N")[..12];

    private static async Task<(AuthHost Host, TestBrowser Admin, TestUser AdminUser)> SignedInAdminAsync(PostGisFixture db)
    {
        var host = await AuthHost.StartAsync(db);
        var admin = await host.CreateUserAsync(UserRoles.Admin);
        var browser = host.Browser();
        await browser.SignInAsync(admin);
        return (host, browser, admin);
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<HttpResponseMessage, Task<JsonElement>> Bodies = new();

    /// <summary>The body as JSON, read once per response (the test server's stream can be read only once).</summary>
    private static Task<JsonElement> JsonOf(HttpResponseMessage response) =>
        Bodies.GetValue(response, r => r.Content.ReadFromJsonAsync<JsonElement>());

    private static async Task<string?> FieldError(HttpResponseMessage response, string field) =>
        (await JsonOf(response)).GetProperty("errors").GetProperty(field)[0].GetString();

    private static async Task<string?> Code(HttpResponseMessage response) =>
        (await JsonOf(response)).GetProperty("code").GetString();

    [Fact]
    public async Task TC011_CreateUser_Returns201WithTheUserDto_AndTheUserCanSignIn()
    {
        var (host, admin, _) = await SignedInAdminAsync(db);
        using var _h = host; using var _a = admin;
        var username = NewUsername();

        var response = await admin.PostJsonAsync("/api/users",
            new { fullName = "  نورة القحطاني ", username, role = "VIEWER", password = "12345678" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var user = await JsonOf(response);
        Assert.Equal(["createdAt", "fullName", "id", "isActive", "role", "username"],
            user.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal));
        Assert.Equal("نورة القحطاني", user.GetProperty("fullName").GetString());
        Assert.Equal("VIEWER", user.GetProperty("role").GetString());
        Assert.True(user.GetProperty("isActive").GetBoolean());
        Assert.Equal($"/api/users/{user.GetProperty("id").GetInt32()}", response.Headers.Location?.OriginalString);
        using var newUser = host.Browser();
        Assert.Equal(HttpStatusCode.NoContent, (await newUser.SignInAsync(username, "12345678")).StatusCode);
        Assert.StartsWith("AQAAAA", await Db.ScalarAsync<string>(host.ConnectionString,
            $"SELECT password_hash FROM users WHERE username = '{username}'"));
    }

    [Fact]
    public async Task TC011_PasswordOf7Characters_IsRefusedWithInvalidValue_AndNoUserIsCreated()
    {
        var (host, admin, _) = await SignedInAdminAsync(db);
        using var _h = host; using var _a = admin;
        var username = NewUsername();

        var response = await admin.PostJsonAsync("/api/users", new { fullName = "Seven", username, role = "VIEWER", password = "1234567" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("INVALID_VALUE", await FieldError(response, "password"));
        Assert.False((await JsonOf(response)).TryGetProperty("code", out _)); // Q1: field errors only
        Assert.Equal(0L, await Db.ScalarAsync<long>(host.ConnectionString, $"SELECT count(*) FROM users WHERE username = '{username}'"));
    }

    [Fact]
    public async Task TC011_EveryInvalidField_IsReportedUnderItsName()
    {
        var (host, admin, _) = await SignedInAdminAsync(db);
        using var _h = host; using var _a = admin;

        var response = await admin.PostJsonAsync("/api/users", new { fullName = "", username = "", role = "OWNER", password = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("REQUIRED", await FieldError(response, "fullName"));
        Assert.Equal("REQUIRED", await FieldError(response, "username"));
        Assert.Equal("INVALID_VALUE", await FieldError(response, "role"));
        Assert.Equal("INVALID_VALUE", await FieldError(response, "password"));
    }

    [Theory]
    [InlineData("with space")]
    [InlineData("rtl\u202Eoverride")]
    [InlineData("ab")]
    public async Task TC077_UsernameWithSpacesOrBidiCharacters_IsRefusedWithInvalidValue(string username)
    {
        var (host, admin, _) = await SignedInAdminAsync(db);
        using var _h = host; using var _a = admin;

        var create = await admin.PostJsonAsync("/api/users", new { fullName = "X", username, role = "VIEWER", password = "12345678" });
        var other = await host.CreateUserAsync();
        var edit = await PutJsonAsync(admin, $"/api/users/{other.Id}", new { fullName = "X", username, role = "VIEWER" });

        Assert.Equal(HttpStatusCode.BadRequest, create.StatusCode);
        Assert.Equal("INVALID_VALUE", await FieldError(create, "username"));
        Assert.Equal(HttpStatusCode.BadRequest, edit.StatusCode);
        Assert.Equal("INVALID_VALUE", await FieldError(edit, "username"));
    }

    [Fact]
    public async Task TC012_UsernameThatExistsInAnyLetterCase_IsRefusedWithUsernameTaken_OnCreateAndEdit()
    {
        var (host, admin, _) = await SignedInAdminAsync(db);
        using var _h = host; using var _a = admin;
        var existing = await host.CreateUserAsync(username: "Taken" + Guid.NewGuid().ToString("N")[..8]);
        var other = await host.CreateUserAsync();

        var create = await admin.PostJsonAsync("/api/users",
            new { fullName = "Dup", username = existing.Username.ToUpperInvariant(), role = "VIEWER", password = "12345678" });
        var edit = await PutJsonAsync(admin, $"/api/users/{other.Id}",
            new { fullName = "Dup", username = existing.Username.ToLowerInvariant(), role = "VIEWER" });

        Assert.Equal(HttpStatusCode.Conflict, create.StatusCode);
        Assert.Equal("USERNAME_TAKEN", await Code(create));
        Assert.Equal(HttpStatusCode.Conflict, edit.StatusCode);
        Assert.Equal("USERNAME_TAKEN", await Code(edit));
        Assert.Equal(other.Username, await Db.ScalarAsync<string>(host.ConnectionString, $"SELECT username::text FROM users WHERE id = {other.Id}"));
    }

    [Fact]
    public async Task TC013_EditNameUsernameAndRole_IsSaved_AndShownInTheList()
    {
        var (host, admin, _) = await SignedInAdminAsync(db);
        using var _h = host; using var _a = admin;
        var user = await host.CreateUserAsync(UserRoles.Viewer);
        var renamed = NewUsername();

        var response = await PutJsonAsync(admin, $"/api/users/{user.Id}", new { fullName = "Omar Saleh", username = renamed, role = "ADMIN" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await JsonOf(response);
        Assert.Equal("Omar Saleh", body.GetProperty("fullName").GetString());
        Assert.Equal(renamed, body.GetProperty("username").GetString());
        Assert.Equal("ADMIN", body.GetProperty("role").GetString());
        var list = await JsonOf(await admin.GetAsync("/api/users"));
        var row = list.EnumerateArray().Single(u => u.GetProperty("id").GetInt32() == user.Id);
        Assert.Equal("Omar Saleh|" + renamed + "|ADMIN|True",
            $"{row.GetProperty("fullName")}|{row.GetProperty("username")}|{row.GetProperty("role")}|{row.GetProperty("isActive")}");
    }

    [Fact]
    public async Task TC013_List_ReturnsEveryUser_OldestFirst_WithTheUserDtoOnly()
    {
        var (host, admin, adminUser) = await SignedInAdminAsync(db);
        using var _h = host; using var _a = admin;
        var inactive = await host.CreateUserAsync(active: false);

        var list = (await JsonOf(await admin.GetAsync("/api/users"))).EnumerateArray().ToList();

        var ids = list.Select(u => u.GetProperty("id").GetInt32()).ToList();
        Assert.Equal(ids.Order(), ids);
        Assert.Contains(inactive.Id, ids);
        Assert.Contains(adminUser.Id, ids);
        Assert.All(list, u => Assert.Equal(["createdAt", "fullName", "id", "isActive", "role", "username"],
            u.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal)));
    }

    [Fact]
    public async Task TC013_ChangingOnlyNameAndUsername_KeepsTheUsersSessions()
    {
        var (host, admin, _) = await SignedInAdminAsync(db);
        using var _h = host; using var _a = admin;
        var user = await host.CreateUserAsync(UserRoles.Viewer);
        using var userBrowser = host.Browser();
        await userBrowser.SignInAsync(user);

        await PutJsonAsync(admin, $"/api/users/{user.Id}", new { fullName = "Renamed", username = NewUsername(), role = "VIEWER" });

        Assert.Equal(HttpStatusCode.OK, (await userBrowser.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task TC013_UnknownUser_Returns404()
    {
        var (host, admin, _) = await SignedInAdminAsync(db);
        using var _h = host; using var _a = admin;

        Assert.Equal(HttpStatusCode.NotFound, (await PutJsonAsync(admin, "/api/users/2147483647", new { fullName = "X", username = NewUsername(), role = "VIEWER" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostJsonAsync("/api/users/2147483647/deactivate", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostJsonAsync("/api/users/2147483647/activate", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await PutJsonAsync(admin, "/api/users/2147483647/password", new { password = "12345678" })).StatusCode);
    }

    [Fact]
    public async Task TC014_DeactivateThenReactivate_SignInIsBlockedThenAllowed()
    {
        var (host, admin, _) = await SignedInAdminAsync(db);
        using var _h = host; using var _a = admin;
        var user = await host.CreateUserAsync();
        using var userBrowser = host.Browser(clientIp: "203.0.113.14");

        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostJsonAsync($"/api/users/{user.Id}/deactivate", new { })).StatusCode);
        var blocked = await userBrowser.SignInAsync(user.Username, user.Password);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostJsonAsync($"/api/users/{user.Id}/activate", new { })).StatusCode);
        var allowed = await userBrowser.SignInAsync(user.Username, user.Password);

        Assert.Equal(HttpStatusCode.BadRequest, blocked.StatusCode);
        Assert.Equal("INVALID_CREDENTIALS", await Code(blocked));
        Assert.Equal(HttpStatusCode.NoContent, allowed.StatusCode);
    }

    [Fact]
    public async Task TC014_NoDeleteEndpointExists_AndTheRowStays()
    {
        var (host, admin, _) = await SignedInAdminAsync(db);
        using var _h = host; using var _a = admin;
        var user = await host.CreateUserAsync();

        var response = await admin.SendAsync(new HttpRequestMessage(HttpMethod.Delete, $"/api/users/{user.Id}"));

        Assert.False(response.IsSuccessStatusCode);
        Assert.DoesNotContain(AuthorizationTests.MappedEndpoints(host).Keys, k => k.StartsWith("DELETE /api/users", StringComparison.Ordinal));
        Assert.Equal(1L, await Db.ScalarAsync<long>(host.ConnectionString, $"SELECT count(*) FROM users WHERE id = {user.Id}"));
    }

    [Fact]
    public async Task TC014_DeactivatingAnInactiveUser_OrActivatingAnActiveOne_Is204_AndChangesNothing()
    {
        var (host, admin, _) = await SignedInAdminAsync(db);
        using var _h = host; using var _a = admin;
        var active = await host.CreateUserAsync();
        var inactive = await host.CreateUserAsync(active: false);
        using var activeBrowser = host.Browser();
        await activeBrowser.SignInAsync(active);
        var stampSql = $"SELECT security_stamp FROM users WHERE id = {inactive.Id}";
        var stamp = await Db.ScalarAsync<Guid>(host.ConnectionString, stampSql);

        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostJsonAsync($"/api/users/{active.Id}/activate", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostJsonAsync($"/api/users/{inactive.Id}/deactivate", new { })).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await activeBrowser.GetAsync("/api/auth/me")).StatusCode); // Q6: no revocation
        Assert.Equal(stamp, await Db.ScalarAsync<Guid>(host.ConnectionString, stampSql));
    }

    [Fact]
    public async Task TC015_SetPassword_OldFails_NewWorks_AndEveryExistingSessionGets401()
    {
        var (host, admin, _) = await SignedInAdminAsync(db);
        using var _h = host; using var _a = admin;
        var user = await host.CreateUserAsync();
        using var phone = host.Browser(clientIp: "203.0.113.15");
        using var laptop = host.Browser(clientIp: "203.0.113.15");
        await phone.SignInAsync(user);
        await laptop.SignInAsync(user);

        var set = await PutJsonAsync(admin, $"/api/users/{user.Id}/password", new { password = "new-password-1" });

        Assert.Equal(HttpStatusCode.NoContent, set.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await phone.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await laptop.GetAsync("/api/auth/me")).StatusCode);
        using var again = host.Browser(clientIp: "203.0.113.15");
        Assert.Equal(HttpStatusCode.BadRequest, (await again.SignInAsync(user.Username, user.Password)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await again.SignInAsync(user.Username, "new-password-1")).StatusCode);
    }

    [Fact]
    public async Task TC015_PasswordOf7Or129Characters_IsRefusedWithInvalidValue_AndThePasswordIsUnchanged()
    {
        var (host, admin, _) = await SignedInAdminAsync(db);
        using var _h = host; using var _a = admin;
        var user = await host.CreateUserAsync();
        var hashSql = $"SELECT password_hash FROM users WHERE id = {user.Id}";
        var hash = await Db.ScalarAsync<string>(host.ConnectionString, hashSql);

        var short7 = await PutJsonAsync(admin, $"/api/users/{user.Id}/password", new { password = "1234567" });
        var long129 = await PutJsonAsync(admin, $"/api/users/{user.Id}/password", new { password = new string('x', 129) });

        Assert.Equal("INVALID_VALUE", await FieldError(short7, "password"));
        Assert.Equal("INVALID_VALUE", await FieldError(long129, "password"));
        Assert.Equal(hash, await Db.ScalarAsync<string>(host.ConnectionString, hashSql));
    }

    [Fact]
    public async Task TC015_AdminSettingTheirOwnPassword_EndsTheirOwnSessions()
    {
        var (host, admin, adminUser) = await SignedInAdminAsync(db);
        using var _h = host; using var _a = admin;

        Assert.Equal(HttpStatusCode.NoContent, (await PutJsonAsync(admin, $"/api/users/{adminUser.Id}/password", new { password = "my-new-pass" })).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await admin.GetAsync("/api/auth/me")).StatusCode); // Q6
    }

    [Fact]
    public async Task TC016_AdminEditingTheirOwnRow_RoleChangeAndDeactivate_AreRefused_NameChangeIsSaved()
    {
        var (host, admin, adminUser) = await SignedInAdminAsync(db);
        using var _h = host; using var _a = admin;

        var roleChange = await PutJsonAsync(admin, $"/api/users/{adminUser.Id}", new { fullName = "Me", username = adminUser.Username, role = "VIEWER" });
        var deactivate = await admin.PostJsonAsync($"/api/users/{adminUser.Id}/deactivate", new { });
        var rename = await PutJsonAsync(admin, $"/api/users/{adminUser.Id}", new { fullName = "Me Renamed", username = adminUser.Username, role = "ADMIN" });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, roleChange.StatusCode);
        Assert.Equal("SELF_ROLE_CHANGE", await Code(roleChange));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, deactivate.StatusCode);
        Assert.Equal("SELF_DEACTIVATE", await Code(deactivate));
        Assert.Equal(HttpStatusCode.OK, rename.StatusCode);
        Assert.Equal("ADMIN|true", await Db.ScalarAsync<string>(host.ConnectionString,
            $"SELECT role || '|' || is_active FROM users WHERE id = {adminUser.Id}"));
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task TC017_TwoAdminsDeactivatingEachOtherConcurrently_ExactlyOneSucceeds_AndOneActiveAdminRemains()
    {
        using var host = await AuthHost.StartFreshAsync(db);
        var a = await host.CreateUserAsync(UserRoles.Admin);
        var b = await host.CreateUserAsync(UserRoles.Admin);
        await host.ExecuteAsync("UPDATE users SET is_active = false WHERE username = 'admin'"); // only A and B are active admins
        using var browserA = host.Browser();
        using var browserB = host.Browser();
        await browserA.SignInAsync(a);
        await browserB.SignInAsync(b);
        await browserA.FetchAntiforgeryAsync();
        await browserB.FetchAntiforgeryAsync();

        // Hold the users lock so both requests pass sign-in and authorisation and then wait on the same lock.
        await using var holder = new NpgsqlConnection(host.ConnectionString);
        await holder.OpenAsync();
        await using var tx = await holder.BeginTransactionAsync();
        await using (var take = new NpgsqlCommand($"SELECT pg_advisory_xact_lock({UsersLock.Key})", holder, tx)) await take.ExecuteNonQueryAsync();
        var aDeactivatesB = browserA.PostJsonAsync($"/api/users/{b.Id}/deactivate", new { });
        var bDeactivatesA = browserB.PostJsonAsync($"/api/users/{a.Id}/deactivate", new { });
        await WaitForLockWaitersAsync(host.ConnectionString, 2);
        await tx.CommitAsync();
        var results = await Task.WhenAll(aDeactivatesB, bDeactivatesA);

        Assert.Single(results, r => r.StatusCode == HttpStatusCode.NoContent);
        var refused = Assert.Single(results, r => r.StatusCode != HttpStatusCode.NoContent);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, refused.StatusCode);
        Assert.Equal("LAST_ACTIVE_ADMIN", await Code(refused));
        Assert.Equal(1L, await Db.ScalarAsync<long>(host.ConnectionString, "SELECT count(*) FROM users WHERE role = 'ADMIN' AND is_active"));
    }

    [Fact]
    public async Task TC017_DemotingTheOtherAdmin_WhenTheyAreTheOnlyOtherActiveAdmin_IsAllowed_ThenTheActorRemains()
    {
        using var host = await AuthHost.StartFreshAsync(db);
        var a = await host.CreateUserAsync(UserRoles.Admin);
        using var browserA = host.Browser();
        await browserA.SignInAsync(a);
        var seeded = await Db.ScalarAsync<int>(host.ConnectionString, "SELECT id FROM users WHERE username = 'admin'");

        var demote = await PutJsonAsync(browserA, $"/api/users/{seeded}", new { fullName = "admin", username = "admin", role = "VIEWER" });

        Assert.Equal(HttpStatusCode.OK, demote.StatusCode);
        Assert.Equal(1L, await Db.ScalarAsync<long>(host.ConnectionString, "SELECT count(*) FROM users WHERE role = 'ADMIN' AND is_active"));
    }

    [Fact]
    public async Task TC017_ConcurrentDemotionAndDeactivation_OfTheTwoLastAdmins_LeaveOneActiveAdmin()
    {
        using var host = await AuthHost.StartFreshAsync(db);
        var a = await host.CreateUserAsync(UserRoles.Admin);
        var b = await host.CreateUserAsync(UserRoles.Admin);
        await host.ExecuteAsync("UPDATE users SET is_active = false WHERE username = 'admin'");
        using var browserA = host.Browser();
        using var browserB = host.Browser();
        await browserA.SignInAsync(a);
        await browserB.SignInAsync(b);
        await browserA.FetchAntiforgeryAsync();
        await browserB.FetchAntiforgeryAsync();

        await using var holder = new NpgsqlConnection(host.ConnectionString);
        await holder.OpenAsync();
        await using var tx = await holder.BeginTransactionAsync();
        await using (var take = new NpgsqlCommand($"SELECT pg_advisory_xact_lock({UsersLock.Key})", holder, tx)) await take.ExecuteNonQueryAsync();
        var aDemotesB = PutJsonAsync(browserA, $"/api/users/{b.Id}", new { fullName = "B", username = b.Username, role = "VIEWER" });
        var bDeactivatesA = browserB.PostJsonAsync($"/api/users/{a.Id}/deactivate", new { });
        await WaitForLockWaitersAsync(host.ConnectionString, 2);
        await tx.CommitAsync();
        var results = await Task.WhenAll(aDemotesB, bDeactivatesA);

        var refused = Assert.Single(results, r => !r.IsSuccessStatusCode);
        Assert.Equal("LAST_ACTIVE_ADMIN", await Code(refused));
        Assert.Equal(1L, await Db.ScalarAsync<long>(host.ConnectionString, "SELECT count(*) FROM users WHERE role = 'ADMIN' AND is_active"));
    }

    private static async Task WaitForLockWaitersAsync(string connectionString, int waiters)
    {
        for (var i = 0; i < 200; i++)
        {
            var waiting = await Db.ScalarAsync<long>(connectionString,
                "SELECT count(*) FROM pg_locks WHERE locktype = 'advisory' AND NOT granted");
            if (waiting >= waiters) return;
            await Task.Delay(50);
        }
        throw new TimeoutException("the requests never waited on the users lock");
    }

    internal static Task<HttpResponseMessage> PutJsonAsync(TestBrowser browser, string path, object body) =>
        browser.SendAsync(new HttpRequestMessage(HttpMethod.Put, path) { Content = JsonContent.Create(body) });
}
