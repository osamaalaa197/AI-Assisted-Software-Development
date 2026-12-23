using System.Globalization;
using System.Net;
using System.Threading.RateLimiting;
using GeoAssets.Api.Shared;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http.Metadata;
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

    /// <summary>Multipart upload request limit of ADR-010 v1.1 (6 MiB, including the form overhead).</summary>
    private const long MaxUploadBytes = 6 * 1024 * 1024;

    private static readonly HashSet<string> WriteMethods = new(StringComparer.OrdinalIgnoreCase)
    {
        HttpMethods.Post, HttpMethods.Put, HttpMethods.Patch, HttpMethods.Delete,
    };

    public static void AddGeoAssetsRequestProtection(this WebApplicationBuilder builder)
    {
        var behindTlsProxy = builder.Configuration.GetValue<bool>("Hosting:BehindTlsProxy");
        var proxies = KnownProxies(builder.Configuration["ForwardedHeaders:KnownProxies"]);
        builder.Services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor;
            options.KnownProxies.Clear();          // no loopback default: only configured proxies (RV-SEC-35)
            options.KnownIPNetworks.Clear();
            foreach (var proxy in proxies) options.KnownProxies.Add(proxy);
        });
        builder.Services.AddSingleton(new ProxySettings(proxies.Count > 0, behindTlsProxy));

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
        var settings = app.Services.GetRequiredService<ProxySettings>();
        if (settings.KnownProxiesConfigured) app.UseForwardedHeaders();

        // Hosting:BehindTlsProxy (e.g. Render, Back4App): the platform's edge already terminated TLS before
        // forwarding plain HTTP to this container, so every request reaching Kestrel here did arrive over HTTPS
        // even though this last hop is not. Antiforgery's Cookie.SecurePolicy = Always (DefaultAntiforgery.
        // CheckSSLConfig) and any other Secure-cookie code need Request.IsHttps to reflect that, or they throw
        // "the current request is not an SSL request" / silently drop Secure cookies. Forwarded-header detection
        // depends on the proxy actually sending X-Forwarded-Proto, which isn't guaranteed, so this sets the scheme
        // directly instead. It is independent of the client-IP trust decision above (RV-SEC-35): it does not widen
        // who the app trusts to report the caller's address, only lets it recognise the edge's own TLS termination.
        if (settings.BehindTlsProxy)
        {
            app.Logger.LogWarning("GEOASSETS_SCHEME_OVERRIDE_ACTIVE: forcing Request.Scheme=https on every request (Hosting:BehindTlsProxy=true).");
            app.Use(async (context, next) =>
            {
                context.Request.Scheme = "https";
                await next(context);
            });
        }
    }

    private sealed record ProxySettings(bool KnownProxiesConfigured, bool BehindTlsProxy);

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

            // Multipart uploads are capped at 6 MiB before the form is parsed (ADR-010 v1.1, TC-030). The stream
            // wrapper also covers a chunked body or a lying Content-Length; the exception handler maps its 413.
            if (WriteMethods.Contains(context.Request.Method) && AcceptsMultipart(context))
            {
                if (context.Request.ContentLength > MaxUploadBytes)
                {
                    await Problems.WriteAsync(context, StatusCodes.Status413PayloadTooLarge, ErrorCodes.InvalidValue);
                    return;
                }
                context.Request.Body = new LimitedReadStream(context.Request.Body, MaxUploadBytes);
            }

            await next(context);
        });
        app.UseAntiforgery(); // form-bound endpoints (later tasks) require the framework middleware too
    }

    private static bool AcceptsMultipart(HttpContext context) =>
        context.GetEndpoint()?.Metadata.GetOrderedMetadata<IAcceptsMetadata>()
            .Any(a => a.ContentTypes.Contains("multipart/form-data", StringComparer.OrdinalIgnoreCase)) == true;

    /// <summary>Throws a 413 <see cref="BadHttpRequestException"/> as soon as more than the upload limit is read.</summary>
    private sealed class LimitedReadStream(Stream inner, long limit) : Stream
    {
        private long _read;

        public override bool CanRead => inner.CanRead;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            var read = inner.Read(buffer, offset, count);
            Count(read);
            return read;
        }

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            var read = await inner.ReadAsync(buffer, cancellationToken);
            Count(read);
            return read;
        }

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

        private void Count(int read)
        {
            _read += read;
            if (_read > limit)
                throw new BadHttpRequestException("Request body too large.", StatusCodes.Status413PayloadTooLarge);
        }

        public override void Flush() => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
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
