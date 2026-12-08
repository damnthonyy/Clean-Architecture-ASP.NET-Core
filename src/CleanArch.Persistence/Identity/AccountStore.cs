using System.Text;
using CleanArch.Application.Contracts.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;

namespace CleanArch.Persistence.Identity;

/// <summary>Stores accounts with ASP.NET Core Identity. Knows nothing about tokens, emails or HTTP.</summary>
public class AccountStore(UserManager<ApplicationUser> userManager) : IAccountStore
{
    public async Task<UserAccount> CheckPasswordAsync(string email, string password)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user == null || await userManager.IsLockedOutAsync(user))
        {
            return null;
        }

        if (!await userManager.CheckPasswordAsync(user, password))
        {
            // Identity defaults: 5 failures lock the account for 5 minutes.
            await userManager.AccessFailedAsync(user);
            return null;
        }

        await userManager.ResetAccessFailedCountAsync(user);
        return await ToAccountAsync(user);
    }

    public async Task<bool> UserNameExistsAsync(string userName) =>
        await userManager.FindByNameAsync(userName) != null;

    public async Task<bool> EmailExistsAsync(string email) =>
        await userManager.FindByEmailAsync(email) != null;

    public async Task<AccountCreation> CreateAsync(NewAccount account, string password, string role)
    {
        var user = new ApplicationUser
        {
            UserName = account.UserName,
            Email = account.Email,
            FirstName = account.FirstName,
            LastName = account.LastName
        };

        var created = await userManager.CreateAsync(user, password);
        if (!created.Succeeded)
        {
            return AccountCreation.Refused(created.Errors.Select(e => e.Description).ToList());
        }

        await userManager.AddToRoleAsync(user, role);
        return AccountCreation.Created(user.Id);
    }

    public async Task<string> GenerateEmailConfirmationCodeAsync(string userId)
    {
        var user = await userManager.FindByIdAsync(userId)
            ?? throw new InvalidOperationException($"No account with id {userId}.");

        // Identity tokens contain characters that are not URL-safe.
        var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
        return WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
    }

    public async Task<UserAccount> ConfirmEmailAsync(string userId, string code)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user == null)
        {
            return null;
        }

        string token;
        try
        {
            token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code));
        }
        catch (FormatException)
        {
            return null;
        }

        var result = await userManager.ConfirmEmailAsync(user, token);
        return result.Succeeded ? await ToAccountAsync(user) : null;
    }

    public async Task<string> GeneratePasswordResetCodeAsync(string email)
    {
        var user = await userManager.FindByEmailAsync(email);
        return user == null ? null : await userManager.GeneratePasswordResetTokenAsync(user);
    }

    public async Task<bool> ResetPasswordAsync(string email, string code, string newPassword)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user == null)
        {
            return false;
        }

        var result = await userManager.ResetPasswordAsync(user, code, newPassword);
        return result.Succeeded;
    }

    private async Task<UserAccount> ToAccountAsync(ApplicationUser user)
    {
        var roles = await userManager.GetRolesAsync(user);
        return new UserAccount(user.Id, user.UserName, user.Email, user.EmailConfirmed, roles.ToList());
    }
}
