using CleanArch.Domain.Services.Mail;

namespace CleanArch.Application.Contracts.Messaging;

public interface IEmailService
{
    Task SendEmailAsync(MailRequest mailRequest);
}