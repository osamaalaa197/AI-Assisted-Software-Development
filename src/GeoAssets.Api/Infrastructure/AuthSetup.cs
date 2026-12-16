using GeoAssets.Api.Features.Auth;
using GeoAssets.Api.Shared;
using GeoAssets.Api.Shared.Domain;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;

namespace GeoAssets.Api.Infrastructure;

/// <summary>
/// Sign-in plumbing of ADR-007 v2.2 and task-specs T-04: Identity core over the custom user store, the cookie
/// (HttpOnly, Secure, SameSite=Strict, never persistent), deny-by-default policies and the 401/403 answers.
/// </summary>
public static class AuthSetup
{
    public const string AdminPolicy = "AdminPolicy";

    public static void AddGeoAssetsAuth(this WebApplicationBuilder builder)
    {
        var services = builder.Services;
        services.AddSingleton(TimeProvider.System);
        services.Configure<AuthSettings>(builder.Configuration.GetSection(AuthSettings.Section));
        var settings = builder.Configuration.GetSection(AuthSettings.Section).Get<AuthSettings>() ?? new AuthSettings();

        services.AddIdentityCore<User>(options =>
            {
                // ADR-007 "Identity settings that must be set" (A-04, A-06, RV-SEC-29/33).
                options.Password.RequiredLength = Shared.Rules.PasswordRule.MinLength;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredUniqueChars = 1;
                options.User.AllowedUserNameCharacters = ""; // replaced by UsernameValidator (A-06)
                options.User.RequireUniqueEmail = false;
                options.Lockout.AllowedForNewUsers = false;
                options.Lockout.MaxFailedAccessAttempts = int.MaxValue;
            })
            .AddUserStore<UserStore>()
            .AddUserValidator<UsernameValidator>()
            .AddClaimsPrincipalFactory<UserClaimsFactory>()
            .AddSignInManager();
        services.AddSingleton<ILookupNormalizer, IdentityLookupNormalizer>();
        services.AddSingleton<DummyPasswordHash>();
        services.AddScoped<LoginThrottle>();
        SessionTicketStore.Register(services);

        services.AddAuthentication(IdentityConstants.ApplicationScheme)
            .AddCookie(IdentityConstants.ApplicationScheme, options =>
            {
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.SameSite = SameSiteMode.Strict;
                options.Cookie.Path = "/";
                // The session store enforces idle and absolute expiry; the ticket carries the absolute limit too.
                options.ExpireTimeSpan = settings.AbsoluteTimeout;
                options.SlidingExpiration = false;
                options.Events.OnRedirectToLogin = context => DenyAsync(context.HttpContext, StatusCodes.Status401Unauthorized);
                options.Events.OnRedirectToAccessDenied = context => DenyAsync(context.HttpContext, StatusCodes.Status403Forbidden);
            });

        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
            .AddPolicy(AdminPolicy, policy => policy.RequireAuthenticatedUser().RequireRole(UserRoles.Admin));
    }

    public static void UseGeoAssetsAuth(this WebApplication app)
    {
        app.UseAuthentication();
        app.UseAuthorization();
    }

    /// <summary>401 <c>UNAUTHENTICATED</c> / 403 <c>FORBIDDEN</c> instead of redirects, logged as AccessDenied (NFR-06).</summary>
    private static Task DenyAsync(HttpContext context, int status)
    {
        var log = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(SecurityLog.Category);
        SecurityLog.AccessDenied(log, AuthEndpoints.UserId(context.User), context.Request.Method, context.Request.Path, status);
        return Problems.WriteAsync(context, status,
            status == StatusCodes.Status401Unauthorized ? ErrorCodes.Unauthenticated : ErrorCodes.Forbidden);
    }
}
