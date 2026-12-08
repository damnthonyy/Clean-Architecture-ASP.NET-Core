using CleanArch.Application.Common;
using CleanArch.Application.Contracts.Identity;
using CleanArch.Application.Contracts.Messaging;
using CleanArch.Domain.Services.Mail;
using FluentValidation;

namespace CleanArch.Application.UseCases.Account.ForgotPassword;

public class ForgotPasswordHandler(IValidator<ForgotPasswordCommand> validator, IAccountStore accounts, IEmailService emailService)
{
    public const string EmailBodyPrefix = "Your reset token is - ";

    public async Task<Result> HandleAsync(ForgotPasswordCommand command, CancellationToken cancellationToken = default)
    {
        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToError();
        }

        var code = await accounts.GeneratePasswordResetCodeAsync(command.Email);

        // Same response whether the email exists or not, so the API does not reveal it.
        if (code is not null)
        {
            await emailService.SendEmailAsync(new MailRequest
            {
                ToEmail = command.Email,
                Subject = "Reset Password",
                Body = EmailBodyPrefix + code
            });
        }

        return Result.Success();
    }
}
