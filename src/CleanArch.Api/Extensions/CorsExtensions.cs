using CleanArch.Api.Configuration;

namespace CleanArch.Api.Extensions;

public static class CorsExtensions
{
    private const string PolicyName = "Api";

    public static IServiceCollection AddCorsPolicy(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = configuration.GetSection(CorsSettings.SectionName).Get<CorsSettings>() ?? new CorsSettings();

        services.AddCors(options => options.AddPolicy(PolicyName, policy =>
        {
            if (settings.AllowAnyOrigin)
            {
                policy.AllowAnyOrigin();
            }
            else
            {
                policy.WithOrigins(settings.AllowedOrigins);
            }

            // Content-Disposition is exposed so browser clients can read the CSV export's file name.
            policy.AllowAnyMethod().AllowAnyHeader().WithExposedHeaders("Content-Disposition");
        }));

        return services;
    }

    public static IApplicationBuilder UseCorsPolicy(this IApplicationBuilder app) => app.UseCors(PolicyName);
}
