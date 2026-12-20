namespace CleanArch.Application.Contracts.Identity;

/// <summary>A user account, as the use cases see it: no password hash, no Identity type.</summary>
public sealed record UserAccount(string Id, string UserName, string Email, bool EmailConfirmed, IReadOnlyList<string> Roles);
