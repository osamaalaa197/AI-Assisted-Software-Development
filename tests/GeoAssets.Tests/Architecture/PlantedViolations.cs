// Planted fixtures for TC-074 self-tests only. They live in the test assembly, never in the API.
using Microsoft.AspNetCore.Http;

namespace GeoAssets.Tests.Architecture.Planted.Shared.Domain
{
    // Violates rule (1): an entity referencing ASP.NET Core.
    public sealed class PlantedEntity
    {
        public PathString Path { get; init; }
    }

    // Allowed: plain C# in Shared/Domain.
    public sealed class CleanEntity
    {
        public int Id { get; init; }
    }
}

namespace GeoAssets.Tests.Architecture.Planted.Features.Alpha.Rules
{
    // Violates rule (1): a rule class referencing ASP.NET Core.
    public static class AlphaRule
    {
        public static bool Check(HttpContext context) => context is null;
    }
}

namespace GeoAssets.Tests.Architecture.Planted.Features.Alpha
{
    // Allowed: an endpoint may use ASP.NET Core and Shared/Domain.
    public static class AlphaEndpoint
    {
        public static IResult Get(GeoAssets.Tests.Architecture.Planted.Shared.Domain.CleanEntity entity) => Results.Ok(entity.Id);
    }
}

namespace GeoAssets.Tests.Architecture.Planted.Features.AlphaBeta
{
    // Allowed: a feature whose name starts with another feature's name is not that feature.
    public static class AlphaBetaQuery
    {
        public static int Count() => 0;
    }

    // Allowed: a type using its own feature ("AlphaBeta" must not be read as "Alpha").
    public static class AlphaBetaEndpoint
    {
        public static int Get() => AlphaBetaQuery.Count();
    }
}

namespace GeoAssets.Tests.Architecture.Planted.Features.Beta
{
    // Violates rule (2): a feature referencing another feature's folder.
    public static class BetaEndpoint
    {
        public static bool Use() => GeoAssets.Tests.Architecture.Planted.Features.Alpha.Rules.AlphaRule.Check(null!);
    }
}
