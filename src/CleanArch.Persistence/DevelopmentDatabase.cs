using CleanArch.Persistence.Context;
using CleanArch.Persistence.Context.Seeds.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CleanArch.Persistence;

/// <summary>
/// Development conveniences (ADR 0015). Other environments apply migrations in their deployment pipeline
/// and have no demo account.
/// </summary>
public static class DevelopmentDatabase
{
    /// <summary>Applies pending migrations, then creates the demo accounts when a password is given.</summary>
    public static async Task PrepareAsync(IServiceProvider services, string demoAccountPassword)
    {
        using var scope = services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.MigrateAsync();

        if (!string.IsNullOrEmpty(demoAccountPassword))
        {
            await DemoAccounts.SeedAsync(scope.ServiceProvider, demoAccountPassword);
        }
    }
}
