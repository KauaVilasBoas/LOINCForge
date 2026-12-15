using LoincForge.BuildingBlocks.Cqrs;
using LoincForge.BuildingBlocks.Results;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace LoincForge.UnitTests.Cqrs;

public sealed class DispatcherTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_command_runs_its_own_handler()
    {
        var (dispatcher, calls) = Build();

        var result = await dispatcher.SendAsync(new Ping(), Ct);

        Assert.True(result.IsSuccess);
        Assert.Equal(["ping handler"], calls);
    }

    [Fact]
    public async Task A_command_with_a_value_returns_its_handler_value()
    {
        var (dispatcher, _) = Build();

        var result = await dispatcher.SendAsync(new DoubleNumber(21), Ct);

        Assert.Equal(42, result.Value);
    }

    [Fact]
    public async Task A_query_runs_its_own_handler()
    {
        var (dispatcher, _) = Build();

        var result = await dispatcher.QueryAsync(new GetGreeting("Ana"), Ct);

        Assert.Equal("Hello, Ana", result.Value);
    }

    [Fact]
    public async Task The_handler_runs_inside_the_pipeline_behaviors_in_registration_order()
    {
        var (dispatcher, calls) = Build(services =>
            services
                .AddScoped<IPipelineBehavior<Ping, Result>>(sp => new Recording(
                    "first",
                    sp.GetRequiredService<Calls>()
                ))
                .AddScoped<IPipelineBehavior<Ping, Result>>(sp => new Recording(
                    "second",
                    sp.GetRequiredService<Calls>()
                ))
        );

        await dispatcher.SendAsync(new Ping(), Ct);

        Assert.Equal(
            ["first: before", "second: before", "ping handler", "second: after", "first: after"],
            calls
        );
    }

    [Fact]
    public async Task A_behavior_can_short_circuit_the_rest_of_the_pipeline()
    {
        var (dispatcher, calls) = Build(services =>
            services
                .AddScoped<IPipelineBehavior<Ping, Result>, Forbid>()
                .AddScoped<IPipelineBehavior<Ping, Result>>(sp => new Recording(
                    "after forbid",
                    sp.GetRequiredService<Calls>()
                ))
        );

        var result = await dispatcher.SendAsync(new Ping(), Ct);

        Assert.Equal(ErrorType.Forbidden, result.Error.Type);
        Assert.Empty(calls);
    }

    [Fact]
    public async Task A_missing_handler_throws_naming_the_request_type()
    {
        var (dispatcher, _) = Build();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            dispatcher.SendAsync(new Unhandled(), Ct)
        );

        Assert.Contains(typeof(Unhandled).FullName!, exception.Message);
    }

    [Fact]
    public async Task A_validation_failure_returns_an_error_without_calling_the_handler()
    {
        var (dispatcher, calls) = Build();

        var result = await dispatcher.SendAsync(new Rename(""), Ct);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Equal(["Name"], result.Error.FieldErrors!.Keys);
        Assert.Empty(calls);
    }

    [Fact]
    public async Task A_validation_failure_on_a_query_returns_a_failed_result_of_its_type()
    {
        var (dispatcher, _) = Build();

        var result = await dispatcher.QueryAsync(new GetGreeting(""), Ct);

        Assert.False(result.IsSuccess);
        Assert.Equal(["Name"], result.Error.FieldErrors!.Keys);
    }

    [Fact]
    public async Task A_valid_request_reaches_the_handler()
    {
        var (dispatcher, calls) = Build();

        var result = await dispatcher.SendAsync(new Rename("Glucose"), Ct);

        Assert.True(result.IsSuccess);
        Assert.Equal(["rename handler"], calls);
    }

    [Fact]
    public async Task The_cancellation_token_reaches_the_handler()
    {
        var (dispatcher, _) = Build();
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(Ct);

        var result = await dispatcher.QueryAsync(new EchoToken(), cancellation.Token);

        Assert.Equal(cancellation.Token, result.Value);
    }

    [Fact]
    public void A_second_handler_for_the_same_request_fails_at_registration()
    {
        var services = new ServiceCollection().AddScoped<IRequestHandler<Ping, Result>>(
            _ => new PingHandler(new Calls())
        );

        var exception = Assert.Throws<InvalidOperationException>(() =>
            services.AddDispatcher(typeof(DispatcherTests).Assembly)
        );

        Assert.Contains(typeof(Ping).FullName!, exception.Message);
    }

    [Fact]
    public void Adding_the_dispatcher_twice_adds_no_registration_twice()
    {
        var assembly = typeof(DispatcherTests).Assembly;
        var once = new ServiceCollection().AddDispatcher(assembly);
        var twice = new ServiceCollection().AddDispatcher(assembly).AddDispatcher(assembly);

        // Compared by registration, not by dispatch: the validation behavior short-circuits the
        // pipeline, so a duplicated behavior would not show in a dispatch result.
        Assert.Equal(Registrations(once), Registrations(twice));
    }

    private static IEnumerable<(Type Service, Type? Implementation)> Registrations(
        IServiceCollection services
    ) => services.Select(descriptor => (descriptor.ServiceType, descriptor.ImplementationType));

    [Fact]
    public async Task A_request_that_is_a_command_with_and_without_a_value_dispatches_both_ways()
    {
        var (dispatcher, _) = Build();

        var withoutValue = await dispatcher.SendAsync((ICommand)new CountAndPing(), Ct);
        var withValue = await dispatcher.SendAsync<int>(new CountAndPing(), Ct);

        Assert.True(withoutValue.IsSuccess);
        Assert.Equal(1, withValue.Value);
    }

    private static (IDispatcher Dispatcher, Calls Calls) Build(
        Action<IServiceCollection>? configure = null
    )
    {
        var services = new ServiceCollection()
            .AddSingleton(typeof(ILogger<>), typeof(NullLogger<>))
            .AddSingleton<Calls>()
            .AddDispatcher(typeof(DispatcherTests).Assembly);
        configure?.Invoke(services);

        var scope = services.BuildServiceProvider(validateScopes: true).CreateScope();
        return (
            scope.ServiceProvider.GetRequiredService<IDispatcher>(),
            scope.ServiceProvider.GetRequiredService<Calls>()
        );
    }

    private sealed class Calls : List<string>;

    private sealed record Ping : ICommand;

    private sealed class PingHandler(Calls calls) : ICommandHandler<Ping>
    {
        public Task<Result> HandleAsync(Ping request, CancellationToken cancellationToken)
        {
            calls.Add("ping handler");
            return Task.FromResult(Result.Success());
        }
    }

    private sealed record DoubleNumber(int Number) : ICommand<int>;

    private sealed class DoubleNumberHandler : ICommandHandler<DoubleNumber, int>
    {
        public Task<Result<int>> HandleAsync(
            DoubleNumber request,
            CancellationToken cancellationToken
        ) => Task.FromResult<Result<int>>(request.Number * 2);
    }

    private sealed record GetGreeting(string Name) : IQuery<string>;

    private sealed class GetGreetingValidator : IValidator<GetGreeting>
    {
        public IEnumerable<FieldError> Validate(GetGreeting request) => NameRequired(request.Name);
    }

    private sealed class GetGreetingHandler : IQueryHandler<GetGreeting, string>
    {
        public Task<Result<string>> HandleAsync(
            GetGreeting request,
            CancellationToken cancellationToken
        ) => Task.FromResult<Result<string>>($"Hello, {request.Name}");
    }

    private sealed record Rename(string Name) : ICommand;

    private sealed class RenameValidator : IValidator<Rename>
    {
        public IEnumerable<FieldError> Validate(Rename request) => NameRequired(request.Name);
    }

    private sealed class RenameHandler(Calls calls) : ICommandHandler<Rename>
    {
        public Task<Result> HandleAsync(Rename request, CancellationToken cancellationToken)
        {
            calls.Add("rename handler");
            return Task.FromResult(Result.Success());
        }
    }

    private static IEnumerable<FieldError> NameRequired(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            yield return new FieldError("Name", "Name is required.");
        }
    }

    private sealed record EchoToken : IQuery<CancellationToken>;

    private sealed class EchoTokenHandler : IQueryHandler<EchoToken, CancellationToken>
    {
        public Task<Result<CancellationToken>> HandleAsync(
            EchoToken request,
            CancellationToken cancellationToken
        ) => Task.FromResult<Result<CancellationToken>>(cancellationToken);
    }

    private sealed record Unhandled : ICommand;

    private sealed record CountAndPing : ICommand, ICommand<int>;

    private sealed class CountAndPingHandler
        : ICommandHandler<CountAndPing>,
            ICommandHandler<CountAndPing, int>
    {
        Task<Result> IRequestHandler<CountAndPing, Result>.HandleAsync(
            CountAndPing request,
            CancellationToken cancellationToken
        ) => Task.FromResult(Result.Success());

        Task<Result<int>> IRequestHandler<CountAndPing, Result<int>>.HandleAsync(
            CountAndPing request,
            CancellationToken cancellationToken
        ) => Task.FromResult<Result<int>>(1);
    }

    private sealed class Recording(string name, Calls calls) : IPipelineBehavior<Ping, Result>
    {
        public async Task<Result> HandleAsync(
            Ping request,
            Func<Task<Result>> next,
            CancellationToken cancellationToken
        )
        {
            calls.Add($"{name}: before");
            var result = await next();
            calls.Add($"{name}: after");
            return result;
        }
    }

    private sealed class Forbid : IPipelineBehavior<Ping, Result>
    {
        public Task<Result> HandleAsync(
            Ping request,
            Func<Task<Result>> next,
            CancellationToken cancellationToken
        ) => Task.FromResult(Result.Failure(new Error("forbidden", "No.", ErrorType.Forbidden)));
    }
}
