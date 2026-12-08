namespace CleanArch.Api.Configuration;

/// <summary>
/// Public addresses used to build links sent to users (email confirmation, password reset).
/// Read from configuration, never from the request: request headers are controlled by the client.
/// </summary>
public class PublicUrlSettings
{
    public const string SectionName = "PublicUrls";

    /// <summary>Absolute base URL of this API as reached by users, e.g. https://api.example.com.</summary>
    public string Api { get; set; }

    public static bool IsValid(PublicUrlSettings settings) =>
        Uri.TryCreate(settings.Api, UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);
}
