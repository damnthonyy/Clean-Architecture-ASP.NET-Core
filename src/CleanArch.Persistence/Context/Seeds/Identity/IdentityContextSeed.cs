using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Persistence.Context.Seeds.Identity;

public static class IdentityContextSeed
{
    /// <summary>
    /// Seeds the roles: they are reference data, needed in every environment.
    /// User accounts are never seeded by migrations (ADR 0015): see <see cref="DemoAccounts"/>.
    /// </summary>
    public static void IdentitySeed(this ModelBuilder modelBuilder) =>
        modelBuilder.Entity<IdentityRole>().HasData(DefaultRoles.IdentityRoleList());
}
