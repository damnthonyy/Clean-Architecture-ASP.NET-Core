using CleanArch.Application.Contracts.Messaging;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.FeatureManagement;
using MimeKit;

namespace CleanArch.Infrastructure.Messaging;

/// <summary>
/// Sends emails over SMTP. The <see cref="FeatureFlags.EnableEmailService"/> flag is checked here and
/// nowhere else (ADR 0015): use cases always "send", and this decides whether the email really leaves.
/// </summary>
public class EmailService(IOptions<MailSettings> mailSettings, IFeatureManager featureManager, ILogger<EmailService> logger)
    : IEmailService
{
    private readonly MailSettings _mailSettings = mailSettings.Value;

    public async Task SendEmailAsync(MailRequest mailRequest)
    {
        if (!await featureManager.IsEnabledAsync(FeatureFlags.EnableEmailService))
        {
            // Local development only: the body may hold a confirmation link or a reset code.
            logger.LogWarning("Email sending is disabled. Email to {ToEmail}, subject {Subject}: {Body}",
                mailRequest.ToEmail, mailRequest.Subject, mailRequest.Body);
            return;
        }

        var email = new MimeMessage();
        email.Sender = MailboxAddress.Parse(_mailSettings.Mail);
        email.To.Add(MailboxAddress.Parse(mailRequest.ToEmail));
        email.Subject = mailRequest.Subject;

        var builder = new BodyBuilder { HtmlBody = mailRequest.Body };
        foreach (var attachment in mailRequest.Attachments ?? [])
        {
            builder.Attachments.Add(attachment.FileName, attachment.Content, ContentType.Parse(attachment.ContentType));
        }
        email.Body = builder.ToMessageBody();

        using var smtp = new SmtpClient();
        await smtp.ConnectAsync(_mailSettings.Host, _mailSettings.Port, SecureSocketOptions.StartTls);
        await smtp.AuthenticateAsync(_mailSettings.Mail, _mailSettings.Password);
        await smtp.SendAsync(email);
        await smtp.DisconnectAsync(true);
    }
}
