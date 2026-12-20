namespace CleanArch.Api.Configuration;

/// <summary>Browser origins allowed to call the API, bound from the "CORS" section.</summary>
public class CorsSettings
{
    public const string SectionName = "CORS";

    public bool AllowAnyOrigin { get; set; }
    public string[] AllowedOrigins { get; set; } = [];
}
