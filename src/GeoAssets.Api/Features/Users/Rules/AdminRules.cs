using GeoAssets.Api.Shared;
using GeoAssets.Api.Shared.Domain;

namespace GeoAssets.Api.Features.Users.Rules;

/// <summary>
/// R-05 / FR-07: an admin cannot change their own role or deactivate themselves, and no change may leave zero active
/// admins (task-specs T-07 Q7: checked on deactivate and on ADMIN → VIEWER, never on activate). The caller counts
/// <c>otherActiveAdmins</c> (active admins other than the target) while holding <see cref="UsersLock"/>.
/// Returns the error code, or null when the change is allowed.
/// </summary>
public static class AdminRules
{
    public static string? CheckUpdate(int actorId, int targetId, string currentRole, string newRole, bool isActive, int otherActiveAdmins)
    {
        if (currentRole == newRole) return null;
        if (actorId == targetId) return ErrorCodes.SelfRoleChange;
        return currentRole == UserRoles.Admin && isActive && otherActiveAdmins == 0 ? ErrorCodes.LastActiveAdmin : null;
    }

    public static string? CheckDeactivate(int actorId, int targetId, string targetRole, bool isActive, int otherActiveAdmins)
    {
        if (actorId == targetId) return ErrorCodes.SelfDeactivate;
        return targetRole == UserRoles.Admin && isActive && otherActiveAdmins == 0 ? ErrorCodes.LastActiveAdmin : null;
    }

    /// <summary>FR-08 / Q6: an edit revokes the user's sessions only when it changes the role.</summary>
    public static bool UpdateRevokesSessions(string currentRole, string newRole) => currentRole != newRole;
}
