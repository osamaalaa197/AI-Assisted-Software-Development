using System.Net;

namespace GeoAssets.Api.Shared;

/// <summary>
/// The security events of NFR-06 with the fields of task-specs T-04 Q4 (D-46). Never a password, cookie,
/// token or the typed username (it may be a password typed into the wrong field — NFR-07 minimum data).
/// </summary>
public static partial class SecurityLog
{
    public const string Category = "GeoAssets.Security";

    public static class Reasons
    {
        public const string InvalidCredentials = "invalid_credentials";
        public const string Throttled = "throttled";
    }

    [LoggerMessage(EventId = 1001, EventName = "SignInSucceeded", Level = LogLevel.Information,
        Message = "Sign-in succeeded for user {UserId}")]
    public static partial void SignInSucceeded(ILogger logger, int userId);

    [LoggerMessage(EventId = 1002, EventName = "SignInFailed", Level = LogLevel.Warning,
        Message = "Sign-in failed ({Reason}) from {ClientIp}")]
    public static partial void SignInFailed(ILogger logger, string reason, IPAddress clientIp);

    [LoggerMessage(EventId = 1003, EventName = "AccessDenied", Level = LogLevel.Warning,
        Message = "Access denied ({Status}) to {Method} {Path} for user {UserId}")]
    public static partial void AccessDenied(ILogger logger, int? userId, string method, string path, int status);

    [LoggerMessage(EventId = 1004, EventName = "SignedOut", Level = LogLevel.Information,
        Message = "Signed out user {UserId}")]
    public static partial void SignedOut(ILogger logger, int? userId);
}
