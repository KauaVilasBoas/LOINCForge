using LoincForge.BuildingBlocks.Results;
using Xunit;

namespace LoincForge.UnitTests.Results;

public sealed class ResultTests
{
    private static readonly Error NotFound = new(
        "local_test.not_found",
        "The local test does not exist.",
        ErrorType.NotFound
    );

    [Fact]
    public void A_failed_result_carries_its_error()
    {
        var result = Result.Failure(NotFound);

        Assert.False(result.IsSuccess);
        Assert.Same(NotFound, result.Error);
    }

    [Fact]
    public void A_failed_result_with_a_value_type_carries_its_error_and_no_value()
    {
        Result<int> result = NotFound;

        Assert.False(result.IsSuccess);
        Assert.Same(NotFound, result.Error);
        Assert.Throws<InvalidOperationException>(() => result.Value);
    }

    [Fact]
    public void A_successful_result_carries_its_value_and_no_error()
    {
        Result<string> result = "29463-7";

        Assert.True(result.IsSuccess);
        Assert.Equal("29463-7", result.Value);
        Assert.Throws<InvalidOperationException>(() => result.Error);
    }

    [Fact]
    public void A_failure_without_an_error_is_a_bug()
    {
        Assert.Throws<ArgumentNullException>(() => Result.Failure(null!));
        Assert.Throws<ArgumentNullException>(() => Result<int>.Failure(null!));
    }

    [Fact]
    public void A_validation_error_lists_its_messages_per_field()
    {
        var error = Error.Validation(
            new Dictionary<string, string[]> { ["Name"] = ["Name is required."] }
        );

        Assert.Equal(ErrorType.Validation, error.Type);
        Assert.Equal(Error.ValidationCode, error.Code);
        Assert.Equal(["Name is required."], error.FieldErrors!["Name"]);
    }
}
