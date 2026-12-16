namespace GeoAssets.Api.Shared.Rules;

/// <summary>Minimum password length of FR-04 / A-04 (8 characters).</summary>
public static class PasswordRule
{
    public const int MinLength = 8;

    public static bool IsValid(string? password) => password is { Length: >= MinLength };
}
