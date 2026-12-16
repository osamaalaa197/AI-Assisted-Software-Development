namespace GeoAssets.Api.Infrastructure;

/// <summary>
/// Security headers on every response (NFR-05, TC-067): CSP exactly as ADR-006 §"CSP details" with the
/// tile origin from Map__TileUrl (D-42 Q8), nosniff, Referrer-Policy (ADR-006 RV-GIS-11).
/// HSTS is added by UseHsts, which leaves localhost out by design.
/// </summary>
public static class SecurityHeaders
{
    public static string ContentSecurityPolicy(string tileOrigin) =>
        $"default-src 'self'; img-src 'self' data: {tileOrigin}; style-src 'self'; script-src 'self'; " +
        "frame-ancestors 'none'; base-uri 'none'; form-action 'self'";

    /// <summary>Scheme, host and port of an http(s) tile URL template, or null when it is not one.</summary>
    public static string? TileOrigin(string? tileUrl) =>
        Uri.TryCreate(tileUrl, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
            ? uri.GetLeftPart(UriPartial.Authority)
            : null;

    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app, string contentSecurityPolicy)
    {
        return app.Use((context, next) =>
        {
            // OnStarting: the headers survive a response that is cleared and rewritten (e.g. by an error handler).
            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;
                headers.ContentSecurityPolicy = contentSecurityPolicy;
                headers.XContentTypeOptions = "nosniff";
                headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
                return Task.CompletedTask;
            });
            return next(context);
        });
    }
}
