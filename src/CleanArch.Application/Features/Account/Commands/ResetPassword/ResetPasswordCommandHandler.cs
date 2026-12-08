using CleanArch.Application.Contracts.Identity;
using CleanArch.Application.CQRS;
using CleanArch.Application.Exceptions;
using CleanArch.Domain.Common;

namespace CleanArch.Application.Features.Account.Commands.ResetPassword;

public class ResetPasswordCommandHandler(IAccountStore accounts)
    : ICommandHandler<ResetPasswordCommand, BaseResponse<string>>
{
    // Same message for an unknown email and a bad token.
    public const string InvalidRequest = "Invalid password reset request.";

    public async Task<BaseResponse<string>> Handle(ResetPasswordCommand command, CancellationToken cancellationToken = default)
    {
        if (!await accounts.ResetPasswordAsync(command.Email, command.Token, command.Password))
        {
            throw new BadRequestException(InvalidRequest);
        }

        return new BaseResponse<string>(command.Email, message: "Password reset.");
    }
}
