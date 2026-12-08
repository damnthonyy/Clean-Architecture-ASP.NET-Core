using CleanArch.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace CleanArch.Api.ExceptionHandling;

/// <summary>Turns a use case <see cref="Result"/> into an HTTP response. The only place that maps errors to status codes.</summary>
public static class ResultExtensions
{
    /// <summary>204 No Content on success, problem details otherwise.</summary>
    public static IActionResult ToActionResult(this Result result) =>
        result.IsSuccess ? new NoContentResult() : ToProblem(result.Error);

    /// <summary>200 OK with the value on success (or <paramref name="onSuccess"/>), problem details otherwise.</summary>
    public static IActionResult ToActionResult<T>(this Result<T> result, Func<T, IActionResult> onSuccess = null) =>
        result.IsSuccess
            ? onSuccess?.Invoke(result.Value) ?? new OkObjectResult(result.Value)
            : ToProblem(result.Error);

    public static int ToStatusCode(this ErrorType type) => type switch
    {
        ErrorType.Validation => StatusCodes.Status400BadRequest,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown error type.")
    };

    private static ObjectResult ToProblem(Error error)
    {
        var status = error.Type.ToStatusCode();

        // RFC 9457 problem details; validation errors list the messages of each field, like ASP.NET Core's own.
        ProblemDetails problem = error.Fields is null
            ? new ProblemDetails()
            : new ValidationProblemDetails(error.Fields.ToDictionary(f => f.Key, f => f.Value));
        problem.Status = status;
        problem.Title = Titles[error.Type];
        problem.Detail = error.Message;

        return new ObjectResult(problem) { StatusCode = status, ContentTypes = { "application/problem+json" } };
    }

    private static readonly Dictionary<ErrorType, string> Titles = new()
    {
        [ErrorType.Validation] = "Validation failed",
        [ErrorType.Unauthorized] = "Unauthorized",
        [ErrorType.NotFound] = "Resource not found",
        [ErrorType.Conflict] = "Conflict",
    };
}
