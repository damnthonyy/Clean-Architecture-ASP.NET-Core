using CleanArch.Application.Contracts.Identity;
using CleanArch.Application.CQRS;
using CleanArch.Application.Exceptions;
using CleanArch.Domain.Common;

namespace CleanArch.Application.Features.Account.Commands.ConfirmEmail;

public class ConfirmEmailCommandHandler(IAccountStore accounts)
    : ICommandHandler<ConfirmEmailCommand, BaseResponse<string>>
{
    // Same message for an unknown user and a bad code.
    public const string InvalidRequest = "Invalid email confirmation request.";

    public async Task<BaseResponse<string>> Handle(ConfirmEmailCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(command.UserId) || string.IsNullOrEmpty(command.Code))
        {
            throw new BadRequestException(InvalidRequest);
        }

        var account = await accounts.ConfirmEmailAsync(command.UserId, command.Code)
            ?? throw new BadRequestException(InvalidRequest);

        return new BaseResponse<string>(account.Id,
            message: $"Account Confirmed for {account.Email}. You can now use the /api/Account/authenticate endpoint.");
    }
}
