using System.Globalization;
using System.Net;
using System.Threading.RateLimiting;
using GeoAssets.Api.Shared;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;

namespace GeoAssets.Api.Infrastructure;

/// <summary>
/// Request-level protections of ADR-007 v2.2 and task-specs T-04: client address from configured proxies only,
/// the sign-in rate limiter, and double-submit antiforgery on every write (T-04 Q1, Q3, Q5).
/// </summary>
public static class RequestProtection
{
    public const string LoginRateLimit = "login";
    public const string XsrfCookie = "XSRF-TOKEN";
    public const string XsrfHeader = "X-XSRF-TOKEN";

    private static readonly HashSet<string> WriteMethods = new(StringComparer.OrdinalIgnoreCase)
    {
        HttpMethods.Post, HttpMethods.Put, HttpMethods.Patch, HttpMethods.Delete,
    };

    public static void AddGeoAssetsRequestProtection(this WebApplicationBuilder builder)
    {
        var proxies = KnownProxies(builder.Configuration["ForwardedHeaders:KnownProxies"]);
        builder.Services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor;
            options.KnownProxies.Clear();          // no loopback default: only configured proxies (RV-SEC-35)
            options.KnownIPNetworks.Clear();
            foreach (var proxy in proxies) options.KnownProxies.Add(proxy);
        });
        builder.Services.AddSingleton(new ConfiguredProxies(proxies.Count > 0));

        builder.Services.AddRateLimiter(options =>
        {
            options.AddPolicy(LoginRateLimit, context => RateLimitPartition.GetSlidingWindowLimiter(
                ClientAddress.Of(context).ToString(),
                _ => new SlidingWindowRateLimiterOptions
                {
                    PermitLimit = 20,
                    Window = TimeSpan.FromMinutes(1),
                    SegmentsPerWindow = 6,
                    QueueLimit = 0,
                }));
            options.OnRejected = (context, cancel) =>
            {
                var retryAfter = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var wait) ? wait : TimeSpan.FromMinutes(1);
                var log = context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(SecurityLog.Category);
                SecurityLog.SignInFailed(log, SecurityLog.Reasons.Throttled, ClientAddress.Of(context.HttpContext));
                return new ValueTask(TooManyAttemptsAsync(context.HttpContext, retryAfter));
            };
        });

        builder.Services.AddAntiforgery(options =>
        {
            options.HeaderName = XsrfHeader;
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.Path = "/";
        });
    }

    /// <summary>429 <c>TOO_MANY_ATTEMPTS</c> with Retry-After in whole seconds (T-04 Q1).</summary>
    public static Task TooManyAttemptsAsync(HttpContext context, TimeSpan retryAfter)
    {
        var seconds = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds));
        context.Response.Headers.RetryAfter = seconds.ToString(CultureInfo.InvariantCulture);
        return Problems.WriteAsync(context, StatusCodes.Status429TooManyRequests, ErrorCodes.TooManyAttempts);
    }

    /// <summary>Issues the request token in the readable <c>XSRF-TOKEN</c> cookie for the current user (ADR-007 RV-SEC-03).</summary>
    public static void IssueXsrfToken(HttpContext context)
    {
        var tokens = context.RequestServices.GetRequiredService<IAntiforgery>().GetAndStoreTokens(context);
        context.Response.Cookies.Append(XsrfCookie, tokens.RequestToken!, new CookieOptions
        {
            HttpOnly = false, // the SPA reads it and echoes it in X-XSRF-TOKEN (double submit)
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/",
        });
    }

    /// <summary>
    /// Before anything reads the client address. Only when proxies are configured: with both known lists empty the
    /// framework would accept <c>X-Forwarded-For</c> from anyone, letting a client choose its own address.
    /// </summary>
    public static void UseGeoAssetsForwardedHeaders(this WebApplication app)
    {
        if (app.Services.GetRequiredService<ConfiguredProxies>().Any) app.UseForwardedHeaders();
    }

    private sealed record ConfiguredProxies(bool Any);

    /// <summary>
    /// After authorization: every POST/PUT/PATCH/DELETE needs a valid token for the current user unless its endpoint
    /// opts out (only <c>POST /auth/login</c>). The built-in middleware alone checks only form-bound endpoints.
    /// </summary>
    public static void UseGeoAssetsRequestProtection(this WebApplication app)
    {
        app.UseRateLimiter();
        app.Use(async (context, next) =>
        {
            if (WriteMethods.Contains(context.Request.Method) &&
                context.GetEndpoint()?.Metadata.GetMetadata<IAntiforgeryMetadata>() is not { RequiresValidation: false } &&
                !await context.RequestServices.GetRequiredService<IAntiforgery>().IsRequestValidAsync(context))
            {
                await Problems.WriteAsync(context, StatusCodes.Status400BadRequest, ErrorCodes.AntiforgeryInvalid);
                return;
            }
            await next(context);
        });
        app.UseAntiforgery(); // form-bound endpoints (later tasks) require the framework middleware too
    }

    private static List<IPAddress> KnownProxies(string? setting)
    {
        var proxies = new List<IPAddress>();
        foreach (var part in (setting ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!IPAddress.TryParse(part, out var address))
            {
                throw new InvalidOperationException(
                    $"GeoAssets cannot start: ForwardedHeaders__KnownProxies contains \"{part}\", which is not an IP address.");
            }
            proxies.Add(address);
        }
        return proxies;
    }
}
