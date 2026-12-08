using CleanArch.Application.Contracts.Identity;
using CleanArch.Application.Contracts.Infrastructure;
using CleanArch.Application.Exceptions;
using CleanArch.Application.Features.Account.Commands.Authenticate;
using CleanArch.Application.Features.Account.Commands.ConfirmEmail;
using CleanArch.Application.Features.Account.Commands.ForgotPassword;
using CleanArch.Application.Features.Account.Commands.Register;
using CleanArch.Application.Features.Account.Commands.ResetPassword;
using CleanArch.Domain.Enum;
using CleanArch.Domain.Services.Mail;
using Microsoft.FeatureManagement;
using Moq;

namespace CleanArch.Application.UnitTests.Features.Account;

public class AuthenticateCommandHandlerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly Mock<IAccountStore> _accounts = new();
    private readonly Mock<IAccessTokenIssuer> _tokens = new();
    private readonly AuthenticateCommandHandler _handler;

    public AuthenticateCommandHandlerTests() => _handler = new(_accounts.Object, _tokens.Object);

    private static AuthenticateCommand Command() => new() { Email = "a@b.c", Password = "Password@123" };

    [Fact]
    public async Task ValidCredentials_ReturnAccountAndToken()
    {
        var account = new UserAccount("user-1", "alice", "a@b.c", EmailConfirmed: true, ["Basic"]);
        _accounts.Setup(a => a.CheckPasswordAsync("a@b.c", "Password@123")).ReturnsAsync(account);
        _tokens.Setup(t => t.Issue(account)).Returns("jwt");

        var response = await _handler.Handle(Command(), Ct);

        Assert.True(response.Success);
        Assert.Equal("Authenticated alice", response.Message);
        Assert.Equal("user-1", response.Data.Id);
        Assert.Equal("alice", response.Data.UserName);
        Assert.Equal("a@b.c", response.Data.Email);
        Assert.Equal(["Basic"], response.Data.Roles);
        Assert.True(response.Data.IsVerified);
        Assert.Equal("jwt", response.Data.JWToken);
    }

    [Fact]
    public async Task RefusedCredentials_ThrowUnauthorized_WithAGenericMessage()
    {
        // The store returns null alike for an unknown email, a wrong password and a locked account.
        _accounts.Setup(a => a.CheckPasswordAsync(It.IsAny<string>(), It.IsAny<string>())).ReturnsAsync((UserAccount)null);

        var ex = await Assert.ThrowsAsync<UnauthorizedException>(() => _handler.Handle(Command(), Ct));

        Assert.Equal(AuthenticateCommandHandler.InvalidCredentials, ex.Message);
        Assert.DoesNotContain("a@b.c", ex.Message);
        _tokens.Verify(t => t.Issue(It.IsAny<UserAccount>()), Times.Never);
    }

    [Fact]
    public async Task UnconfirmedEmail_ThrowsUnauthorized_WithoutIssuingAToken()
    {
        _accounts.Setup(a => a.CheckPasswordAsync(It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(new UserAccount("user-1", "alice", "a@b.c", EmailConfirmed: false, []));

        var ex = await Assert.ThrowsAsync<UnauthorizedException>(() => _handler.Handle(Command(), Ct));

        Assert.Equal(AuthenticateCommandHandler.EmailNotConfirmed, ex.Message);
        _tokens.Verify(t => t.Issue(It.IsAny<UserAccount>()), Times.Never);
    }
}

public class RegisterCommandHandlerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly Mock<IAccountStore> _accounts = new();
    private readonly Mock<IAccountLinks> _links = new();
    private readonly Mock<IEmailService> _email = new();
    private readonly Mock<IFeatureManager> _features = new();
    private readonly RegisterCommandHandler _handler;

    public RegisterCommandHandlerTests()
    {
        _accounts.Setup(a => a.CreateAsync(It.IsAny<NewAccount>(), It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(AccountCreation.Created("user-1"));
        _accounts.Setup(a => a.GenerateEmailConfirmationCodeAsync("user-1")).ReturnsAsync("code");
        _links.Setup(l => l.EmailConfirmation("user-1", "code")).Returns("https://api.test/confirm?u=1");
        _handler = new(_accounts.Object, _links.Object, _email.Object, _features.Object);
    }

    private static RegisterCommand Command() => new()
    {
        FirstName = "Alice",
        LastName = "Smith",
        Email = "alice@example.com",
        UserName = "alice1",
        Password = "Password@123"
    };

    [Fact]
    public async Task NewUser_IsCreatedAsBasic_AndGetsTheConfirmationLink()
    {
        var response = await _handler.Handle(Command(), Ct);

        Assert.Equal("user-1", response.Data);
        Assert.Contains("https://api.test/confirm?u=1", response.Message);
        _accounts.Verify(a => a.CreateAsync(
            new NewAccount("alice1", "alice@example.com", "Alice", "Smith"), "Password@123", Roles.Basic.ToString()));
        _email.Verify(e => e.SendEmailAsync(It.IsAny<MailRequest>()), Times.Never);
    }

    [Fact]
    public async Task WithEmailFeatureEnabled_SendsTheLinkToTheNewUser()
    {
        _features.Setup(f => f.IsEnabledAsync(nameof(FeatureManagement.EnableEmailService))).ReturnsAsync(true);

        await _handler.Handle(Command(), Ct);

        _email.Verify(e => e.SendEmailAsync(It.Is<MailRequest>(m =>
            m.ToEmail == "alice@example.com" &&
            m.Subject == "Confirm Registration" &&
            m.Body.Contains("https://api.test/confirm?u=1"))));
    }

    [Fact]
    public async Task TakenUserName_IsRefused()
    {
        _accounts.Setup(a => a.UserNameExistsAsync("alice1")).ReturnsAsync(true);

        var ex = await Assert.ThrowsAsync<ApiException>(() => _handler.Handle(Command(), Ct));

        Assert.Equal("Username 'alice1' is already taken.", ex.Message);
        _accounts.Verify(a => a.CreateAsync(It.IsAny<NewAccount>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task RegisteredEmail_IsRefused()
    {
        _accounts.Setup(a => a.EmailExistsAsync("alice@example.com")).ReturnsAsync(true);

        var ex = await Assert.ThrowsAsync<ApiException>(() => _handler.Handle(Command(), Ct));

        Assert.Equal("Email alice@example.com is already registered.", ex.Message);
    }

    [Fact]
    public async Task StoreRefusal_IsReported()
    {
        _accounts.Setup(a => a.CreateAsync(It.IsAny<NewAccount>(), It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(AccountCreation.Refused(["Passwords must have at least one digit."]));

        var ex = await Assert.ThrowsAsync<ApiException>(() => _handler.Handle(Command(), Ct));

        Assert.Equal("Passwords must have at least one digit.", ex.Message);
    }
}

public class ConfirmEmailCommandHandlerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly Mock<IAccountStore> _accounts = new();
    private readonly ConfirmEmailCommandHandler _handler;

    public ConfirmEmailCommandHandlerTests() => _handler = new(_accounts.Object);

    [Fact]
    public async Task ValidCode_ConfirmsTheAccount()
    {
        _accounts.Setup(a => a.ConfirmEmailAsync("user-1", "code"))
            .ReturnsAsync(new UserAccount("user-1", "alice", "a@b.c", EmailConfirmed: true, []));

        var response = await _handler.Handle(new ConfirmEmailCommand { UserId = "user-1", Code = "code" }, Ct);

        Assert.Equal("user-1", response.Data);
        Assert.Contains("a@b.c", response.Message);
    }

    [Theory]
    [InlineData(null, "code")]
    [InlineData("user-1", null)]
    [InlineData("", "")]
    public async Task MissingValues_AreRefused_WithoutCallingTheStore(string userId, string code)
    {
        var ex = await Assert.ThrowsAsync<BadRequestException>(() =>
            _handler.Handle(new ConfirmEmailCommand { UserId = userId, Code = code }, Ct));

        Assert.Equal(ConfirmEmailCommandHandler.InvalidRequest, ex.Message);
        _accounts.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task RefusedCode_IsRefused()
    {
        _accounts.Setup(a => a.ConfirmEmailAsync(It.IsAny<string>(), It.IsAny<string>())).ReturnsAsync((UserAccount)null);

        var ex = await Assert.ThrowsAsync<BadRequestException>(() =>
            _handler.Handle(new ConfirmEmailCommand { UserId = "unknown", Code = "code" }, Ct));

        Assert.Equal(ConfirmEmailCommandHandler.InvalidRequest, ex.Message);
    }
}

public class ForgotPasswordCommandHandlerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly Mock<IAccountStore> _accounts = new();
    private readonly Mock<IEmailService> _email = new();
    private readonly ForgotPasswordCommandHandler _handler;

    public ForgotPasswordCommandHandlerTests() => _handler = new(_accounts.Object, _email.Object);

    [Fact]
    public async Task KnownEmail_ReceivesTheResetCode()
    {
        _accounts.Setup(a => a.GeneratePasswordResetCodeAsync("a@b.c")).ReturnsAsync("reset-code");

        await _handler.Handle(new ForgotPasswordCommand { Email = "a@b.c" }, Ct);

        _email.Verify(e => e.SendEmailAsync(It.Is<MailRequest>(m =>
            m.ToEmail == "a@b.c" &&
            m.Subject == "Reset Password" &&
            m.Body == ForgotPasswordCommandHandler.EmailBodyPrefix + "reset-code")));
    }

    [Fact]
    public async Task UnknownEmail_SendsNothing_AndDoesNotFail()
    {
        _accounts.Setup(a => a.GeneratePasswordResetCodeAsync(It.IsAny<string>())).ReturnsAsync((string)null);

        await _handler.Handle(new ForgotPasswordCommand { Email = "nobody@example.com" }, Ct);

        _email.Verify(e => e.SendEmailAsync(It.IsAny<MailRequest>()), Times.Never);
    }
}

public class ResetPasswordCommandHandlerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly Mock<IAccountStore> _accounts = new();
    private readonly ResetPasswordCommandHandler _handler;

    public ResetPasswordCommandHandlerTests() => _handler = new(_accounts.Object);

    private static ResetPasswordCommand Command() => new()
    {
        Email = "a@b.c",
        Token = "token",
        Password = "NewPassword@456",
        ConfirmPassword = "NewPassword@456"
    };

    [Fact]
    public async Task ValidToken_ResetsThePassword()
    {
        _accounts.Setup(a => a.ResetPasswordAsync("a@b.c", "token", "NewPassword@456")).ReturnsAsync(true);

        var response = await _handler.Handle(Command(), Ct);

        Assert.True(response.Success);
        Assert.Equal("a@b.c", response.Data);
    }

    [Fact]
    public async Task RefusedReset_ThrowsBadRequest_WithAGenericMessage()
    {
        _accounts.Setup(a => a.ResetPasswordAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())).ReturnsAsync(false);

        var ex = await Assert.ThrowsAsync<BadRequestException>(() => _handler.Handle(Command(), Ct));

        Assert.Equal(ResetPasswordCommandHandler.InvalidRequest, ex.Message);
    }
}
