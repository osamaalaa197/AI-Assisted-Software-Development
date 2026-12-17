using System.Security.Claims;
using GeoAssets.Api.Shared.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace GeoAssets.Api.Features.Auth;

/// <summary>
/// Identity's claims (user id, username, security stamp) plus the role claim from <c>users.role</c>
/// (ADR-007 v2.2, data-model §users).
/// </summary>
public sealed class UserClaimsFactory(UserManager<User> users, IOptions<IdentityOptions> options)
    : UserClaimsPrincipalFactory<User>(users, options)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(User user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        identity.AddClaim(new Claim(Options.ClaimsIdentity.RoleClaimType, user.Role));
        return identity;
    }
}
