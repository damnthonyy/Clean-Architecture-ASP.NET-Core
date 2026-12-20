using System.Text.Json;
using CleanArch.Api.ExceptionHandling;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;

namespace CleanArch.Api.UnitTests.ExceptionHandling;

public class GlobalExceptionHandlerTests
{
    [Fact]
    public async Task AnyException_IsLogged_AndReturns500_WithoutLeakingItsMessage()
    {
        var services = new ServiceCollection().AddLogging().AddProblemDetails().BuildServiceProvider();
        var context = new DefaultHttpContext { RequestServices = services };
        context.Request.Path = "/api/v1/events";
        context.Response.Body = new MemoryStream();
        var logger = new Mock<ILogger<GlobalExceptionHandler>>();
        var exception = new InvalidOperationException("connection string secret");

        var handled = await new GlobalExceptionHandler(services.GetRequiredService<IProblemDetailsService>(), logger.Object)
            .TryHandleAsync(context, exception, TestContext.Current.CancellationToken);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
        Assert.Equal("application/problem+json", context.Response.ContentType);

        context.Response.Body.Position = 0;
        var body = await JsonSerializer.DeserializeAsync<JsonElement>(context.Response.Body, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal("An unexpected error occurred", body.GetProperty("title").GetString());
        Assert.Equal("/api/v1/events", body.GetProperty("instance").GetString());
        Assert.False(body.TryGetProperty("detail", out _));
        Assert.DoesNotContain("secret", body.GetRawText());

        logger.Verify(l => l.Log(
            LogLevel.Error,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            exception,
            It.IsAny<Func<It.IsAnyType, Exception, string>>()), Times.Once);
    }
}
