namespace CleanArch.Persistence.Context.Seeds.Identity;

/// <summary>
/// Fixed ids. The roles are HasData keys, so they must not change between runs; the users are the Development
/// demo accounts (<see cref="DemoAccounts"/>), with stable ids so a recreated database keeps them.
/// </summary>
public static class SeedIds
{
    public const string SuperAdminRole = "8d1a1e3c-6f0b-4c43-9a0e-0d6c2f1b7a01";
    public const string AdminRole = "8d1a1e3c-6f0b-4c43-9a0e-0d6c2f1b7a02";
    public const string ModeratorRole = "8d1a1e3c-6f0b-4c43-9a0e-0d6c2f1b7a03";
    public const string BasicRole = "8d1a1e3c-6f0b-4c43-9a0e-0d6c2f1b7a04";

    public const string SuperAdminUser = "3f2b7c9e-1d4a-4e8b-b5c6-7a9d0e1f2a01";
    public const string BasicUser = "3f2b7c9e-1d4a-4e8b-b5c6-7a9d0e1f2a02";
}
