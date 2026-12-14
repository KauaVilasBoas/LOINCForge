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

    // The dispatcher lives in BuildingBlocks, which Domain references, so it is named explicitly:
    // the domain holds aggregates and value objects, not commands and handlers.
    [Fact]
    public void Domain_depends_only_on_BuildingBlocks_and_not_on_the_dispatcher() =>
        AssertNoDependency(
            typeof(Domain.AssemblyMarker).Assembly,
            "LoincForge.BuildingBlocks.Cqrs",
            "LoincForge.Application",
            "LoincForge.Infrastructure",
            "LoincForge.Api",
            EfCore,
            AspNetCore,
            Firely
        );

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

    private static void AssertNoDependency(Assembly assembly, params string[] forbidden)
    {
        var result = Types
            .InAssembly(assembly)
            .Should()
            .NotHaveDependencyOnAny(forbidden)
            .GetResult();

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
