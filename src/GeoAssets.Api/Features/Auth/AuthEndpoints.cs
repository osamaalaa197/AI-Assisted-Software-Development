using System.Security.Claims;
using System.Text.Json;
using GeoAssets.Api.Data;
using GeoAssets.Api.Shared;
using GeoAssets.Api.Shared.Domain;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GeoAssets.Api.Features.Auth;

/// <summary>
/// <c>/api/auth/*</c> of api-contract v1.4: login (anonymous), logout and me (signed in) — FR-01, FR-02, ADR-007 v2.2.
/// </summary>
public static class AuthEndpoints
{
    public const int MaxUsernameLength = 50;   // api-contract username rule
    public const int MaxPasswordLength = 128;  // api-contract password rule; longer is never hashed (T-04 Q5)

    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/api/auth");
        // Produces/Accepts only describe the contract in the OpenAPI document (input of the web client, T-03 Q2).
        auth.MapGet("/antiforgery", Antiforgery).AllowAnonymous()
            .Produces(StatusCodes.Status204NoContent);
        auth.MapPost("/login", LoginAsync).AllowAnonymous().DisableAntiforgery()
            .RequireRateLimiting(Infrastructure.RequestProtection.LoginRateLimit)
            .Accepts<LoginRequest>("application/json")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
        auth.MapPost("/logout", LogoutAsync)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized);
        auth.MapGet("/me", MeAsync)
            .Produces<MeResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);
        return app;
    }

    public sealed record MeResponse(int Id, string FullName, string Username, string Role);

    public sealed record LoginRequest(string? Username, string? Password);

    /// <summary>
    /// Exactly one PBKDF2 verification on every path — the stored hash, or the start-up dummy hash for an unknown or
    /// inactive user or invalid input — then one answer for every failure: 400 <c>INVALID_CREDENTIALS</c>.
    /// </summary>
    private static async Task<IResult> LoginAsync(
        HttpContext context,
        UserManager<User> users,
        SignInManager<User> signIn,
        IPasswordHasher<User> hasher,
        DummyPasswordHash dummy,
        LoginThrottle throttle,
        ILoggerFactory loggers)
    {
        var log = loggers.CreateLogger(SecurityLog.Category);
        var cancel = context.RequestAborted;
        if (!LoginOrigin.IsSameOrigin(context.Request))
        {
            SecurityLog.AccessDenied(log, null, context.Request.Method, context.Request.Path, StatusCodes.Status403Forbidden);
            return Problems.Forbidden;
        }

        var clientIp = ClientAddress.Of(context);
        var request = await ReadLoginAsync(context);
        var username = request.Username ?? "";
        var password = request.Password ?? "";
        var counted = !string.IsNullOrWhiteSpace(username);

        if (counted && await throttle.BlockedForAsync(username, clientIp, cancel) is { } wait)
        {
            SecurityLog.SignInFailed(log, SecurityLog.Reasons.Throttled, clientIp);
            return new TooManyAttemptsResult(wait);
        }

        var user = await FindActiveUserAsync(users, username);
        var verified = password.Length <= MaxPasswordLength && Verify(hasher, dummy, user, password);

        if (!verified || user is null)
        {
            if (counted) await throttle.RecordFailureAsync(username, clientIp, cancel);
            SecurityLog.SignInFailed(log, SecurityLog.Reasons.InvalidCredentials, clientIp);
            return Problems.InvalidCredentials;
        }

        await throttle.ClearAsync(username, clientIp, cancel);
        await signIn.SignInAsync(user, isPersistent: false);
        // Antiforgery tokens are bound to the identity: issue a fresh one for the signed-in user (ADR-007 RV-SEC-03).
        context.User = await signIn.CreateUserPrincipalAsync(user);
        Infrastructure.RequestProtection.IssueXsrfToken(context);
        SecurityLog.SignInSucceeded(log, user.Id);
        return Results.NoContent();
    }

    /// <summary>Issues the <c>XSRF-TOKEN</c> cookie for the current (possibly anonymous) user.</summary>
    private static IResult Antiforgery(HttpContext context)
    {
        Infrastructure.RequestProtection.IssueXsrfToken(context);
        return Results.NoContent();
    }

    private sealed class TooManyAttemptsResult(TimeSpan wait) : IResult
    {
        public Task ExecuteAsync(HttpContext httpContext) => Infrastructure.RequestProtection.TooManyAttemptsAsync(httpContext, wait);
    }

    private static async Task<User?> FindActiveUserAsync(UserManager<User> users, string username)
    {
        if (string.IsNullOrWhiteSpace(username) || username.Length > MaxUsernameLength) return null;
        var user = await users.FindByNameAsync(username);
        return user is { IsActive: true } ? user : null;
    }

    private static bool Verify(IPasswordHasher<User> hasher, DummyPasswordHash dummy, User? user, string password)
    {
        if (user is null || password.Length == 0)
        {
            hasher.VerifyHashedPassword(user ?? new User(), dummy.Value, password);
            return false;
        }
        return hasher.VerifyHashedPassword(user, user.PasswordHash, password) != PasswordVerificationResult.Failed;
    }

    /// <summary>Any body that is not a JSON object with string fields counts as blank input (T-04 Q5).</summary>
    private static async Task<LoginRequest> ReadLoginAsync(HttpContext context)
    {
        try
        {
            return await context.Request.ReadFromJsonAsync<LoginRequest>(context.RequestAborted) ?? new LoginRequest(null, null);
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException or BadHttpRequestException)
        {
            return new LoginRequest(null, null);
        }
    }

    /// <summary>Ends the session on the server (session row revoked) and clears the cookie (FR-01, ADR-007).</summary>
    private static async Task<IResult> LogoutAsync(HttpContext context, ILoggerFactory loggers)
    {
        await context.SignOutAsync(IdentityConstants.ApplicationScheme);
        SecurityLog.SignedOut(loggers.CreateLogger(SecurityLog.Category), UserId(context.User));
        return Results.NoContent();
    }

    private static async Task<IResult> MeAsync(ClaimsPrincipal principal, AppDbContext db, CancellationToken cancel)
    {
        var id = UserId(principal);
        var me = await db.Users.AsNoTracking()
            .Where(u => u.Id == id)
            .Select(u => new MeResponse(u.Id, u.FullName, u.Username, u.Role))
            .SingleOrDefaultAsync(cancel);
        return me is null ? Problems.Unauthenticated : Results.Ok(me);
    }

    public static int? UserId(ClaimsPrincipal principal) =>
        int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    private static class Problems
    {
        public static readonly IResult InvalidCredentials =
            Infrastructure.Problems.Result(StatusCodes.Status400BadRequest, ErrorCodes.InvalidCredentials);

        public static readonly IResult Forbidden =
            Infrastructure.Problems.Result(StatusCodes.Status403Forbidden, ErrorCodes.Forbidden);

        public static readonly IResult Unauthenticated =
            Infrastructure.Problems.Result(StatusCodes.Status401Unauthorized, ErrorCodes.Unauthenticated);
    }
}
