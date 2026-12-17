using System.Security.Claims;
using System.Security.Cryptography;
using GeoAssets.Api.Data;
using GeoAssets.Api.Shared.Domain;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GeoAssets.Api.Features.Auth;

/// <summary>
/// Cookie-authentication session store on table <c>user_sessions</c> (ADR-007 v2.2 "Session store details",
/// RV-SEC-32/34). The cookie carries only the session id; the serialised ticket is stored protected with Data
/// Protection. Every request reads the row and the user (never cached, FR-08) and refuses the session when it is
/// revoked, past its absolute limit, idle too long, the user is inactive or the security stamp changed.
/// </summary>
public sealed class SessionTicketStore(
    IServiceScopeFactory scopes,
    IDataProtectionProvider dataProtection,
    TimeProvider clock,
    IOptions<AuthSettings> settings,
    IOptions<IdentityOptions> identity) : ITicketStore
{
    /// <summary><c>last_seen_at</c> is written at most this often (RV-SEC-34).</summary>
    public static readonly TimeSpan LastSeenWriteInterval = TimeSpan.FromMinutes(1);

    private readonly IDataProtector _protector = dataProtection.CreateProtector("GeoAssets.Auth.SessionTicket");

    public async Task<string> StoreAsync(AuthenticationTicket ticket)
    {
        var now = Now();
        var session = new UserSession
        {
            Id = Guid.NewGuid(),
            UserId = int.Parse(ticket.Principal.FindFirstValue(ClaimTypes.NameIdentifier)!, System.Globalization.CultureInfo.InvariantCulture),
            Ticket = Protect(ticket),
            CreatedAt = now,
            LastSeenAt = now,
            ExpiresAt = now + settings.Value.AbsoluteTimeout,
        };
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.UserSessions.Add(session);
        await db.SaveChangesAsync();
        return session.Id.ToString("N");
    }

    public async Task RenewAsync(string key, AuthenticationTicket ticket)
    {
        if (!TryParse(key, out var id)) return;
        var bytes = Protect(ticket);
        await using var scope = scopes.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().UserSessions
            .Where(s => s.Id == id && s.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Ticket, bytes));
    }

    public async Task<AuthenticationTicket?> RetrieveAsync(string key)
    {
        if (!TryParse(key, out var id)) return null;
        var now = Now();
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var row = await db.UserSessions.AsNoTracking()
            .Where(s => s.Id == id)
            .Join(db.Users, s => s.UserId, u => u.Id, (s, u) => new { Session = s, u.IsActive, u.SecurityStamp })
            .SingleOrDefaultAsync();
        if (row is null || !row.IsActive || !IsLive(row.Session, now)) return null;

        var ticket = Unprotect(row.Session.Ticket);
        var stamp = ticket?.Principal.FindFirstValue(identity.Value.ClaimsIdentity.SecurityStampClaimType);
        if (ticket is null || stamp != row.SecurityStamp.ToString("N")) return null;

        if (now - row.Session.LastSeenAt >= LastSeenWriteInterval)
        {
            await db.UserSessions.Where(s => s.Id == id).ExecuteUpdateAsync(s => s.SetProperty(x => x.LastSeenAt, now));
        }
        return ticket;
    }

    /// <summary>Sign-out: the row is revoked, so a copied cookie is refused afterwards (TC-005).</summary>
    public async Task RemoveAsync(string key)
    {
        if (!TryParse(key, out var id)) return;
        var now = Now();
        await using var scope = scopes.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().UserSessions
            .Where(s => s.Id == id && s.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.RevokedAt, now));
    }

    private bool IsLive(UserSession session, DateTime now) =>
        session.RevokedAt is null &&
        now < session.ExpiresAt &&
        now - session.LastSeenAt <= settings.Value.IdleTimeout;

    private DateTime Now() => clock.GetUtcNow().UtcDateTime;

    private byte[] Protect(AuthenticationTicket ticket) => _protector.Protect(TicketSerializer.Default.Serialize(ticket));

    private AuthenticationTicket? Unprotect(byte[] bytes)
    {
        try
        {
            return TicketSerializer.Default.Deserialize(_protector.Unprotect(bytes));
        }
        catch (CryptographicException)
        {
            return null; // key ring replaced (e.g. restored without the certificate): sign in again
        }
    }

    private static bool TryParse(string key, out Guid id) => Guid.TryParseExact(key, "N", out id);

    /// <summary>Plugs the store into the Identity application cookie.</summary>
    public static void Register(IServiceCollection services)
    {
        services.AddSingleton<SessionTicketStore>();
        services.AddOptions<CookieAuthenticationOptions>(IdentityConstants.ApplicationScheme)
            .Configure<SessionTicketStore>((options, store) => options.SessionStore = store);
    }
}
