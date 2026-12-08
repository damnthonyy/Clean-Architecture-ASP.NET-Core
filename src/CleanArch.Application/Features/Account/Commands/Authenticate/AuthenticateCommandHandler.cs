using CleanArch.Application.Contracts.Identity;
using CleanArch.Application.CQRS;
using CleanArch.Application.Exceptions;
using CleanArch.Domain.Common;

namespace CleanArch.Application.Features.Account.Commands.Authenticate;

public class AuthenticateCommandHandler(IAccountStore accounts, IAccessTokenIssuer tokenIssuer)
    : ICommandHandler<AuthenticateCommand, BaseResponse<AuthenticateResponse>>
{
    // One message for an unknown email, a wrong password and a locked account,
    // so the API does not reveal which emails have an account.
    public const string InvalidCredentials = "Invalid credentials.";
    public const string EmailNotConfirmed = "Email address not confirmed.";

    public async Task<BaseResponse<AuthenticateResponse>> Handle(AuthenticateCommand command, CancellationToken cancellationToken = default)
    {
        var account = await accounts.CheckPasswordAsync(command.Email, command.Password)
            ?? throw new UnauthorizedException(InvalidCredentials);

        if (!account.EmailConfirmed)
        {
            throw new UnauthorizedException(EmailNotConfirmed);
        }

        var response = new AuthenticateResponse
        {
            Id = account.Id,
            UserName = account.UserName,
            Email = account.Email,
            Roles = account.Roles.ToList(),
            IsVerified = account.EmailConfirmed,
            JWToken = tokenIssuer.Issue(account)
        };
        return new BaseResponse<AuthenticateResponse>(response, $"Authenticated {account.UserName}");
    }
}
