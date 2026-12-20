using CleanArch.Api.ExceptionHandling;
using CleanArch.Application.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace CleanArch.Api.UnitTests.ExceptionHandling;

public class ResultExtensionsTests
{
    [Fact]
    public void Success_IsNoContent() =>
        Assert.IsType<NoContentResult>(Result.Success().ToActionResult());

    [Fact]
    public void SuccessWithValue_IsOkWithTheValue()
    {
        var id = Guid.NewGuid();

        var ok = Assert.IsType<OkObjectResult>(Result<Guid>.Success(id).ToActionResult());

        Assert.Equal(id, ok.Value);
    }

    [Fact]
    public void SuccessWithValue_CanChooseItsOwnResponse()
    {
        var result = Result<string>.Success("file").ToActionResult(value => new ContentResult { Content = value });

        Assert.Equal("file", Assert.IsType<ContentResult>(result).Content);
    }

    [Theory]
    [InlineData(ErrorType.Validation, StatusCodes.Status400BadRequest, "Validation failed")]
    [InlineData(ErrorType.Unauthorized, StatusCodes.Status401Unauthorized, "Unauthorized")]
    [InlineData(ErrorType.NotFound, StatusCodes.Status404NotFound, "Resource not found")]
    [InlineData(ErrorType.Conflict, StatusCodes.Status409Conflict, "Conflict")]
    public void Failure_IsAProblem_WithTheMatchingStatus(ErrorType type, int status, string title)
    {
        var result = Result.Failure(new Error(type, "what went wrong")).ToActionResult();

        var problem = AssertProblem(result, status);
        Assert.Equal(title, problem.Title);
        Assert.Equal("what went wrong", problem.Detail);
        Assert.IsNotType<ValidationProblemDetails>(problem);
    }

    [Fact]
    public void FailureOfATypedResult_IsAProblemToo()
    {
        Result<Guid> result = Error.NotFound("Event", Guid.Empty);

        AssertProblem(result.ToActionResult(), StatusCodes.Status404NotFound);
    }

    [Fact]
    public void FieldErrors_AreListedPerField()
    {
        var error = Error.Validation(new Dictionary<string, string[]> { ["Name"] = ["Name is required."] });

        var problem = Assert.IsType<ValidationProblemDetails>(AssertProblem(Result.Failure(error).ToActionResult(), 400));

        Assert.Equal(["Name is required."], problem.Errors["Name"]);
    }

    [Fact]
    public void UnknownErrorType_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => ((ErrorType)99).ToStatusCode());

    private static ProblemDetails AssertProblem(IActionResult result, int status)
    {
        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(status, objectResult.StatusCode);
        Assert.Equal(["application/problem+json"], objectResult.ContentTypes);
        var problem = Assert.IsAssignableFrom<ProblemDetails>(objectResult.Value);
        Assert.Equal(status, problem.Status);
        return problem;
    }
}
