namespace GeoAssets.Api.Features.Auth;

/// <summary>
/// <c>POST /auth/login</c> is exempt from the antiforgery token, so it requires the browser's <c>Origin</c> to equal
/// the app's own origin — the scheme and Host of the request after ForwardedHeaders (ADR-007 RV-SEC-03, T-04 Q2).
/// A missing or different Origin → 403.
/// </summary>
public static class LoginOrigin
{
    public static bool IsSameOrigin(HttpRequest request)
    {
        var origins = request.Headers.Origin;
        if (origins.Count != 1) return false;
        var expected = $"{request.Scheme}://{request.Host.Value}";
        return string.Equals(origins[0], expected, StringComparison.OrdinalIgnoreCase);
    }
}
