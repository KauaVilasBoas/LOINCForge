using LoincForge.BuildingBlocks.Results;

namespace LoincForge.BuildingBlocks.Cqrs;

/// <summary>
/// Runs every <see cref="IValidator{TRequest}"/> for the request. On failure it returns a
/// validation <see cref="Error"/> and the handler is never called. Every request returns a
/// <see cref="Result"/> or <see cref="Result{TValue}"/>, so the constraint always holds.
/// </summary>
internal sealed class ValidationBehavior<TRequest, TResult>(
    IEnumerable<IValidator<TRequest>> validators
) : IPipelineBehavior<TRequest, TResult>
    where TRequest : IRequest<TResult>
    where TResult : IFailureFactory<TResult>
{
    public Task<TResult> HandleAsync(
        TRequest request,
        Func<Task<TResult>> next,
        CancellationToken cancellationToken
    )
    {
        var failures = validators.SelectMany(validator => validator.Validate(request)).ToList();
        if (failures.Count == 0)
        {
            return next();
        }

        var fieldErrors = failures
            .GroupBy(failure => failure.Field)
            .ToDictionary(group => group.Key, group => group.Select(f => f.Message).ToArray());
        return Task.FromResult(TResult.Failure(Error.Validation(fieldErrors)));
    }
}
