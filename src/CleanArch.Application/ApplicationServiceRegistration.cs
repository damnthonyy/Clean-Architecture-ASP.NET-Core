using System.Reflection;
using CleanArch.Application.CQRS;
using CleanArch.Application.Settings;
using FluentValidation;
using Mapster;
using MapsterMapper;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.FeatureManagement;

namespace CleanArch.Application;

public static class ApplicationServiceRegistration
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services, IConfiguration configuration)
    {
        var assembly = Assembly.GetExecutingAssembly();

        services.TryAddSingleton(TimeProvider.System);

        // Feature flags, read from the FeatureManagement configuration section (EnableEmailService).
        services.AddFeatureManagement();

        services.Configure<NotificationSettings>(configuration.GetSection(NotificationSettings.SectionName));

        // Mapster: scan this assembly for IRegister configs and expose IMapper.
        var mappingConfig = TypeAdapterConfig.GlobalSettings;
        mappingConfig.Scan(assembly);
        services.AddSingleton(mappingConfig);
        services.AddScoped<IMapper, ServiceMapper>();

        // Custom CQRS dispatcher (replaces MediatR) and all command/query handlers.
        services.AddCqrs(assembly);

        services.AddValidatorsFromAssembly(assembly);

        return services;
    }
}
