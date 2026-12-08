using FluentValidation;

namespace CleanArch.Application.UseCases.Account.ForgotPassword;

public class ForgotPasswordValidator : AbstractValidator<ForgotPasswordCommand>
{
    public ForgotPasswordValidator()
    {
        RuleFor(r => r.Email).NotEmpty().EmailAddress();
    }
}
