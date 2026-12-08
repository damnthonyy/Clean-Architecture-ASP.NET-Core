using CleanArch.Application.Contracts.Identity;
using CleanArch.Application.Contracts.Persistence;
using CleanArch.Persistence.Context;
using CleanArch.Persistence.Identity;
using CleanArch.Persistence.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CleanArch.Persistence;

public static class PersistenceServiceRegistration
{
    public static IServiceCollection AddPersistenceServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("CleanArchConnectionString"),
                sql => sql.EnableRetryOnFailure()));

        // The DbContext stamps CreatedDate/LastModifiedDate with the current time.
        services.TryAddSingleton(TimeProvider.System);

        services.AddScoped(typeof(IGenericRepositoryAsync<>), typeof(GenericRepository<>));

        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<IEventRepository, EventRepository>();

        // Accounts: UserManager and RoleManager over ApplicationDbContext. AddIdentityCore, not AddIdentity:
        // no cookie authentication, the API authenticates requests with JWT only.
        services.AddDataProtection();
        services.AddIdentityCore<ApplicationUser>()
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();
        services.AddScoped<IAccountStore, AccountStore>();

        return services;
    }
}