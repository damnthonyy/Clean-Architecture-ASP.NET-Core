namespace CleanArch.Application.Contracts.Messaging;

public class MailRequest
{
    public string ToEmail { get; set; }
    public string Subject { get; set; }
    public string Body { get; set; }
    public IReadOnlyList<MailAttachment> Attachments { get; set; } = [];
}

/// <summary>A file sent with an email. Plain bytes: the use cases do not depend on how the file was received.</summary>
public sealed record MailAttachment(string FileName, string ContentType, byte[] Content);
