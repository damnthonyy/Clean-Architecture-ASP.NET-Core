using CleanArch.Application.Contracts.Identity;
using CleanArch.Application.Contracts.Infrastructure;
using CleanArch.Application.CQRS;
using CleanArch.Domain.Services.Mail;

namespace CleanArch.Application.Features.Account.Commands.ForgotPassword;

public class ForgotPasswordCommandHandler(IAccountStore accounts, IEmailService emailService)
    : CommandHandler<ForgotPasswordCommand>
{
    public const string EmailBodyPrefix = "Your reset token is - ";

    protected override async Task HandleAsync(ForgotPasswordCommand command, CancellationToken cancellationToken)
    {
        var code = await accounts.GeneratePasswordResetCodeAsync(command.Email);

        // Same response whether the email exists or not, so the API does not reveal it.
        if (code == null)
        {
            return;
        }

        await emailService.SendEmailAsync(new MailRequest
        {
            ToEmail = command.Email,
            Subject = "Reset Password",
            Body = EmailBodyPrefix + code
        });
    }
}
