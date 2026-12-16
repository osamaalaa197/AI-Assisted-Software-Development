using System.Reflection;
using System.Text.RegularExpressions;
using NetArchTest.Rules;

namespace GeoAssets.Tests.Architecture;

/// <summary>
/// The two architecture rules of ADR-003 v4.1 (TC-074), written against a root namespace so the
/// same code checks the API and the planted fixtures that prove the rules catch violations.
/// Rule classes are found by namespace (task-specs T-01 Q1, D-42):
/// <c>Features.&lt;Name&gt;.Rules</c>, <c>Shared.Rules</c> and everything in <c>Shared.Domain</c>.
/// </summary>
public static class ArchitectureRules
{
    private static readonly string[] ForbiddenInRules = ["Microsoft.AspNetCore", "Npgsql"];

    /// <summary>Rule (1): rule classes reference no ASP.NET Core or Npgsql type.</summary>
    public static IReadOnlyList<string> RuleClassViolations(Assembly assembly, string root)
    {
        var ruleNamespaces = $@"^{Regex.Escape(root)}\.(Features\.[^.]+\.Rules|Shared\.Rules|Shared\.Domain)(\.|$)";
        var result = Types.InAssembly(assembly)
            .That().ResideInNamespaceMatching(ruleNamespaces)
            .ShouldNot().HaveDependencyOnAny(ForbiddenInRules)
            .GetResult();
        return result.FailingTypeNames?.ToList() ?? [];
    }

    /// <summary>Rule (2): a feature folder references no other feature folder.</summary>
    public static IReadOnlyList<string> CrossFeatureViolations(Assembly assembly, string root)
    {
        var prefix = root + ".Features.";
        var features = FeatureNames(assembly, prefix);
        var failing = new List<string>();
        foreach (var feature in features)
        {
            var others = features.Where(f => f != feature).Select(f => prefix + f).ToArray();
            if (others.Length == 0) continue;
            var result = Types.InAssembly(assembly)
                .That().ResideInNamespaceMatching($@"^{Regex.Escape(prefix + feature)}(\.|$)")
                .ShouldNot().HaveDependencyOnAny(others)
                .GetResult();
            failing.AddRange(result.FailingTypeNames ?? []);
        }
        return failing;
    }

    private static List<string> FeatureNames(Assembly assembly, string prefix) =>
        assembly.GetTypes()
            .Select(t => t.Namespace)
            .Where(ns => ns is not null && ns.StartsWith(prefix, StringComparison.Ordinal))
            .Select(ns => ns![prefix.Length..].Split('.')[0])
            .Distinct()
            .ToList();
}
