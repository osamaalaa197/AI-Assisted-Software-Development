using System.Text.Json;
using GeoAssets.Api.Shared;
using Microsoft.AspNetCore.Diagnostics;

namespace GeoAssets.Api.Infrastructure;

/// <summary>
/// RFC 9457 ProblemDetails with a stable <c>code</c> (api-contract §Errors, T-04 Q1). The body is written here, with
/// fixed fields only, so no trace id, exception type, message or stack trace can reach a response (TC-076).
/// </summary>
public static class Problems
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static IResult Result(int status, string code) =>
        Results.Json(Body(status, code), Json, "application/problem+json", status);

    /// <summary>
    /// 400 with field errors (api-contract §Errors <c>errors: { field: [CODE] }</c>). No top-level <c>code</c>: one code
    /// cannot describe several failing fields, and the SPA reads <c>errors[field]</c> when there is none (T-07 Q1).
    /// </summary>
    public static IResult FieldErrors(IReadOnlyDictionary<string, string> errors) =>
        Results.Json(new
        {
            type = $"https://www.rfc-editor.org/rfc/rfc9110#status.{StatusCodes.Status400BadRequest}",
            title = TitleOf(StatusCodes.Status400BadRequest),
            status = StatusCodes.Status400BadRequest,
            errors = errors.ToDictionary(e => e.Key, e => new[] { e.Value }),
        }, Json, "application/problem+json", StatusCodes.Status400BadRequest);

    public static Task WriteAsync(HttpContext context, int status, string code)
    {
        context.Response.StatusCode = status;
        context.Response.ContentType = "application/problem+json";
        return context.Response.WriteAsJsonAsync(Body(status, code), Json, "application/problem+json");
    }

    private static object Body(int status, string code) => new
    {
        type = $"https://www.rfc-editor.org/rfc/rfc9110#status.{status}",
        title = TitleOf(status),
        status,
        code,
    };

    private static string TitleOf(int status) => status switch
    {
        400 => "Bad Request",
        401 => "Unauthorized",
        403 => "Forbidden",
        404 => "Not Found",
        409 => "Conflict",
        413 => "Content Too Large",
        422 => "Unprocessable Content",
        429 => "Too Many Requests",
        _ => "Internal Server Error",
    };

    /// <summary>
    /// Unexpected errors → 500 <c>INTERNAL_ERROR</c> in every environment (details only in the log); a malformed request
    /// that the framework rejects keeps its 4xx status with <c>INVALID_VALUE</c> (the SPA maps 413 by status).
    /// </summary>
    public static IApplicationBuilder UseProblemExceptionHandler(this IApplicationBuilder app) =>
        app.UseExceptionHandler(new ExceptionHandlerOptions
        {
            ExceptionHandler = context =>
            {
                var error = context.Features.Get<IExceptionHandlerFeature>()?.Error;
                return error is BadHttpRequestException bad
                    ? WriteAsync(context, bad.StatusCode, ErrorCodes.InvalidValue)
                    : WriteAsync(context, StatusCodes.Status500InternalServerError, ErrorCodes.InternalError);
            },
        });
}
