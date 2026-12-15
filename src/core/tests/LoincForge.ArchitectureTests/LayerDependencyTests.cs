using System.Reflection;
using NetArchTest.Rules;
using Xunit;

namespace LoincForge.ArchitectureTests;

// NetArchTest inspects type-level dependencies, so a rule fails as soon as a type uses a forbidden
// namespace. ADR 002: Domain <- Application <- Infrastructure and Api.
public sealed class LayerDependencyTests
{
    private const string EfCore = "Microsoft.EntityFrameworkCore";
    private const string AspNetCore = "Microsoft.AspNetCore";
    private const string Firely = "Hl7.Fhir";

    [Fact]
    public void BuildingBlocks_depends_on_no_LoincForge_project_EF_Core_or_ASP_NET_Core() =>
        AssertNoDependency(
            typeof(BuildingBlocks.AssemblyMarker).Assembly,
            "LoincForge.Domain",
            "LoincForge.Application",
            "LoincForge.Infrastructure",
            "LoincForge.Api",
            EfCore,
            AspNetCore
        );

    // An allow list, not a deny list: BuildingBlocks brings logging and DI packages along
    // transitively, and a deny list would let a Domain type take an ILogger. The domain holds
    // aggregates and value objects, not commands, handlers or infrastructure.
    [Fact]
    public void Domain_depends_only_on_System_and_BuildingBlocks_results()
    {
        var result = Types
            .InAssembly(typeof(Domain.AssemblyMarker).Assembly)
            .Should()
            .OnlyHaveDependencyOn(
                "System",
                "LoincForge.Domain",
                "LoincForge.BuildingBlocks.Results"
            )
            .GetResult();

        AssertSuccessful(typeof(Domain.AssemblyMarker).Assembly, result);
    }

    [Fact]
    public void Application_does_not_depend_on_Infrastructure_Api_EF_Core_ASP_NET_Core_or_Firely() =>
        AssertNoDependency(
            typeof(Application.AssemblyMarker).Assembly,
            "LoincForge.Infrastructure",
            "LoincForge.Api",
            EfCore,
            AspNetCore,
            Firely
        );

    [Fact]
    public void Infrastructure_does_not_depend_on_Api() =>
        AssertNoDependency(typeof(Infrastructure.AssemblyMarker).Assembly, "LoincForge.Api");

    // The hosting code stays at the edge: only the Api uses ServiceDefaults, nothing uses the AppHost,
    // and no inner layer takes Aspire or OpenTelemetry. Checked on the compiled references, which name
    // every assembly a layer actually uses.
    [Theory]
    [InlineData("Domain")]
    [InlineData("Application")]
    [InlineData("Infrastructure")]
    public void An_inner_layer_references_no_hosting_assembly(string layer)
    {
        var references = InnerLayers[layer]
            .GetReferencedAssemblies()
            .Select(reference => reference.Name!)
            .Where(name =>
                HostingAssemblies.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal))
            )
            .ToList();

        Assert.True(
            references.Count == 0,
            $"LoincForge.{layer} references {string.Join(", ", references)}"
        );
    }

    private static readonly string[] HostingAssemblies =
    [
        "LoincForge.ServiceDefaults",
        "LoincForge.AppHost",
        "Aspire.",
        "OpenTelemetry",
    ];

    private static readonly Dictionary<string, Assembly> InnerLayers = new()
    {
        ["Domain"] = typeof(Domain.AssemblyMarker).Assembly,
        ["Application"] = typeof(Application.AssemblyMarker).Assembly,
        ["Infrastructure"] = typeof(Infrastructure.AssemblyMarker).Assembly,
    };

    private static void AssertNoDependency(Assembly assembly, params string[] forbidden)
    {
        var result = Types
            .InAssembly(assembly)
            .Should()
            .NotHaveDependencyOnAny(forbidden)
            .GetResult();

        AssertSuccessful(assembly, result);
    }

    private static void AssertSuccessful(Assembly assembly, NetArchTest.Rules.TestResult result)
    {
        // An empty assembly would pass every rule, so the rule must have something to check.
        Assert.NotEmpty(result.SelectedTypesForTesting);
        Assert.True(
            result.IsSuccessful,
            $"{assembly.GetName().Name} has forbidden dependencies: "
                + string.Join(
                    "; ",
                    result.FailingTypes.Select(type => $"{type.FullName} ({type.Explanation})")
                )
        );
    }
}
