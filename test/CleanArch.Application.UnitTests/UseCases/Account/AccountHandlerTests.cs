using CleanArch.Application.Common;
using CleanArch.Application.Contracts.Identity;
using CleanArch.Application.Contracts.Messaging;
using CleanArch.Application.UseCases.Account.Authenticate;
using CleanArch.Application.UseCases.Account.ConfirmEmail;
using CleanArch.Application.UseCases.Account.ForgotPassword;
using CleanArch.Application.UseCases.Account.Register;
using CleanArch.Application.UseCases.Account.ResetPassword;
using CleanArch.Domain.Services.Mail;
using Microsoft.Extensions.Logging;
using Microsoft.FeatureManagement;
using Moq;

namespace CleanArch.Application.UnitTests.UseCases.Account;

public class AuthenticateHandlerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly Mock<IAccountStore> _accounts = new();
    private readonly Mock<IAccessTokenIssuer> _tokens = new();
    private readonly AuthenticateHandler _handler;

    public AuthenticateHandlerTests() => _handler = new(_accounts.Object, _tokens.Object);

    private static AuthenticateCommand Command() => new() { Email = "jane@example.com", Password = "Pa$$w0rd" };

    [Fact]
    public async Task ConfirmedAccount_GetsAToken()
    {
        var account = new UserAccount("u1", "jane", "jane@example.com", true, ["Basic"]);
        _accounts.Setup(a => a.CheckPasswordAsync("jane@example.com", "Pa$$w0rd")).ReturnsAsync(account);
        _tokens.Setup(t => t.Issue(account)).Returns("jwt");

        var result = await _handler.HandleAsync(Command(), Ct);

        Assert.Equal(new AuthenticateResponse("u1", "jane", "jane@example.com", account.Roles, true, "jwt"), result.Value);
    }

    [Fact]
    public async Task RefusedCredentials_AreUnauthorized()
    {
        var result = await _handler.HandleAsync(Command(), Ct);

        Assert.Equal(Error.Unauthorized(AuthenticateHandler.InvalidCredentials), result.Error);
        _tokens.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UnconfirmedEmail_IsUnauthorized()
    {
        _accounts.Setup(a => a.CheckPasswordAsync(It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(new UserAccount("u1", "jane", "jane@example.com", false, []));

        var result = await _handler.HandleAsync(Command(), Ct);

        Assert.Equal(Error.Unauthorized(AuthenticateHandler.EmailNotConfirmed), result.Error);
        _tokens.VerifyNoOtherCalls();
    }
}

public class RegisterHandlerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private const string Link = "https://api.example.com/confirm?code=abc";

    private readonly Mock<IAccountStore> _accounts = new();
    private readonly Mock<IAccountLinks> _links = new();
    private readonly Mock<IEmailService> _email = new();
    private readonly Mock<IFeatureManager> _features = new();
    private readonly Mock<ILogger<RegisterHandler>> _logger = new();
    private readonly RegisterHandler _handler;

    public RegisterHandlerTests()
    {
        _accounts.Setup(a => a.CreateAsync(It.IsAny<NewAccount>(), It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(AccountCreation.Created("u1"));
        _accounts.Setup(a => a.GenerateEmailConfirmationCodeAsync("u1")).ReturnsAsync("code");
        _links.Setup(l => l.EmailConfirmation("u1", "code")).Returns(Link);
        _handler = new(new RegisterValidator(), _accounts.Object, _links.Object, _email.Object, _features.Object, _logger.Object);
    }

    private void EmailEnabled(bool enabled) =>
        _features.Setup(f => f.IsEnabledAsync("EnableEmailService")).ReturnsAsync(enabled);

    private static RegisterCommand Command() => new()
    {
        FirstName = "Jane",
        LastName = "Doe",
        Email = "jane@example.com",
        UserName = "janedoe",
        Password = "Pa$$w0rd"
    };

    [Fact]
    public async Task NewAccount_IsCreatedAsBasic_AndItsIdReturned()
    {
        EmailEnabled(true);

        var result = await _handler.HandleAsync(Command(), Ct);

        Assert.Equal("u1", result.Value);
        _accounts.Verify(a => a.CreateAsync(new NewAccount("janedoe", "jane@example.com", "Jane", "Doe"), "Pa$$w0rd", "Basic"), Times.Once);
    }

    [Fact]
    public async Task WithEmailEnabled_TheConfirmationLinkIsEmailed()
    {
        EmailEnabled(true);

        await _handler.HandleAsync(Command(), Ct);

        _email.Verify(e => e.SendEmailAsync(It.Is<MailRequest>(m => m.ToEmail == "jane@example.com" && m.Body.Contains(Link))), Times.Once);
    }

    [Fact]
    public async Task WithEmailDisabled_TheLinkIsLogged_AndNotReturned()
    {
        EmailEnabled(false);

        var result = await _handler.HandleAsync(Command(), Ct);

        Assert.Equal("u1", result.Value);
        _email.VerifyNoOtherCalls();
        _logger.Verify(l => l.Log(
            LogLevel.Warning,
            It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((state, _) => state.ToString().Contains(Link)),
            null,
            It.IsAny<Func<It.IsAnyType, Exception, string>>()), Times.Once);
    }

    [Fact]
    public async Task TakenUserName_IsAConflict()
    {
        _accounts.Setup(a => a.UserNameExistsAsync("janedoe")).ReturnsAsync(true);

        var result = await _handler.HandleAsync(Command(), Ct);

        Assert.Equal(Error.Conflict(RegisterHandler.AlreadyInUse), result.Error);
        _accounts.Verify(a => a.CreateAsync(It.IsAny<NewAccount>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task TakenEmail_IsTheSameConflict()
    {
        _accounts.Setup(a => a.EmailExistsAsync("jane@example.com")).ReturnsAsync(true);

        var result = await _handler.HandleAsync(Command(), Ct);

        Assert.Equal(Error.Conflict(RegisterHandler.AlreadyInUse), result.Error);
    }

    [Fact]
    public async Task RefusedByTheStore_IsAValidationErrorOnPassword()
    {
        _accounts.Setup(a => a.CreateAsync(It.IsAny<NewAccount>(), It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(AccountCreation.Refused(["Passwords must have at least one digit."]));

        var result = await _handler.HandleAsync(Command(), Ct);

        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Equal(["Passwords must have at least one digit."], result.Error.Fields[nameof(RegisterCommand.Password)]);
        _email.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task InvalidCommand_IsRefused_BeforeTouchingTheStore()
    {
        var command = Command();
        command.Email = "not-an-email";

        var result = await _handler.HandleAsync(command, Ct);

        Assert.Contains(nameof(RegisterCommand.Email), result.Error.Fields.Keys);
        _accounts.VerifyNoOtherCalls();
    }
}

public class RegisterValidatorTests
{
    private readonly RegisterValidator _validator = new();

    private static RegisterCommand Valid() => new()
    {
        FirstName = "Jane",
        LastName = "Doe",
        Email = "jane@example.com",
        UserName = "janedoe",
        Password = "secret"
    };

    [Fact]
    public void ValidCommand_IsValid() => Assert.True(_validator.Validate(Valid()).IsValid);

    [Theory]
    [InlineData(nameof(RegisterCommand.FirstName))]
    [InlineData(nameof(RegisterCommand.LastName))]
    [InlineData(nameof(RegisterCommand.Email))]
    [InlineData(nameof(RegisterCommand.UserName))]
    [InlineData(nameof(RegisterCommand.Password))]
    public void MissingField_IsInvalid(string property)
    {
        var command = Valid();
        typeof(RegisterCommand).GetProperty(property)!.SetValue(command, null);

        Assert.Contains(_validator.Validate(command).Errors, e => e.PropertyName == property);
    }

    [Fact]
    public void ShortUserNameAndPassword_AreInvalid()
    {
        var command = Valid();
        command.UserName = "jane";
        command.Password = "12345";

        var errors = _validator.Validate(command).Errors.Select(e => e.PropertyName).ToList();

        Assert.Contains(nameof(RegisterCommand.UserName), errors);
        Assert.Contains(nameof(RegisterCommand.Password), errors);
    }
}

public class ConfirmEmailHandlerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly Mock<IAccountStore> _accounts = new();
    private readonly ConfirmEmailHandler _handler;

    public ConfirmEmailHandlerTests() => _handler = new(_accounts.Object);

    [Fact]
    public async Task ValidCode_ConfirmsTheEmail()
    {
        _accounts.Setup(a => a.ConfirmEmailAsync("u1", "code"))
            .ReturnsAsync(new UserAccount("u1", "jane", "jane@example.com", true, []));

        var result = await _handler.HandleAsync(new ConfirmEmailCommand { UserId = "u1", Code = "code" }, Ct);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task RefusedCode_IsInvalid()
    {
        var result = await _handler.HandleAsync(new ConfirmEmailCommand { UserId = "u1", Code = "bad" }, Ct);

        Assert.Equal(Error.Validation(ConfirmEmailHandler.InvalidRequest), result.Error);
    }

    [Theory]
    [InlineData(null, "code")]
    [InlineData("u1", null)]
    [InlineData("", "")]
    public async Task MissingValues_AreInvalid_WithoutCallingTheStore(string userId, string code)
    {
        var result = await _handler.HandleAsync(new ConfirmEmailCommand { UserId = userId, Code = code }, Ct);

        Assert.Equal(Error.Validation(ConfirmEmailHandler.InvalidRequest), result.Error);
        _accounts.VerifyNoOtherCalls();
    }
}

public class ForgotPasswordHandlerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly Mock<IAccountStore> _accounts = new();
    private readonly Mock<IEmailService> _email = new();
    private readonly ForgotPasswordHandler _handler;

    public ForgotPasswordHandlerTests() => _handler = new(new ForgotPasswordValidator(), _accounts.Object, _email.Object);

    [Fact]
    public async Task KnownEmail_ReceivesTheResetCode()
    {
        _accounts.Setup(a => a.GeneratePasswordResetCodeAsync("jane@example.com")).ReturnsAsync("reset-code");

        var result = await _handler.HandleAsync(new ForgotPasswordCommand { Email = "jane@example.com" }, Ct);

        Assert.True(result.IsSuccess);
        _email.Verify(e => e.SendEmailAsync(It.Is<MailRequest>(m =>
            m.ToEmail == "jane@example.com" && m.Body == ForgotPasswordHandler.EmailBodyPrefix + "reset-code")), Times.Once);
    }

    [Fact]
    public async Task UnknownEmail_SucceedsToo_WithoutSendingAnything()
    {
        var result = await _handler.HandleAsync(new ForgotPasswordCommand { Email = "nobody@example.com" }, Ct);

        Assert.True(result.IsSuccess);
        _email.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not-an-email")]
    public async Task InvalidEmail_IsRefused(string email)
    {
        var result = await _handler.HandleAsync(new ForgotPasswordCommand { Email = email }, Ct);

        Assert.Contains(nameof(ForgotPasswordCommand.Email), result.Error.Fields.Keys);
        _accounts.VerifyNoOtherCalls();
    }
}

public class ResetPasswordHandlerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly Mock<IAccountStore> _accounts = new();
    private readonly ResetPasswordHandler _handler;

    public ResetPasswordHandlerTests() => _handler = new(new ResetPasswordValidator(), _accounts.Object);

    private static ResetPasswordCommand Command() => new()
    {
        Email = "jane@example.com",
        Token = "token",
        Password = "newpass",
        ConfirmPassword = "newpass"
    };

    [Fact]
    public async Task AcceptedToken_ResetsThePassword()
    {
        _accounts.Setup(a => a.ResetPasswordAsync("jane@example.com", "token", "newpass")).ReturnsAsync(true);

        var result = await _handler.HandleAsync(Command(), Ct);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task RefusedToken_IsInvalid()
    {
        var result = await _handler.HandleAsync(Command(), Ct);

        Assert.Equal(Error.Validation(ResetPasswordHandler.InvalidRequest), result.Error);
    }

    [Fact]
    public async Task DifferentConfirmation_IsInvalid()
    {
        var command = Command();
        command.ConfirmPassword = "other";

        var result = await _handler.HandleAsync(command, Ct);

        Assert.Equal(["Passwords do not match."], result.Error.Fields[nameof(ResetPasswordCommand.ConfirmPassword)]);
        _accounts.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(nameof(ResetPasswordCommand.Email))]
    [InlineData(nameof(ResetPasswordCommand.Token))]
    [InlineData(nameof(ResetPasswordCommand.Password))]
    public async Task MissingField_IsInvalid(string property)
    {
        var command = Command();
        typeof(ResetPasswordCommand).GetProperty(property)!.SetValue(command, null);

        var result = await _handler.HandleAsync(command, Ct);

        Assert.Contains(property, result.Error.Fields.Keys);
    }
}
