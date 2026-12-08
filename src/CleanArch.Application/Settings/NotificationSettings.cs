namespace CleanArch.Application.Settings;

/// <summary>Recipients of the application's notification emails, bound from the "Notifications" section.</summary>
public class NotificationSettings
{
    public const string SectionName = "Notifications";

    /// <summary>Receives an email when an event is created. No email is sent when empty.</summary>
    public string AdminEmail { get; set; }
}
