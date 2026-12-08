using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace CleanArch.Api.ExceptionHandling;

/// <summary>
/// Handles the unexpected only: expected refusals are results, not exceptions (ADR 0005).
/// Logs the exception and returns a 500 problem details response without its message.
/// Registered with <c>AddExceptionHandler</c> and invoked by <c>UseExceptionHandler</c>.
/// </summary>
public sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        logger.LogError(exception, "Unhandled exception: {Message}", exception.Message);

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                // Never leak internal exception messages.
                Title = "An unexpected error occurred",
                Instance = httpContext.Request.Path
            }
        });
    }
}
