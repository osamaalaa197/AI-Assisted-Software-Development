using GeoAssets.Api.Shared;
using GeoAssets.Api.Shared.Domain;
using GeoAssets.Api.Shared.Rules;

namespace GeoAssets.Api.Features.Users.Rules;

/// <summary>
/// Input rules of <c>/users</c> (api-contract §Input validation; task-specs T-07 Q4): fullName trimmed, 1–100, no
/// control characters; username not trimmed, A-06 format; role ADMIN | VIEWER; password 8–128. One code per field.
/// </summary>
public static class UserInput
{
    public const int FullNameMaxLength = 100;
    public const int PasswordMaxLength = 128;

    public sealed record Result(string FullName, Dictionary<string, string> Errors);

    public static Result ValidateCreate(string? fullName, string? username, string? role, string? password)
    {
        var result = ValidateUpdate(fullName, username, role);
        if (!IsValidPassword(password)) result.Errors["password"] = ErrorCodes.InvalidValue;
        return result;
    }

    public static Result ValidateUpdate(string? fullName, string? username, string? role)
    {
        var errors = new Dictionary<string, string>();
        var name = (fullName ?? "").Trim();
        if (name.Length == 0) errors["fullName"] = ErrorCodes.Required;
        else if (name.Length > FullNameMaxLength) errors["fullName"] = ErrorCodes.MaxLength;
        else if (name.Any(char.IsControl)) errors["fullName"] = ErrorCodes.InvalidValue;

        if (string.IsNullOrEmpty(username)) errors["username"] = ErrorCodes.Required;
        else if (!UsernameRule.IsValid(username)) errors["username"] = ErrorCodes.InvalidValue;

        if (string.IsNullOrEmpty(role)) errors["role"] = ErrorCodes.Required;
        else if (role is not (UserRoles.Admin or UserRoles.Viewer)) errors["role"] = ErrorCodes.InvalidValue;

        return new Result(name, errors);
    }

    public static bool IsValidPassword(string? password) =>
        PasswordRule.IsValid(password) && password!.Length <= PasswordMaxLength;
}
