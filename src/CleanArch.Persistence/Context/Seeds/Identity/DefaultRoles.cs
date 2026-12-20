using CleanArch.Domain.Enums;
using Microsoft.AspNetCore.Identity;

namespace CleanArch.Persistence.Context.Seeds.Identity;

public static class DefaultRoles
{
    public static List<IdentityRole> IdentityRoleList()
    {
        return new List<IdentityRole>()
            {
                new IdentityRole
                {
                    Id = SeedIds.SuperAdminRole,
                    Name = Roles.SuperAdmin.ToString(),
                    NormalizedName = Roles.SuperAdmin.ToString().ToUpperInvariant(),
                    ConcurrencyStamp = SeedIds.SuperAdminRole
                },
                new IdentityRole
                {
                    Id = SeedIds.AdminRole,
                    Name = Roles.Admin.ToString(),
                    NormalizedName = Roles.Admin.ToString().ToUpperInvariant(),
                    ConcurrencyStamp = SeedIds.AdminRole
                },
                new IdentityRole
                {
                    Id = SeedIds.ModeratorRole,
                    Name = Roles.Moderator.ToString(),
                    NormalizedName = Roles.Moderator.ToString().ToUpperInvariant(),
                    ConcurrencyStamp = SeedIds.ModeratorRole
                },
                new IdentityRole
                {
                    Id = SeedIds.BasicRole,
                    Name = Roles.Basic.ToString(),
                    NormalizedName = Roles.Basic.ToString().ToUpperInvariant(),
                    ConcurrencyStamp = SeedIds.BasicRole
                }
            };
    }
}