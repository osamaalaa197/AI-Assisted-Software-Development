using System.Reflection;

namespace GeoAssets.Tests.Architecture;

/// <summary>TC-074 — architecture rules of ADR-003 v4.1. Fails the build when a rule is broken.</summary>
public class ArchitectureTests
{
    private static readonly Assembly Api = typeof(Program).Assembly;
    private const string ApiRoot = "GeoAssets.Api";

    private static readonly Assembly Fixtures = typeof(ArchitectureTests).Assembly;
    private const string PlantedRoot = "GeoAssets.Tests.Architecture.Planted";

    [Fact]
    public void TC074_RuleClasses_ReferenceNoAspNetCoreOrNpgsql()
    {
        var violations = ArchitectureRules.RuleClassViolations(Api, ApiRoot);
        Assert.True(violations.Count == 0, "Rule classes reference ASP.NET Core or Npgsql: " + string.Join(", ", violations));
    }

    [Fact]
    public void TC074_FeatureFolders_ReferenceNoOtherFeature()
    {
        var violations = ArchitectureRules.CrossFeatureViolations(Api, ApiRoot);
        Assert.True(violations.Count == 0, "A feature references another feature: " + string.Join(", ", violations));
    }

    // The two tests below prove the rules catch a planted violation (and nothing else),
    // so an empty or mistyped rule cannot pass silently.

    [Fact]
    public void TC074_PlantedAspNetCoreReferenceInRuleClass_IsDetected()
    {
        var violations = ArchitectureRules.RuleClassViolations(Fixtures, PlantedRoot);
        Assert.Equal(
            new[]
            {
                $"{PlantedRoot}.Features.Alpha.Rules.AlphaRule",
                $"{PlantedRoot}.Shared.Domain.PlantedEntity",
            },
            violations.Order());
    }

    [Fact]
    public void TC074_PlantedCrossFeatureReference_IsDetected()
    {
        var violations = ArchitectureRules.CrossFeatureViolations(Fixtures, PlantedRoot);
        Assert.Equal(new[] { $"{PlantedRoot}.Features.Beta.BetaEndpoint" }, violations);
    }
}
