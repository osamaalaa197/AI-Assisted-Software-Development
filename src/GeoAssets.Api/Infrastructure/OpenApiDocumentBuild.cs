using System.Reflection;

namespace GeoAssets.Api.Infrastructure;

/// <summary>
/// True while the build writes the OpenAPI document (Microsoft.Extensions.ApiDescription.Server runs the entry
/// point inside its "GetDocument.Insider" tool). Task-specs T-03 Q2, D-48.
/// </summary>
public static class OpenApiDocumentBuild
{
    public static bool IsRunning { get; } =
        Assembly.GetEntryAssembly()?.GetName().Name == "GetDocument.Insider";
}
