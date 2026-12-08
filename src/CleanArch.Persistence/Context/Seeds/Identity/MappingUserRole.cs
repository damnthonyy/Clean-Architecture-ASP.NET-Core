using Microsoft.AspNetCore.Identity;

namespace CleanArch.Persistence.Context.Seeds.Identity;

public static class MappingUserRole
{
    public static List<IdentityUserRole<string>> IdentityUserRoleList()
    {
        return new List<IdentityUserRole<string>>()
            {
                new IdentityUserRole<string>
                {
                    RoleId = SeedIds.BasicRole,
                    UserId = SeedIds.BasicUser
                },
                new IdentityUserRole<string>
                {
                    RoleId = SeedIds.SuperAdminRole,
                    UserId = SeedIds.SuperAdminUser
                },
                new IdentityUserRole<string>
                {
                    RoleId = SeedIds.AdminRole,
                    UserId = SeedIds.SuperAdminUser
                },
                new IdentityUserRole<string>
                {
                    RoleId = SeedIds.ModeratorRole,
                    UserId = SeedIds.SuperAdminUser
                },
                new IdentityUserRole<string>
                {
                    RoleId = SeedIds.BasicRole,
                    UserId = SeedIds.SuperAdminUser
                }
            };
    }
}