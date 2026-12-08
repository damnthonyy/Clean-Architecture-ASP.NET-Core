namespace CleanArch.Application.Settings;

/// <summary>Names of the feature flags, read from the "FeatureManagement" configuration section.</summary>
public static class FeatureFlags
{
    /// <summary>When off, no email is sent (local development); confirmation links are logged instead.</summary>
    public const string EnableEmailService = nameof(EnableEmailService);
}
