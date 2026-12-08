using CleanArch.Application.Common;
using CleanArch.Application.Contracts.Identity;

namespace CleanArch.Application.UseCases.Account.Authenticate;

public class AuthenticateHandler(IAccountStore accounts, IAccessTokenIssuer tokenIssuer)
{
    // One message for an unknown email, a wrong password and a locked account,
    // so the API does not reveal which emails have an account.
    public const string InvalidCredentials = "Invalid credentials.";
    public const string EmailNotConfirmed = "Email address not confirmed.";

    public async Task<Result<AuthenticateResponse>> HandleAsync(AuthenticateCommand command, CancellationToken cancellationToken = default)
    {
        var account = await accounts.CheckPasswordAsync(command.Email, command.Password);
        if (account is null)
        {
            return Error.Unauthorized(InvalidCredentials);
        }

        if (!account.EmailConfirmed)
        {
            return Error.Unauthorized(EmailNotConfirmed);
        }

        return new AuthenticateResponse(
            account.Id,
            account.UserName,
            account.Email,
            account.Roles,
            account.EmailConfirmed,
            tokenIssuer.Issue(account));
    }
}
