using Microsoft.AspNetCore.Identity;

namespace CleanArch.Persistence.Identity;

/// <summary>
/// A login account stored by ASP.NET Core Identity. Not a business concept, so not in Domain (ADR 0011).
/// </summary>
public class ApplicationUser : IdentityUser
{
    public string FirstName { get; set; }
    public string LastName { get; set; }
}
