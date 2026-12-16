namespace GeoAssets.Api.Shared.Rules;

/// <summary>
/// Username rule of api-contract v1.3 §Input validation: 3–50 characters; Unicode letters, digits, '.', '_', '-';
/// no spaces, control or bidi-override characters (those are neither letters nor digits).
/// </summary>
public static class UsernameRule
{
    public const int MinLength = 3;
    public const int MaxLength = 50;

    public static bool IsValid(string? username) =>
        username is { Length: >= MinLength and <= MaxLength } &&
        username.All(c => char.IsLetterOrDigit(c) || c is '.' or '_' or '-');
}
