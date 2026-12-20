namespace CleanArch.Application.Contracts.Identity;

/// <summary>Issues the access token a signed-in user sends with each request.</summary>
public interface IAccessTokenIssuer
{
    string Issue(UserAccount account);
}
