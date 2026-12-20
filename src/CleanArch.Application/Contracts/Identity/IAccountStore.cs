namespace CleanArch.Application.Contracts.Identity;

/// <summary>
/// Stores user accounts and checks their credentials. Codes returned by this store are opaque:
/// they are handed to the user (by email) and given back unchanged.
/// </summary>
public interface IAccountStore
{
    /// <summary>
    /// Checks the password and counts a failure towards the account lockout.
    /// Returns <c>null</c> when the email is unknown, the password is wrong or the account is locked out.
    /// </summary>
    Task<UserAccount> CheckPasswordAsync(string email, string password);

    Task<bool> UserNameExistsAsync(string userName);

    Task<bool> EmailExistsAsync(string email);

    /// <summary>Creates an unconfirmed account with the given role.</summary>
    Task<AccountCreation> CreateAsync(NewAccount account, string password, string role);

    Task<string> GenerateEmailConfirmationCodeAsync(string userId);

    /// <summary>Confirms the email address. Returns <c>null</c> when the user or the code is invalid.</summary>
    Task<UserAccount> ConfirmEmailAsync(string userId, string code);

    /// <summary>Returns <c>null</c> when no account has this email.</summary>
    Task<string> GeneratePasswordResetCodeAsync(string email);

    /// <summary>Returns <c>false</c> when the email is unknown or the code invalid.</summary>
    Task<bool> ResetPasswordAsync(string email, string code, string newPassword);
}
