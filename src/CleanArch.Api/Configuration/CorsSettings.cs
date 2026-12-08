namespace CleanArch.Api.Configuration;

public class CorsSettings
{
    public bool AllowAnyOrigin { get; set; }
    public string[] AllowedOrigins { get; set; }
}