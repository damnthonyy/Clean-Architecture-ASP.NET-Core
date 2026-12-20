using CleanArch.Application.Contracts.Identity;
using CleanArch.Application.Contracts.Messaging;
using CleanArch.Application.Contracts.Export;
using CleanArch.Infrastructure.Export;
using CleanArch.Infrastructure.Identity;
using CleanArch.Infrastructure.Messaging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.FeatureManagement;

namespace CleanArch.Infrastructure;

public static class InfrastructureServiceRegistration
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Feature flags, read from the "FeatureManagement" section (FeatureFlags.EnableEmailService).
        services.AddFeatureManagement();

        // With email enabled, a missing SMTP setting stops the application at startup instead of failing
        // the first registration (ADR 0015).
        var emailEnabled = configuration.GetValue<bool>($"FeatureManagement:{FeatureFlags.EnableEmailService}");
        services.AddOptions<MailSettings>()
            .Bind(configuration.GetSection(MailSettings.SectionName))
            .Validate(settings => !emailEnabled || MailSettings.IsComplete(settings),
                $"{FeatureFlags.EnableEmailService} is on: {MailSettings.SectionName} needs Mail, Password, Host and Port.")
            .ValidateOnStart();

        services.AddTransient<IEmailService, EmailService>();
        services.AddTransient<ICsvExporter, CsvExporter>();

        services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.SectionName));
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IAccessTokenIssuer, JwtAccessTokenIssuer>();
        return services;
    }
}