using CleanArch.Application.CQRS;
using CleanArch.Domain.Common;

namespace CleanArch.Application.Features.Account.Commands.Authenticate;

/// <summary>A command, not a query: a wrong password counts towards the account lockout.</summary>
public class AuthenticateCommand : ICommand<BaseResponse<AuthenticateResponse>>
{
    public string Email { get; set; }
    public string Password { get; set; }
}
