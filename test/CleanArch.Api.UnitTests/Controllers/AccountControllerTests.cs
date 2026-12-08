using CleanArch.Api.Account;
using CleanArch.Api.Configuration;
using CleanArch.Api.Controllers;
using CleanArch.Api.Services;
using CleanArch.Application.CQRS;
using CleanArch.Application.Features.Account.Commands.Authenticate;
using CleanArch.Application.Features.Account.Commands.ConfirmEmail;
using CleanArch.Application.Features.Account.Commands.ForgotPassword;
using CleanArch.Application.Features.Account.Commands.Register;
using CleanArch.Application.Features.Account.Commands.ResetPassword;
using CleanArch.Domain.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using Moq;

namespace CleanArch.Api.UnitTests.Controllers;

public class AccountControllerTests
{
    private readonly Mock<IDispatcher> _dispatcher = new();
    private readonly AccountController _controller;

    public AccountControllerTests() => _controller = new AccountController(_dispatcher.Object);

    [Fact]
    public async Task Authenticate_ReturnsOkWithTheUseCaseResponse()
    {
        var command = new AuthenticateCommand { Email = "a@b.c", Password = "p" };
        var response = new BaseResponse<AuthenticateResponse>(new AuthenticateResponse { JWToken = "jwt" });
        _dispatcher.Setup(d => d.Send(command, It.IsAny<CancellationToken>())).ReturnsAsync(response);

        var result = await _controller.AuthenticateAsync(command);

        Assert.Same(response, Assert.IsType<OkObjectResult>(result).Value);
    }

    [Fact]
    public async Task Register_ReturnsOkWithTheUseCaseResponse()
    {
        var command = new RegisterCommand();
        var response = new BaseResponse<string>("user-1", "registered");
        _dispatcher.Setup(d => d.Send(command, It.IsAny<CancellationToken>())).ReturnsAsync(response);

        var result = await _controller.RegisterAsync(command);

        Assert.Same(response, Assert.IsType<OkObjectResult>(result).Value);
    }

    [Fact]
    public async Task ConfirmEmail_BuildsTheCommandFromTheQueryString()
    {
        var response = new BaseResponse<string>("user-1", "ok");
        _dispatcher.Setup(d => d.Send(It.Is<ConfirmEmailCommand>(c => c.UserId == "user-1" && c.Code == "code"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        var result = await _controller.ConfirmEmailAsync("user-1", "code");

        Assert.Same(response, Assert.IsType<OkObjectResult>(result).Value);
    }

    [Fact]
    public async Task ForgotPassword_ReturnsOk()
    {
        var command = new ForgotPasswordCommand { Email = "a@b.c" };

        var result = await _controller.ForgotPassword(command);

        Assert.IsType<OkResult>(result);
        _dispatcher.Verify(d => d.Send(command, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ResetPassword_ReturnsOkWithTheUseCaseResponse()
    {
        var command = new ResetPasswordCommand { Email = "a@b.c" };
        var response = new BaseResponse<string>("a@b.c", "reset");
        _dispatcher.Setup(d => d.Send(command, It.IsAny<CancellationToken>())).ReturnsAsync(response);

        var result = await _controller.ResetPassword(command);

        Assert.Same(response, Assert.IsType<OkObjectResult>(result).Value);
    }
}

public class AccountLinksTests
{
    [Fact]
    public void EmailConfirmation_UsesTheConfiguredApiUrl_AndEncodesTheValues()
    {
        // Built from configuration only: no HttpContext, so the Origin and Host headers cannot be used.
        var links = new AccountLinks(Options.Create(new PublicUrlSettings { Api = "https://api.example.com/" }));

        var link = new Uri(links.EmailConfirmation("user 1", "a+b/c="));
        var query = QueryHelpers.ParseQuery(link.Query);

        Assert.Equal("https://api.example.com/api/account/confirm-email/", link.GetLeftPart(UriPartial.Path));
        Assert.Equal("user 1", query["userId"]);
        Assert.Equal("a+b/c=", query["code"]);
    }
}

public class MetaControllerTests
{
    [Fact]
    public void Info_ReturnsVersionAndLastUpdate()
    {
        var result = new MetaController().Info();

        var text = Assert.IsType<string>(Assert.IsType<OkObjectResult>(result.Result).Value);
        Assert.StartsWith("Version: ", text);
        Assert.Contains("Last Updated: ", text);
    }
}

public class PublicUrlSettingsTests
{
    [Theory]
    [InlineData("https://api.example.com", true)]
    [InlineData("http://localhost:8080", true)]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("api.example.com", false)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("ftp://api.example.com", false)]
    public void IsValid_AcceptsOnlyAbsoluteHttpUrls(string api, bool expected)
    {
        Assert.Equal(expected, PublicUrlSettings.IsValid(new PublicUrlSettings { Api = api }));
    }
}
