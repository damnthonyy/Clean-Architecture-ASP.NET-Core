namespace CleanArch.Application.Contracts.Identity;

/// <summary>What is needed to create an account, besides its password.</summary>
public sealed record NewAccount(string UserName, string Email, string FirstName, string LastName);
