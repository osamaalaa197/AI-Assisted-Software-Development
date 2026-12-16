namespace GeoAssets.Api.Features.Auth;

/// <summary>
/// Session lifetimes of ADR-007 v2.2 "Session lifetime" (A-04, Q74), configuration section <c>Auth</c> (T-04 Q3).
/// </summary>
public sealed class AuthSettings
{
    public const string Section = "Auth";

    /// <summary>Signed out after this long without a request (A-04: 8 h).</summary>
    public TimeSpan IdleTimeout { get; set; } = TimeSpan.FromHours(8);

    /// <summary>Signed out this long after sign-in, whatever the activity (Q74: 12 h).</summary>
    public TimeSpan AbsoluteTimeout { get; set; } = TimeSpan.FromHours(12);
}
