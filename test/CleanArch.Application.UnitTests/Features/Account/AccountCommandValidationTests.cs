using System.ComponentModel.DataAnnotations;
using CleanArch.Application.Features.Account.Commands.ForgotPassword;
using CleanArch.Application.Features.Account.Commands.Register;
using CleanArch.Application.Features.Account.Commands.ResetPassword;

namespace CleanArch.Application.UnitTests.Features.Account;

/// <summary>The data annotations on account commands, which the API checks before calling a handler.</summary>
public class AccountCommandValidationTests
{
    private static List<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    [Fact]
    public void RegisterCommand_Valid_HasNoErrors()
    {
        var request = new RegisterCommand
        {
            FirstName = "Amit",
            LastName = "Naik",
            Email = "someone@example.com",
            UserName = "someone",
            Password = "Password@123"
        };

        Assert.Empty(Validate(request));
    }

    [Fact]
    public void RegisterCommand_Invalid_ReportsEachField()
    {
        var request = new RegisterCommand { Email = "not-an-email", UserName = "abc", Password = "123" };

        var members = Validate(request).SelectMany(r => r.MemberNames).ToHashSet();

        Assert.Superset(new HashSet<string> { "FirstName", "LastName", "Email", "UserName", "Password" }, members);
    }

    [Fact]
    public void ResetPasswordCommand_MismatchedConfirmation_IsInvalid()
    {
        var request = new ResetPasswordCommand
        {
            Email = "someone@example.com",
            Token = "t",
            Password = "Password@123",
            ConfirmPassword = "Different@123"
        };

        Assert.Contains("ConfirmPassword", Validate(request).SelectMany(r => r.MemberNames));
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("bad", false)]
    [InlineData("someone@example.com", true)]
    public void ForgotPasswordCommand_RequiresValidEmail(string email, bool valid)
    {
        Assert.Equal(valid, Validate(new ForgotPasswordCommand { Email = email }).Count == 0);
    }
}
