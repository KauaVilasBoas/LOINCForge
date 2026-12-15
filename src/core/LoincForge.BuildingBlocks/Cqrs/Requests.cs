using LoincForge.BuildingBlocks.Results;

namespace LoincForge.BuildingBlocks.Cqrs;

/// <summary>
/// Anything the dispatcher can route. <typeparamref name="TResult"/> is the full response type,
/// always a <see cref="Result"/> or <see cref="Result{TValue}"/> for the requests below.
/// </summary>
public interface IRequest<TResult>;

/// <summary>Changes one aggregate and returns no value.</summary>
public interface ICommand : IRequest<Result>;

/// <summary>Changes one aggregate and returns a small value, such as the id of what it created.</summary>
public interface ICommand<TValue> : IRequest<Result<TValue>>;

/// <summary>Reads a projection without changing state.</summary>
public interface IQuery<TValue> : IRequest<Result<TValue>>;
