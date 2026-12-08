using FluentValidation;

namespace CleanArch.Application.UseCases.Account.Register;

public class RegisterValidator : AbstractValidator<RegisterCommand>
{
    public RegisterValidator()
    {
        RuleFor(r => r.FirstName).NotEmpty();
        RuleFor(r => r.LastName).NotEmpty();
        RuleFor(r => r.Email).NotEmpty().EmailAddress();
        RuleFor(r => r.UserName).NotEmpty().MinimumLength(6);
        // Identity checks the password strength itself.
        RuleFor(r => r.Password).NotEmpty().MinimumLength(6);
    }
}
