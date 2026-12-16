namespace GeoAssets.Tests.Integration.Auth;

/// <summary>Who may call an endpoint (api-contract roles: 🌐 anonymous, 👁 Admin + Viewer, 🅰 Admin only).</summary>
public enum Access
{
    Anonymous,
    SignedIn,
    Admin,
}

/// <summary>
/// The expected role matrix of TC-007 / TC-008 (task-specs shared rule "Security"): <b>every task that adds an
/// endpoint adds its row here in the same PR</b>. The tests fail when the app has an endpoint that is not listed,
/// when a listed endpoint is missing, or when the endpoint's metadata or behaviour disagrees with its row.
/// </summary>
public static class RoleMatrix
{
    public static readonly IReadOnlyDictionary<string, Access> Expected = new Dictionary<string, Access>
    {
        // T-01
        ["GET /api/health"] = Access.Anonymous,
        // T-04
        ["GET /api/auth/antiforgery"] = Access.Anonymous,
        ["POST /api/auth/login"] = Access.Anonymous,
        ["POST /api/auth/logout"] = Access.SignedIn,
        ["GET /api/auth/me"] = Access.SignedIn,
    };

    public static string Method(string key) => key[..key.IndexOf(' ')];

    /// <summary>The route with every parameter replaced by 1, so it can be called.</summary>
    public static string CallablePath(string key) =>
        System.Text.RegularExpressions.Regex.Replace(key[(key.IndexOf(' ') + 1)..], @"\{[^}]+\}", "1");

    /// <summary>Calls in an order that keeps the caller signed in until the end (sign-out last).</summary>
    public static IEnumerable<string> InCallOrder(IEnumerable<string> keys) =>
        keys.OrderBy(k => k == "POST /api/auth/logout").ThenBy(k => k, StringComparer.Ordinal);
}
