using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using GeoAssets.Api.Shared.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace GeoAssets.Tests.Integration.Auth;

/// <summary>
/// T-04 part 4 — TC-007 (viewer → 403 on every Admin-only endpoint; deny by default) and TC-008 (no session → 401 on
/// every protected endpoint), driven by the expected <see cref="RoleMatrix"/> over every endpoint the app maps.
/// </summary>
[Collection(PostGisCollection.Name)]
public class AuthorizationTests(PostGisFixture db)
{
    private const string AdminPolicy = "AdminPolicy";

    [Fact]
    public async Task TC007_EveryMappedEndpoint_IsInTheExpectedRoleMatrix_AndNothingElse()
    {
        using var host = await AuthHost.StartAsync(db);

        var mapped = MappedEndpoints(host).Keys.Order(StringComparer.Ordinal).ToList();

        Assert.Equal(RoleMatrix.Expected.Keys.Order(StringComparer.Ordinal).ToList(), mapped);
    }

    [Fact]
    public async Task TC007_EndpointMetadata_GivesTheAccessOfItsMatrixRow()
    {
        using var host = await AuthHost.StartAsync(db);

        foreach (var (key, endpoint) in MappedEndpoints(host))
        {
            var allowAnonymous = endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null;
            var adminOnly = endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Any(a => a.Policy == AdminPolicy);
            var actual = allowAnonymous ? Access.Anonymous : adminOnly ? Access.Admin : Access.SignedIn;
            Assert.True(RoleMatrix.Expected[key] == actual, $"{key}: expected {RoleMatrix.Expected[key]}, metadata gives {actual}");
        }
    }

    [Fact]
    public async Task TC007_DenyByDefault_FallbackPolicyRequiresASignedInUser_AndAdminPolicyRequiresTheAdminRole()
    {
        using var host = await AuthHost.StartAsync(db);
        var options = host.Services.GetRequiredService<IOptions<AuthorizationOptions>>().Value;
        var authorization = host.Services.GetRequiredService<IAuthorizationService>();

        Assert.NotNull(options.FallbackPolicy);
        Assert.False((await authorization.AuthorizeAsync(new ClaimsPrincipal(new ClaimsIdentity()), null, options.FallbackPolicy!)).Succeeded);
        Assert.False((await authorization.AuthorizeAsync(Principal(UserRoles.Viewer), null, AdminPolicy)).Succeeded);
        Assert.True((await authorization.AuthorizeAsync(Principal(UserRoles.Admin), null, AdminPolicy)).Succeeded);
    }

    [Fact]
    public async Task TC008_NoSession_EveryProtectedEndpointReturns401_WithTheUnauthenticatedCode()
    {
        using var host = await AuthHost.StartAsync(db);
        using var anonymous = host.Browser();
        await anonymous.FetchAntiforgeryAsync(); // a valid anonymous token, so only the missing session can refuse

        foreach (var key in RoleMatrix.Expected.Where(e => e.Value != Access.Anonymous).Select(e => e.Key))
        {
            var response = await CallAsync(anonymous, key, host);

            Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, $"{key}: {response.StatusCode}");
            Assert.Equal("UNAUTHENTICATED", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
        }
    }

    [Fact]
    public async Task TC007_Viewer_EveryAdminOnlyEndpointReturns403_AndDataIsUnchanged()
    {
        using var host = await AuthHost.StartAsync(db);
        var viewer = await host.CreateUserAsync(UserRoles.Viewer);
        using var browser = host.Browser();
        await browser.SignInAsync(viewer);
        var before = await DataFingerprintAsync(host);

        foreach (var key in RoleMatrix.Expected.Where(e => e.Value == Access.Admin).Select(e => e.Key))
        {
            var response = await CallAsync(browser, key, host);

            Assert.True(response.StatusCode == HttpStatusCode.Forbidden, $"{key}: {response.StatusCode}");
            Assert.Equal("FORBIDDEN", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
        }

        Assert.Equal(before, await DataFingerprintAsync(host));
    }

    [Fact]
    public async Task TC007_Viewer_IsNeitherRefusedNorForbidden_OnEverySignedInEndpoint()
    {
        using var host = await AuthHost.StartAsync(db);
        var viewer = await host.CreateUserAsync(UserRoles.Viewer);
        using var browser = host.Browser();
        await browser.SignInAsync(viewer);

        foreach (var key in RoleMatrix.InCallOrder(RoleMatrix.Expected.Where(e => e.Value == Access.SignedIn).Select(e => e.Key)))
        {
            var response = await CallAsync(browser, key, host);

            Assert.True(response.StatusCode is not (HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden), $"{key}: {response.StatusCode}");
        }
    }

    internal static Dictionary<string, RouteEndpoint> MappedEndpoints(AuthHost host) =>
        host.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .SelectMany(e => (e.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? ["ANY"])
                .Select(method => (Key: $"{method} /{e.RoutePattern.RawText!.TrimStart('/')}", Endpoint: e)))
            .ToDictionary(x => x.Key, x => x.Endpoint);

    /// <summary>
    /// Calls an endpoint the way a browser would: GET without a body; a write with the content type the endpoint
    /// accepts (T-08 form endpoints are bound as multipart, JSON endpoints as JSON, others as an empty JSON object).
    /// </summary>
    internal static Task<HttpResponseMessage> CallAsync(TestBrowser browser, string key, AuthHost host)
    {
        var method = new HttpMethod(RoleMatrix.Method(key));
        var request = new HttpRequestMessage(method, RoleMatrix.CallablePath(key));
        if (method != HttpMethod.Get)
        {
            var accepts = MappedEndpoints(host)[key].Metadata.GetOrderedMetadata<IAcceptsMetadata>()
                .SelectMany(a => a.ContentTypes).ToList();
            if (accepts.Contains("multipart/form-data", StringComparer.OrdinalIgnoreCase))
            {
                var form = new MultipartFormDataContent();
                form.Add(new StringContent(""), "notes");
                request.Content = form;
            }
            else
            {
                request.Content = JsonContent.Create(new { });
            }
        }
        return browser.SendAsync(request);
    }

    /// <summary>A hash of every business table, to prove a refused call changed nothing.</summary>
    private static Task<string> DataFingerprintAsync(AuthHost host) =>
        Db.ScalarAsync<string>(host.ConnectionString,
            "SELECT md5(coalesce((SELECT string_agg(u::text, ',' ORDER BY id) FROM users u), '') || " +
            "coalesce((SELECT string_agg(c::text, ',' ORDER BY id) FROM categories c), '') || " +
            "coalesce((SELECT string_agg(a::text, ',' ORDER BY id) FROM assets a), ''))");

    private static ClaimsPrincipal Principal(string role) =>
        new(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "1"), new Claim(ClaimTypes.Role, role)], "test"));
}
