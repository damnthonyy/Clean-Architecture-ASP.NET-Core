namespace CleanArch.Infrastructure.Messaging;

/// <summary>SMTP account used to send emails, bound from the "MailSettings" section. The password is a secret.</summary>
public class MailSettings
{
    public const string SectionName = "MailSettings";

    public string Mail { get; set; }
    public string DisplayName { get; set; }
    public string Password { get; set; }
    public string Host { get; set; }
    public int Port { get; set; }

    /// <summary>Everything needed to reach the SMTP server is set.</summary>
    public static bool IsComplete(MailSettings settings) =>
        !string.IsNullOrWhiteSpace(settings.Mail) &&
        !string.IsNullOrWhiteSpace(settings.Password) &&
        !string.IsNullOrWhiteSpace(settings.Host) &&
        settings.Port > 0;
}
