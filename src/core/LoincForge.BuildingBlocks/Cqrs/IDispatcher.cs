using LoincForge.BuildingBlocks.Results;

namespace LoincForge.BuildingBlocks.Cqrs;

/// <summary>
/// Routes a command or query through the pipeline behaviors to its single handler.
/// </summary>
/// <remarks>
/// The public contract of the dispatcher and a documented extension point (root architecture rule:
/// an interface with one implementation needs one). It has a single in-house implementation on
/// purpose: endpoints, workers and tests depend on this contract, never on that class, so the
/// dispatcher can be replaced or wrapped as the core scales, for example to hand long-running
/// commands to a background worker, without changing any caller.
/// </remarks>
public interface IDispatcher
{
    Task<Result> SendAsync(ICommand command, CancellationToken cancellationToken);

    Task<Result<TValue>> SendAsync<TValue>(
        ICommand<TValue> command,
        CancellationToken cancellationToken
    );

    Task<Result<TValue>> QueryAsync<TValue>(
        IQuery<TValue> query,
        CancellationToken cancellationToken
    );
}
