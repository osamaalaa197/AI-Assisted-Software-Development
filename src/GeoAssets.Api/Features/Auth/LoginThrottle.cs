using System.Net;
using GeoAssets.Api.Data;
using GeoAssets.Api.Shared.Domain;
using Microsoft.EntityFrameworkCore;

namespace GeoAssets.Api.Features.Auth;

/// <summary>
/// Sign-in failure counter of data-model §login_failures (ADR-007 v2.2, TC-009): per username (citext, so letter
/// case cannot bypass it) and client IP, sliding 15 minutes, 5 failures → 429 for that pair. A success clears the pair;
/// refused requests are not counted; rows older than the window are deleted by the request that counts (no job).
/// </summary>
public sealed class LoginThrottle(AppDbContext db, TimeProvider clock)
{
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(15);
    public const int MaxFailures = 5;

    /// <summary>Time until the pair may try again, or null when it is not blocked.</summary>
    public async Task<TimeSpan?> BlockedForAsync(string username, IPAddress clientIp, CancellationToken cancel)
    {
        var now = Now();
        var since = now - Window;
        await db.LoginFailures.Where(f => f.FailedAt <= since).ExecuteDeleteAsync(cancel);
        var failures = await db.LoginFailures
            .Where(f => f.UsernameNorm == username && f.ClientIp == clientIp)
            .OrderByDescending(f => f.FailedAt)
            .Select(f => f.FailedAt)
            .Take(MaxFailures)
            .ToListAsync(cancel);
        // Free again when the oldest of the last five leaves the window.
        return failures.Count < MaxFailures ? null : failures[^1] + Window - now;
    }

    public async Task RecordFailureAsync(string username, IPAddress clientIp, CancellationToken cancel)
    {
        db.LoginFailures.Add(new LoginFailure { UsernameNorm = username, ClientIp = clientIp, FailedAt = Now() });
        await db.SaveChangesAsync(cancel);
    }

    public Task ClearAsync(string username, IPAddress clientIp, CancellationToken cancel) =>
        db.LoginFailures.Where(f => f.UsernameNorm == username && f.ClientIp == clientIp).ExecuteDeleteAsync(cancel);

    private DateTime Now() => clock.GetUtcNow().UtcDateTime;
}
