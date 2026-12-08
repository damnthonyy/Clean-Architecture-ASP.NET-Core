using CleanArch.Application.Settings;
using CleanArch.Application.UseCases.Account.Authenticate;
using CleanArch.Application.UseCases.Account.ConfirmEmail;
using CleanArch.Application.UseCases.Account.ForgotPassword;
using CleanArch.Application.UseCases.Account.Register;
using CleanArch.Application.UseCases.Account.ResetPassword;
using CleanArch.Application.UseCases.Categories.CreateCategory;
using CleanArch.Application.UseCases.Categories.DeleteCategory;
using CleanArch.Application.UseCases.Categories.GetCategoriesList;
using CleanArch.Application.UseCases.Categories.GetCategoriesListWithEvents;
using CleanArch.Application.UseCases.Categories.UpdateCategory;
using CleanArch.Application.UseCases.Events.CreateEvent;
using CleanArch.Application.UseCases.Events.DeleteEvent;
using CleanArch.Application.UseCases.Events.GetEventDetail;
using CleanArch.Application.UseCases.Events.GetEventsExport;
using CleanArch.Application.UseCases.Events.GetEventsList;
using CleanArch.Application.UseCases.Events.UpdateEvent;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.FeatureManagement;

namespace CleanArch.Application;

public static class ApplicationServiceRegistration
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);

        // Feature flags, read from the FeatureManagement configuration section (EnableEmailService).
        services.AddFeatureManagement();

        services.Configure<NotificationSettings>(configuration.GetSection(NotificationSettings.SectionName));

        // Validators are injected into the handlers.
        services.AddValidatorsFromAssembly(typeof(ApplicationServiceRegistration).Assembly);

        // Every use case of the application, one line each (ADR 0006).
        services.AddScoped<AuthenticateHandler>();
        services.AddScoped<RegisterHandler>();
        services.AddScoped<ConfirmEmailHandler>();
        services.AddScoped<ForgotPasswordHandler>();
        services.AddScoped<ResetPasswordHandler>();

        services.AddScoped<CreateCategoryHandler>();
        services.AddScoped<UpdateCategoryHandler>();
        services.AddScoped<DeleteCategoryHandler>();
        services.AddScoped<GetCategoriesListHandler>();
        services.AddScoped<GetCategoriesListWithEventsHandler>();

        services.AddScoped<CreateEventHandler>();
        services.AddScoped<UpdateEventHandler>();
        services.AddScoped<DeleteEventHandler>();
        services.AddScoped<GetEventDetailHandler>();
        services.AddScoped<GetEventsListHandler>();
        services.AddScoped<GetEventsExportHandler>();

        return services;
    }
}
