using FluentValidation;

namespace CleanArch.Application.UseCases.Account.ResetPassword;

public class ResetPasswordValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordValidator()
    {
        RuleFor(r => r.Email).NotEmpty().EmailAddress();
        RuleFor(r => r.Token).NotEmpty();
        RuleFor(r => r.Password).NotEmpty().MinimumLength(6);
        RuleFor(r => r.ConfirmPassword).Equal(r => r.Password).WithMessage("Passwords do not match.");
    }
}
