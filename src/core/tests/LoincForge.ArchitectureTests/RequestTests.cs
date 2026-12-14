using LoincForge.BuildingBlocks.Cqrs;
using Xunit;

namespace LoincForge.ArchitectureTests;

public sealed class RequestTests
{
    // The dispatcher finds a request's handler and validators by its exact type, so a request
    // derived from another one would miss the base request's handler and validators.
    [Fact]
    public void Commands_and_queries_are_sealed()
    {
        var unsealed = typeof(Application.AssemblyMarker)
            .Assembly.GetTypes()
            .Where(type => type.IsClass && !type.IsSealed && IsRequest(type))
            .Select(type => type.FullName);

        Assert.Empty(unsealed);
    }

    private static bool IsRequest(Type type) =>
        type.GetInterfaces()
            .Any(contract =>
                contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IRequest<>)
            );
}
