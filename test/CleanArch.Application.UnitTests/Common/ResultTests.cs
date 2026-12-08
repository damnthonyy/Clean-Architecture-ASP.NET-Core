using CleanArch.Application.Common;
using FluentValidation.Results;

namespace CleanArch.Application.UnitTests.Common;

public class ResultTests
{
    [Fact]
    public void Success_HasNoError()
    {
        var result = Result.Success();

        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.Null(result.Error);
    }

    [Fact]
    public void Error_ConvertsToAFailedResult()
    {
        Result result = Error.NotFound("Event", 42);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
        Assert.Equal("Event 42 was not found.", result.Error.Message);
    }

    [Fact]
    public void Value_ConvertsToASuccessfulResult()
    {
        Result<int> result = 7;

        Assert.True(result.IsSuccess);
        Assert.Equal(7, result.Value);
    }

    [Fact]
    public void Value_OfAFailedResult_Throws()
    {
        Result<int> result = Error.Conflict("taken");

        var ex = Assert.Throws<InvalidOperationException>(() => result.Value);
        Assert.Contains("taken", ex.Message);
    }

    [Fact]
    public void Failure_RequiresAnError()
    {
        Assert.Throws<ArgumentNullException>(() => Result.Failure(null));
        Assert.Throws<ArgumentNullException>(() => Result<int>.Failure(null));
    }

    [Fact]
    public void ValidationResult_BecomesAValidationError_GroupedByField()
    {
        var validation = new ValidationResult(
        [
            new ValidationFailure("Name", "Name is required."),
            new ValidationFailure("Name", "Name is too short."),
            new ValidationFailure("Date", "Date must be in the future."),
        ]);

        var error = validation.ToError();

        Assert.Equal(ErrorType.Validation, error.Type);
        Assert.Equal(["Name is required.", "Name is too short."], error.Fields["Name"]);
        Assert.Equal(["Date must be in the future."], error.Fields["Date"]);
    }
}
