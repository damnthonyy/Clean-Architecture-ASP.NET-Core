using CleanArch.Application.Common;
using CleanArch.Application.Contracts.Identity;

namespace CleanArch.Application.UseCases.Account.ConfirmEmail;

public class ConfirmEmailHandler(IAccountStore accounts)
{
    // Same message for missing values, an unknown user and a bad code.
    public const string InvalidRequest = "Invalid email confirmation request.";

    public async Task<Result> HandleAsync(ConfirmEmailCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(command.UserId) || string.IsNullOrEmpty(command.Code))
        {
            return Error.Validation(InvalidRequest);
        }

        var account = await accounts.ConfirmEmailAsync(command.UserId, command.Code);
        return account is null ? Error.Validation(InvalidRequest) : Result.Success();
    }
}
