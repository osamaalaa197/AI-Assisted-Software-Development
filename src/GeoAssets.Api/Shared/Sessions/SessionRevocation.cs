using GeoAssets.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace GeoAssets.Api.Shared.Sessions;

/// <summary>
/// FR-08 / ADR-007 RV-SEC-05: a role change, (de)activation or password set gives the user a new security stamp and
/// revokes all of the user's sessions, so the next request is refused. In <c>Shared/</c> so Users (T-07) can use it
/// without referencing the Auth feature (T-04 Q6, D-46). Runs in the caller's transaction when there is one.
/// </summary>
public static class SessionRevocation
{
    public static async Task RevokeAllAsync(AppDbContext db, int userId, DateTime nowUtc, CancellationToken cancel)
    {
        var own = db.Database.CurrentTransaction is null ? await db.Database.BeginTransactionAsync(cancel) : null;
        await using (own)
        {
            var stamp = Guid.NewGuid();
            await db.Users.Where(u => u.Id == userId)
                .ExecuteUpdateAsync(s => s.SetProperty(u => u.SecurityStamp, stamp), cancel);
            await db.UserSessions.Where(s => s.UserId == userId && s.RevokedAt == null)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.RevokedAt, nowUtc), cancel);
            if (own is not null) await own.CommitAsync(cancel);
        }
    }
}
