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
        // T-06
        ["GET /api/config"] = Access.SignedIn,
        ["GET /api/categories"] = Access.SignedIn,
        ["POST /api/categories"] = Access.Admin,
        ["PUT /api/categories/{id:int}"] = Access.Admin,
        ["DELETE /api/categories/{id:int}"] = Access.Admin,
        // T-07
        ["GET /api/users"] = Access.Admin,
        ["POST /api/users"] = Access.Admin,
        ["PUT /api/users/{id:int}"] = Access.Admin,
        ["POST /api/users/{id:int}/deactivate"] = Access.Admin,
        ["POST /api/users/{id:int}/activate"] = Access.Admin,
        ["PUT /api/users/{id:int}/password"] = Access.Admin,
        // T-08
        ["GET /api/assets/{id:long}"] = Access.SignedIn,
        ["GET /api/assets/{id:long}/photo"] = Access.SignedIn,
        ["GET /api/assets/{id:long}/thumbnail"] = Access.SignedIn,
        ["GET /api/assets/nearby"] = Access.Admin,
        ["POST /api/assets"] = Access.Admin,
        ["PUT /api/assets/{id:long}"] = Access.Admin,
        ["DELETE /api/assets/{id:long}"] = Access.Admin,
        // T-12
        ["GET /api/assets"] = Access.SignedIn,
        // T-13
        ["GET /api/assets/points"] = Access.SignedIn,
        // T-14
        ["GET /api/dashboard"] = Access.SignedIn,
        // T-03 (rows added by T-04 when the two met on main)
        ["GET /openapi/{documentName}.json"] = Access.SignedIn,  // Development only; not in the anonymous list
        ["ANY /api/{**path}"] = Access.SignedIn,                 // unknown API path: 401 without a session, else 404
        ["GET /{*path:nonfile}"] = Access.Anonymous,             // SPA fallback → index.html (the shell is public)
        ["HEAD /{*path:nonfile}"] = Access.Anonymous,
    };

    /// <summary>The HTTP method to call a row with; a fallback row (any method) is called with GET.</summary>
    public static string Method(string key) => key[..key.IndexOf(' ')] is "ANY" ? "GET" : key[..key.IndexOf(' ')];

    /// <summary>
    /// The route with every parameter replaced by an id no row has (T-07), so the sweeps of TC-007/TC-076 can be
    /// called by an Admin without changing data (e.g. deactivating the seeded first admin of the shared database).
    /// </summary>
    public const string UnusedId = "2147483647";

    public static string CallablePath(string key) =>
        System.Text.RegularExpressions.Regex.Replace(key[(key.IndexOf(' ') + 1)..], @"\{[^}]+\}", UnusedId);

    /// <summary>Calls in an order that keeps the caller signed in until the end (sign-out last).</summary>
    public static IEnumerable<string> InCallOrder(IEnumerable<string> keys) =>
        keys.OrderBy(k => k == "POST /api/auth/logout").ThenBy(k => k, StringComparer.Ordinal);
}
