namespace GeoAssets.Api.Shared;

/// <summary>Stable error codes of api-contract v1.4 §Errors; the SPA maps each to a ui-spec §6 message.</summary>
public static class ErrorCodes
{
    public const string InvalidCredentials = "INVALID_CREDENTIALS";
    public const string InvalidValue = "INVALID_VALUE";
    public const string Required = "REQUIRED";
    public const string MaxLength = "MAX_LENGTH";

    // T-06: categories (FR-17, FR-18, R-04).
    public const string CategoryNameTaken = "CATEGORY_NAME_TAKEN";
    public const string CategoryInUse = "CATEGORY_IN_USE";

    // T-07: users (FR-04, R-05).
    public const string UsernameTaken = "USERNAME_TAKEN";
    public const string SelfRoleChange = "SELF_ROLE_CHANGE";
    public const string SelfDeactivate = "SELF_DEACTIVATE";
    public const string LastActiveAdmin = "LAST_ACTIVE_ADMIN";

    // T-08: assets (FR-09–FR-15, FR-20–FR-22, FR-28; ADR-008, ADR-010).
    public const string InvalidCoordinate = "INVALID_COORDINATE";
    public const string OutsideKsa = "OUTSIDE_KSA";
    public const string Conflict = "CONFLICT";
    public const string PhotoType = "PHOTO_TYPE";
    public const string PhotoSize = "PHOTO_SIZE";
    public const string PhotoDimensions = "PHOTO_DIMENSIONS";

    // T-04 Q1 (D-46): codes for responses the contract gave only a status.
    public const string Unauthenticated = "UNAUTHENTICATED";
    public const string Forbidden = "FORBIDDEN";
    public const string AntiforgeryInvalid = "ANTIFORGERY_INVALID";
    public const string TooManyAttempts = "TOO_MANY_ATTEMPTS";
    public const string InternalError = "INTERNAL_ERROR";
}
