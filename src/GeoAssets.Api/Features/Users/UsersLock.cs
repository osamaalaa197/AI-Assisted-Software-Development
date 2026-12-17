using GeoAssets.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace GeoAssets.Api.Features.Users;

/// <summary>
/// The application lock of ADR-007 RV-SEC-04 (task-specs T-07, Q7): every user change runs in one transaction that
/// first takes <c>pg_advisory_xact_lock</c> on one fixed key, then re-reads the user and counts active admins, so two
/// admins changing each other at the same time are serialised (TC-017). The only provider-specific query of the
/// feature (ADR-013 v3.0): another database replaces only this method. Released at commit or rollback.
/// </summary>
public static class UsersLock
{
    /// <summary>Fixed key of the users lock ("GAUSERS" in ASCII).</summary>
    public const long Key = 0x47_41_55_53_45_52_53;

    public static Task TakeAsync(AppDbContext db, CancellationToken cancel) =>
        db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({Key})", cancel);
}
