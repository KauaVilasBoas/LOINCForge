using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace LoincForge.BuildingBlocks.Cqrs;

public static class DispatcherServiceCollectionExtensions
{
    /// <summary>
    /// Registers the dispatcher, the built-in behaviors and every handler and validator found in
    /// <paramref name="assemblies"/>. Scans once, at startup. Behaviors registered after this call
    /// run inside logging and validation, in the order they are registered. Calling it again adds
    /// nothing twice; a request with two different handlers throws.
    /// </summary>
    public static IServiceCollection AddDispatcher(
        this IServiceCollection services,
        params Assembly[] assemblies
    )
    {
        services.TryAddScoped<IDispatcher, Dispatcher>();
        services.TryAddEnumerable(
            ServiceDescriptor.Scoped(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>))
        );
        services.TryAddEnumerable(
            ServiceDescriptor.Scoped(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>))
        );

        var implementations = assemblies
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => type is { IsClass: true, IsAbstract: false, IsGenericType: false });

        foreach (var implementation in implementations)
        {
            foreach (var contract in implementation.GetInterfaces())
            {
                AddHandlerOrValidator(services, contract, implementation);
            }
        }

        return services;
    }

    private static void AddHandlerOrValidator(
        IServiceCollection services,
        Type contract,
        Type implementation
    )
    {
        if (!contract.IsGenericType)
        {
            return;
        }

        var definition = contract.GetGenericTypeDefinition();
        if (definition == typeof(IValidator<>))
        {
            services.TryAddEnumerable(ServiceDescriptor.Scoped(contract, implementation));
            return;
        }

        if (definition == typeof(IRequestHandler<,>))
        {
            AddSingleHandler(services, contract, implementation);
        }
    }

    // The dispatcher resolves one handler per request; with two, the last registered would win in
    // silence, so a second one is a startup error.
    private static void AddSingleHandler(
        IServiceCollection services,
        Type contract,
        Type implementation
    )
    {
        var existing = services.FirstOrDefault(descriptor => descriptor.ServiceType == contract);
        if (existing is null)
        {
            services.AddScoped(contract, implementation);
            return;
        }

        if (existing.ImplementationType == implementation)
        {
            return;
        }

        throw new InvalidOperationException(
            $"Request type '{contract.GenericTypeArguments[0].FullName}' already has a handler; "
                + $"'{implementation.FullName}' would be a second one."
        );
    }
}
