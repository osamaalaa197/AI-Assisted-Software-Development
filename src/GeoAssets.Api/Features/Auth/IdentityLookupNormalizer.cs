using Microsoft.AspNetCore.Identity;

namespace GeoAssets.Api.Features.Auth;

/// <summary>
/// Identity's lookup normaliser as the identity function (ADR-007 v2.2, data-model §users): <c>users.username</c> is
/// citext, so the database compares case-insensitively and the name is kept exactly as typed.
/// </summary>
public sealed class IdentityLookupNormalizer : ILookupNormalizer
{
    public string? NormalizeName(string? name) => name;

    public string? NormalizeEmail(string? email) => email;
}
