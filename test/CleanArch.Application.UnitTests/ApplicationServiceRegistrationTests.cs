using CleanArch.Application.Contracts.Data;
using CleanArch.Application.Contracts.Export;
using CleanArch.Application.Contracts.Identity;
using CleanArch.Application.Contracts.Messaging;
using CleanArch.Application.Settings;
using CleanArch.Application.UseCases.Events.CreateEvent;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;

namespace CleanArch.Application.UnitTests;

public class ApplicationServiceRegistrationTests
{
    [Fact]
    public void EveryHandler_CanBeResolved_WithItsValidator()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string> { ["Notifications:AdminEmail"] = "admin@example.com" })
            .Build();
        var services = new ServiceCollection().AddLogging().AddApplicationServices(configuration);
        // What the host and the outer layers provide.
        services.AddSingleton<IConfiguration>(configuration);
        services.AddSingleton(Mock.Of<IEventRepository>());
        services.AddSingleton(Mock.Of<ICategoryRepository>());
        services.AddSingleton(Mock.Of<IUnitOfWork>());
        services.AddSingleton(Mock.Of<IEmailService>());
        services.AddSingleton(Mock.Of<ICsvExporter>());
        services.AddSingleton(Mock.Of<IAccountStore>());
        services.AddSingleton(Mock.Of<IAccessTokenIssuer>());
        services.AddSingleton(Mock.Of<IAccountLinks>());

        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        using var scope = provider.CreateScope();

        var handlerTypes = typeof(ApplicationServiceRegistration).Assembly.GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && t.Name.EndsWith("Handler"))
            .ToList();
        Assert.Equal(16, handlerTypes.Count);
        Assert.All(handlerTypes, t => Assert.NotNull(scope.ServiceProvider.GetService(t)));
        Assert.IsType<CreateEventValidator>(scope.ServiceProvider.GetService<IValidator<CreateEventCommand>>());
        Assert.Equal("admin@example.com", scope.ServiceProvider.GetRequiredService<IOptions<NotificationSettings>>().Value.AdminEmail);
    }
}
