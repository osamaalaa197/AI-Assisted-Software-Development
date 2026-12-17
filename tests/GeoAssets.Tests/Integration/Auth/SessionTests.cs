using System.Net;
using GeoAssets.Api.Data;
using GeoAssets.Api.Shared.Sessions;
using Microsoft.Extensions.DependencyInjection;

namespace GeoAssets.Tests.Integration.Auth;

/// <summary>
/// T-04 part 2 — the server-side session store on <c>user_sessions</c> (ADR-007 v2.2 "Session store details"):
/// TC-005 (part: API — sign-out revokes the session on the server), TC-078 (8 h idle / 12 h absolute on a
/// controlled clock) and the FR-08 edge cases of the spec (deactivated user, security stamp change).
/// </summary>
[Collection(PostGisCollection.Name)]
public class SessionTests(PostGisFixture db)
{
    [Fact]
    public async Task TC005_SignOut_ThenReplayingTheOldCookie_Returns401_BecauseTheSessionIsRevokedOnTheServer()
    {
        using var host = await AuthHost.StartAsync(db);
        var user = await host.CreateUserAsync();
        using var browser = host.Browser();
        await browser.SignInAsync(user);
        await browser.FetchAntiforgeryAsync();
        using var attacker = host.Browser();
        attacker.Cookies.SetCookies(new Uri(AuthHost.Origin), browser.Cookies.GetCookieHeader(new Uri(AuthHost.Origin)).Replace("; ", ","));
        Assert.Equal(HttpStatusCode.OK, (await attacker.GetAsync("/api/auth/me")).StatusCode); // the copy works before sign-out

        Assert.Equal(HttpStatusCode.NoContent, (await browser.SignOutAsync()).StatusCode);
        var replay = await attacker.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, replay.StatusCode);
        Assert.Equal(1L, await Db.ScalarAsync<long>(host.ConnectionString,
            $"SELECT count(*) FROM user_sessions WHERE user_id = {user.Id} AND revoked_at IS NOT NULL"));
    }

    [Fact]
    public async Task TC005_SignIn_StoresOneSessionRow_WithTheProtectedTicket_AndA12HourLimit()
    {
        using var host = await AuthHost.StartAsync(db);
        var user = await host.CreateUserAsync();
        using var browser = host.Browser();

        await browser.SignInAsync(user);

        var row = await Db.ScalarAsync<string>(host.ConnectionString,
            "SELECT (expires_at - created_at)::text || '|' || (revoked_at IS NULL)::text || '|' || (length(ticket) > 0)::text " +
            $"FROM user_sessions WHERE user_id = {user.Id}");
        Assert.Equal("12:00:00|true|true", row);
        var ticket = await Db.ScalarAsync<byte[]>(host.ConnectionString, $"SELECT ticket FROM user_sessions WHERE user_id = {user.Id}");
        Assert.DoesNotContain(user.Username, System.Text.Encoding.UTF8.GetString(ticket)); // protected, not plain
    }

    [Fact]
    public async Task TC078_IdleFor8HoursAnd1Minute_Returns401()
    {
        using var host = await AuthHost.StartAsync(db);
        var user = await host.CreateUserAsync();
        using var browser = host.Browser();
        await browser.SignInAsync(user);

        host.Clock.Advance(TimeSpan.FromHours(8) + TimeSpan.FromMinutes(1));

        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task TC078_IdleFor7Hours59Minutes_IsStillSignedIn()
    {
        using var host = await AuthHost.StartAsync(db);
        var user = await host.CreateUserAsync();
        using var browser = host.Browser();
        await browser.SignInAsync(user);

        host.Clock.Advance(TimeSpan.FromHours(7) + TimeSpan.FromMinutes(59));

        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task TC078_ActiveEvery30Minutes_IsSignedInAt7h59And11h59_AndSignedOutAfter12Hours()
    {
        using var host = await AuthHost.StartAsync(db);
        var user = await host.CreateUserAsync();
        using var browser = host.Browser();
        await browser.SignInAsync(user);
        var elapsed = TimeSpan.Zero;

        async Task<HttpStatusCode> AtAsync(TimeSpan at)
        {
            while (elapsed + TimeSpan.FromMinutes(30) < at)
            {
                host.Clock.Advance(TimeSpan.FromMinutes(30));
                elapsed += TimeSpan.FromMinutes(30);
                Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/api/auth/me")).StatusCode);
            }
            host.Clock.Advance(at - elapsed);
            elapsed = at;
            return (await browser.GetAsync("/api/auth/me")).StatusCode;
        }

        Assert.Equal(HttpStatusCode.OK, await AtAsync(TimeSpan.FromHours(7) + TimeSpan.FromMinutes(59)));
        Assert.Equal(HttpStatusCode.OK, await AtAsync(TimeSpan.FromHours(11) + TimeSpan.FromMinutes(59)));
        Assert.Equal(HttpStatusCode.Unauthorized, await AtAsync(TimeSpan.FromHours(12) + TimeSpan.FromMinutes(1)));
    }

    [Fact]
    public async Task TC078_LastSeenIsWrittenAtMostOncePerMinute()
    {
        using var host = await AuthHost.StartAsync(db);
        var user = await host.CreateUserAsync();
        using var browser = host.Browser();
        await browser.SignInAsync(user);
        var sql = $"SELECT last_seen_at::text FROM user_sessions WHERE user_id = {user.Id}";
        var atSignIn = await Db.ScalarAsync<string>(host.ConnectionString, sql);

        host.Clock.Advance(TimeSpan.FromSeconds(30));
        await browser.GetAsync("/api/auth/me");
        var after30s = await Db.ScalarAsync<string>(host.ConnectionString, sql);
        host.Clock.Advance(TimeSpan.FromSeconds(31));
        await browser.GetAsync("/api/auth/me");
        var after61s = await Db.ScalarAsync<string>(host.ConnectionString, sql);

        Assert.Equal(atSignIn, after30s);
        Assert.NotEqual(atSignIn, after61s);
    }

    [Fact]
    public async Task TC005_DeactivatedUser_SessionFailsOnTheNextRequest()
    {
        using var host = await AuthHost.StartAsync(db);
        var user = await host.CreateUserAsync();
        using var browser = host.Browser();
        await browser.SignInAsync(user);

        await host.ExecuteAsync($"UPDATE users SET is_active = false WHERE id = {user.Id}");

        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task TC005_SecurityStampChange_SessionFailsOnTheNextRequest()
    {
        using var host = await AuthHost.StartAsync(db);
        var user = await host.CreateUserAsync();
        using var browser = host.Browser();
        await browser.SignInAsync(user);

        await host.ExecuteAsync($"UPDATE users SET security_stamp = gen_random_uuid() WHERE id = {user.Id}");

        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task TC005_SessionRevocation_RevokesEverySessionOfTheUser_AndRenewsTheStamp()
    {
        using var host = await AuthHost.StartAsync(db);
        var user = await host.CreateUserAsync();
        var other = await host.CreateUserAsync();
        using var phone = host.Browser();
        using var laptop = host.Browser();
        using var otherBrowser = host.Browser();
        await phone.SignInAsync(user);
        await laptop.SignInAsync(user);
        await otherBrowser.SignInAsync(other);
        var stampBefore = await Db.ScalarAsync<Guid>(host.ConnectionString, $"SELECT security_stamp FROM users WHERE id = {user.Id}");

        using (var scope = host.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await SessionRevocation.RevokeAllAsync(context, user.Id, host.Clock.GetUtcNow().UtcDateTime, CancellationToken.None);
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await phone.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await laptop.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await otherBrowser.GetAsync("/api/auth/me")).StatusCode);
        Assert.NotEqual(stampBefore, await Db.ScalarAsync<Guid>(host.ConnectionString, $"SELECT security_stamp FROM users WHERE id = {user.Id}"));
        Assert.Equal(0L, await Db.ScalarAsync<long>(host.ConnectionString,
            $"SELECT count(*) FROM user_sessions WHERE user_id = {user.Id} AND revoked_at IS NULL"));
    }

    [Fact]
    public async Task TC005_SignInAgain_AfterRevocation_Works()
    {
        using var host = await AuthHost.StartAsync(db);
        var user = await host.CreateUserAsync();
        using var browser = host.Browser();
        await browser.SignInAsync(user);
        await host.ExecuteAsync($"UPDATE users SET security_stamp = gen_random_uuid() WHERE id = {user.Id}");
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/auth/me")).StatusCode);

        await browser.SignInAsync(user);

        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/api/auth/me")).StatusCode);
    }
}
