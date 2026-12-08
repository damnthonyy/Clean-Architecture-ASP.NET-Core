using CleanArch.Application.Contracts.Identity;
using CleanArch.Application.Contracts.Messaging;
using CleanArch.Application.Contracts.Export;
using CleanArch.Domain.Services.Mail;
using CleanArch.Infrastructure.Export;
using CleanArch.Infrastructure.Identity;
using CleanArch.Infrastructure.Messaging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CleanArch.Infrastructure;

public static class InfrastructureServiceRegistration
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<MailSettings>(configuration.GetSection("MailSettings"));

        services.AddTransient<IEmailService, EmailService>();
        services.AddTransient<ICsvExporter, CsvExporter>();

        services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.SectionName));
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IAccessTokenIssuer, JwtAccessTokenIssuer>();
        return services;
    }
}