using CleanArch.Application.CQRS;
using CleanArch.Application.Features.Categories.Commands.UpdateCategory;
using CleanArch.Application.Features.Events.Commands.UpdateEvent;
using CleanArch.Application.Settings;
using FluentValidation;
using MapsterMapper;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CleanArch.Application.UnitTests;

public class ApplicationServiceRegistrationTests
{
    [Fact]
    public void AddApplicationServices_RegistersDispatcherMapperAndValidators()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string> { ["Notifications:AdminEmail"] = "admin@example.com" })
            .Build();
        using var provider = new ServiceCollection().AddApplicationServices(configuration).BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.Equal("admin@example.com", scope.ServiceProvider.GetRequiredService<IOptions<NotificationSettings>>().Value.AdminEmail);
        Assert.NotNull(scope.ServiceProvider.GetService<IDispatcher>());
        Assert.NotNull(scope.ServiceProvider.GetService<IMapper>());
        Assert.IsType<UpdateCategoryCommandValidator>(scope.ServiceProvider.GetService<IValidator<UpdateCategoryCommand>>());
        Assert.IsType<UpdateEventCommandValidator>(scope.ServiceProvider.GetService<IValidator<UpdateEventCommand>>());
    }
}
