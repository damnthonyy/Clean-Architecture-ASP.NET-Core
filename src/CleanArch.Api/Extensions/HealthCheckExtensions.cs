using CleanArch.Persistence.Context;
using HealthChecks.UI.Client;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace CleanArch.Api.Extensions;

public static class HealthCheckExtensions
{
    private const string HealthPath = "/healthz";

    public static IServiceCollection AddApiHealthChecks(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHealthChecks()
            .AddDbContextCheck<ApplicationDbContext>(name: "Application DB Context", failureStatus: HealthStatus.Degraded)
            .AddSqlServer(configuration.GetConnectionString("CleanArchConnectionString") ?? string.Empty);

        // A relative URI is resolved against the server's bound address, which is unusable ([::]) inside a
        // container, so docker-compose sets HealthChecks:SelfUri to an absolute URL.
        var selfUri = configuration["HealthChecks:SelfUri"] ?? HealthPath;
        services.AddHealthChecksUI(setup => setup.AddHealthCheckEndpoint("Basic Health Check", selfUri))
            .AddInMemoryStorage();

        return services;
    }

    public static WebApplication MapApiHealthChecks(this WebApplication app)
    {
        app.MapHealthChecks(HealthPath, new HealthCheckOptions
        {
            Predicate = _ => true,
            ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse,
            ResultStatusCodes =
            {
                [HealthStatus.Healthy] = StatusCodes.Status200OK,
                [HealthStatus.Degraded] = StatusCodes.Status500InternalServerError,
                [HealthStatus.Unhealthy] = StatusCodes.Status503ServiceUnavailable,
            },
        });

        app.MapHealthChecksUI(setup =>
        {
            setup.ApiPath = "/healthcheck";
            setup.UIPath = "/healthcheck-ui";
        });

        return app;
    }
}
