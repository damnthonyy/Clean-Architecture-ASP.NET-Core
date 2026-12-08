using CleanArch.Api.Account;
using CleanArch.Api.Configuration;
using CleanArch.Api.Controllers;
using CleanArch.Application.Contracts.Persistence;
using CleanArch.Domain.Common;
using CleanArch.Domain.Services.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Moq;

namespace CleanArch.Api.UnitTests.Controllers;

public class AccountControllerTests
{
    private readonly Mock<IAuthenticationService> _auth = new();
    private readonly DefaultHttpContext _httpContext = new();
    private readonly AccountController _controller;

    private const string ConfiguredApiUrl = "https://api.example.com";

    public AccountControllerTests()
    {
        _httpContext.Request.Scheme = "https";
        _httpContext.Request.Host = new HostString("api.example.com");
        _controller = new AccountController(
            _auth.Object,
            Options.Create(new PublicUrlSettings { Api = ConfiguredApiUrl + "/" }))
        {
            ControllerContext = new ControllerContext { HttpContext = _httpContext }
        };
    }

    [Fact]
    public async Task Authenticate_ReturnsOkWithServiceResponse()
    {
        var request = new AuthenticationRequest { Email = "a@b.c", Password = "p" };
        var response = new BaseResponse<AuthenticationResponse>(new AuthenticationResponse { JWToken = "jwt" });
        _auth.Setup(a => a.AuthenticateAsync(request)).ReturnsAsync(response);

        var result = await _controller.AuthenticateAsync(request);

        Assert.Same(response, Assert.IsType<OkObjectResult>(result).Value);
    }

    [Fact]
    public async Task Register_UsesConfiguredApiUrl_AndIgnoresClientHeaders()
    {
        _httpContext.Request.Headers.Origin = "https://attacker.example";
        _httpContext.Request.Host = new HostString("attacker.example");
        var request = new RegistrationRequest();

        await _controller.RegisterAsync(request);

        _auth.Verify(a => a.RegisterAsync(request, ConfiguredApiUrl), Times.Once);
    }

    [Fact]
    public async Task ConfirmEmail_ForwardsUserIdAndCode()
    {
        var response = new BaseResponse<string>("user-1", "ok");
        _auth.Setup(a => a.ConfirmEmailAsync("user-1", "code")).ReturnsAsync(response);

        var result = await _controller.ConfirmEmailAsync("user-1", "code");

        Assert.Same(response, Assert.IsType<OkObjectResult>(result).Value);
    }

    [Fact]
    public async Task ForgotPassword_ReturnsOk_AndPassesConfiguredApiUrl()
    {
        _httpContext.Request.Headers.Origin = "https://attacker.example";
        var request = new ForgotPasswordRequest { Email = "a@b.c" };

        var result = await _controller.ForgotPassword(request);

        Assert.IsType<OkResult>(result);
        _auth.Verify(a => a.ForgotPassword(request, ConfiguredApiUrl), Times.Once);
    }

    [Fact]
    public async Task ResetPassword_ReturnsOkWithServiceResponse()
    {
        var request = new ResetPasswordRequest { Email = "a@b.c" };
        var response = new BaseResponse<string>("a@b.c", "reset");
        _auth.Setup(a => a.ResetPassword(request)).ReturnsAsync(response);

        var result = await _controller.ResetPassword(request);

        Assert.Same(response, Assert.IsType<OkObjectResult>(result).Value);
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
