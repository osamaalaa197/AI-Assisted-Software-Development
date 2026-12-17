namespace GeoAssets.Api.Shared;

/// <summary>Stable error codes of api-contract v1.4 §Errors; the SPA maps each to a ui-spec §6 message.</summary>
public static class ErrorCodes
{
    public const string InvalidCredentials = "INVALID_CREDENTIALS";
    public const string InvalidValue = "INVALID_VALUE";

    // T-04 Q1 (D-46): codes for responses the contract gave only a status.
    public const string Unauthenticated = "UNAUTHENTICATED";
    public const string Forbidden = "FORBIDDEN";
    public const string AntiforgeryInvalid = "ANTIFORGERY_INVALID";
    public const string TooManyAttempts = "TOO_MANY_ATTEMPTS";
    public const string InternalError = "INTERNAL_ERROR";
}
