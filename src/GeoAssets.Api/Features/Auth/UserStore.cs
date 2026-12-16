using GeoAssets.Api.Data;
using GeoAssets.Api.Shared.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GeoAssets.Api.Features.Auth;

/// <summary>
/// The custom Identity user store over table <c>users</c> (ADR-007 v2.2, data-model §users): only
/// <see cref="IUserStore{TUser}"/>, <see cref="IUserPasswordStore{TUser}"/> and <see cref="IUserSecurityStampStore{TUser}"/>,
/// so Identity has no e-mail, phone, claims, lockout, external-login or 2FA data. The security stamp is the
/// <c>uuid</c> column exposed as <c>Guid.ToString("N")</c>.
/// </summary>
public sealed class UserStore(AppDbContext db) :
    IUserStore<User>, IUserPasswordStore<User>, IUserSecurityStampStore<User>
{
    public Task<string> GetUserIdAsync(User user, CancellationToken cancel) =>
        Task.FromResult(user.Id.ToString(System.Globalization.CultureInfo.InvariantCulture));

    public Task<string?> GetUserNameAsync(User user, CancellationToken cancel) => Task.FromResult<string?>(user.Username);

    public Task SetUserNameAsync(User user, string? userName, CancellationToken cancel)
    {
        user.Username = userName ?? "";
        return Task.CompletedTask;
    }

    // citext compares case-insensitively; there is no separate normalised column.
    public Task<string?> GetNormalizedUserNameAsync(User user, CancellationToken cancel) => Task.FromResult<string?>(user.Username);

    public Task SetNormalizedUserNameAsync(User user, string? normalizedName, CancellationToken cancel) => Task.CompletedTask;

    public async Task<IdentityResult> CreateAsync(User user, CancellationToken cancel)
    {
        db.Users.Add(user);
        await db.SaveChangesAsync(cancel);
        return IdentityResult.Success;
    }

    public async Task<IdentityResult> UpdateAsync(User user, CancellationToken cancel)
    {
        db.Users.Update(user);
        await db.SaveChangesAsync(cancel);
        return IdentityResult.Success;
    }

    /// <summary>Users are deactivated, never deleted (FR-05, NFR-07).</summary>
    public Task<IdentityResult> DeleteAsync(User user, CancellationToken cancel) =>
        Task.FromResult(IdentityResult.Failed(new IdentityError { Code = "NotSupported", Description = "Users are deactivated, not deleted." }));

    public Task<User?> FindByIdAsync(string userId, CancellationToken cancel) =>
        int.TryParse(userId, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var id)
            ? db.Users.SingleOrDefaultAsync(u => u.Id == id, cancel)
            : Task.FromResult<User?>(null);

    public Task<User?> FindByNameAsync(string normalizedUserName, CancellationToken cancel) =>
        db.Users.SingleOrDefaultAsync(u => u.Username == normalizedUserName, cancel);

    public Task SetPasswordHashAsync(User user, string? passwordHash, CancellationToken cancel)
    {
        user.PasswordHash = passwordHash ?? "";
        return Task.CompletedTask;
    }

    public Task<string?> GetPasswordHashAsync(User user, CancellationToken cancel) =>
        Task.FromResult<string?>(user.PasswordHash.Length > 0 ? user.PasswordHash : null);

    public Task<bool> HasPasswordAsync(User user, CancellationToken cancel) => Task.FromResult(user.PasswordHash.Length > 0);

    public Task SetSecurityStampAsync(User user, string stamp, CancellationToken cancel)
    {
        user.SecurityStamp = Guid.ParseExact(stamp, "N");
        return Task.CompletedTask;
    }

    public Task<string?> GetSecurityStampAsync(User user, CancellationToken cancel) =>
        Task.FromResult<string?>(user.SecurityStamp.ToString("N"));

    public void Dispose() { }
}
