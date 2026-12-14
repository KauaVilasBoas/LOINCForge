namespace LoincForge.BuildingBlocks.Cqrs;

/// <summary>
/// Checks the shape of a request before its handler runs: required fields, lengths, formats.
/// Business invariants stay in the aggregate. Registered by
/// <see cref="DispatcherServiceCollectionExtensions.AddDispatcher"/>.
/// </summary>
public interface IValidator<in TRequest>
{
    /// <summary>Every problem found; nothing when the request is valid.</summary>
    IEnumerable<FieldError> Validate(TRequest request);
}

/// <summary>One problem with one input field.</summary>
public sealed record FieldError(string Field, string Message);
