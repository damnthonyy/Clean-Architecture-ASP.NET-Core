namespace CleanArch.Application.Contracts.Identity;

/// <summary>Builds the links emailed to users. Only the API knows its public address and routes.</summary>
public interface IAccountLinks
{
    string EmailConfirmation(string userId, string code);
}
