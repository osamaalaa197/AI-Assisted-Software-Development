using System.Security.Cryptography;
using GeoAssets.Api.Shared.Domain;
using Microsoft.AspNetCore.Identity;

namespace GeoAssets.Api.Features.Auth;

/// <summary>
/// A fixed PBKDF2 hash of a random password, created once at start-up. An unknown or inactive user's password is
/// verified against it, so every sign-in path runs exactly one verification (ADR-007 v2.2, TC-002).
/// </summary>
public sealed class DummyPasswordHash
{
    public DummyPasswordHash() =>
        Value = new PasswordHasher<User>().HashPassword(new User(), Convert.ToBase64String(RandomNumberGenerator.GetBytes(24)));

    public string Value { get; }
}
