namespace CleanArch.Infrastructure.Messaging;

/// <summary>Names of the feature flags, read from the "FeatureManagement" configuration section.</summary>
public static class FeatureFlags
{
    /// <summary>
    /// When off (local development), emails are written to the log instead of being sent.
    /// Must be on wherever real users register.
    /// </summary>
    public const string EnableEmailService = nameof(EnableEmailService);
}
