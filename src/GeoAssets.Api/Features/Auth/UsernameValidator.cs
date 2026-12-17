using GeoAssets.Api.Shared.Domain;
using GeoAssets.Api.Shared.Rules;
using Microsoft.AspNetCore.Identity;

namespace GeoAssets.Api.Features.Auth;

/// <summary>
/// Username characters of A-06 for Identity (ADR-007 "Identity settings"): Identity's ASCII list is cleared and this
/// validator applies <see cref="UsernameRule"/> instead. Uniqueness is the unique citext index.
/// </summary>
public sealed class UsernameValidator : IUserValidator<User>
{
    public Task<IdentityResult> ValidateAsync(UserManager<User> manager, User user) =>
        Task.FromResult(UsernameRule.IsValid(user.Username)
            ? IdentityResult.Success
            : IdentityResult.Failed(new IdentityError { Code = "INVALID_VALUE", Description = "username" }));
}
