using CleanArch.Application.Contracts.Messaging;

namespace CleanArch.Application.Contracts.Messaging;

public interface IEmailService
{
    Task SendEmailAsync(MailRequest mailRequest);
}