using CleanArch.Domain.Enums;
using CleanArch.Persistence.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace CleanArch.Persistence.Context.Seeds.Identity;

/// <summary>
/// Accounts to try the API with, created in Development only (ADR 0015). Created through Identity, so the
/// password is hashed at run time and never written in the code or in a migration.
/// </summary>
public static class DemoAccounts
{
    public const string SuperAdminEmail = "superadmin@example.com";
    public const string BasicEmail = "basicuser@example.com";

    /// <summary>Creates the missing demo accounts. Accounts that already exist are left as they are.</summary>
    public static async Task SeedAsync(IServiceProvider services, string password)
    {
        var users = services.GetRequiredService<UserManager<ApplicationUser>>();

        await EnsureAsync(users, password, new ApplicationUser
        {
            Id = SeedIds.SuperAdminUser,
            UserName = "superadmin",
            Email = SuperAdminEmail,
            FirstName = "Super",
            LastName = "Admin",
            EmailConfirmed = true
        }, Roles.SuperAdmin, Roles.Admin, Roles.Moderator, Roles.Basic);

        await EnsureAsync(users, password, new ApplicationUser
        {
            Id = SeedIds.BasicUser,
            UserName = "basicuser",
            Email = BasicEmail,
            FirstName = "Basic",
            LastName = "User",
            EmailConfirmed = true
        }, Roles.Basic);
    }

    private static async Task EnsureAsync(UserManager<ApplicationUser> users, string password, ApplicationUser user, params Roles[] roles)
    {
        if (await users.FindByIdAsync(user.Id) is not null)
        {
            return;
        }

        Check(await users.CreateAsync(user, password), user);
        Check(await users.AddToRolesAsync(user, roles.Select(r => r.ToString())), user);
    }

    private static void Check(IdentityResult result, ApplicationUser user)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Demo account {user.UserName} could not be created: {string.Join(" ", result.Errors.Select(e => e.Description))}");
        }
    }
}
