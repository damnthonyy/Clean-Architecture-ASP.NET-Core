using CleanArch.Application.Common;
using CleanArch.Application.Contracts.Identity;
using FluentValidation;

namespace CleanArch.Application.UseCases.Account.ResetPassword;

public class ResetPasswordHandler(IValidator<ResetPasswordCommand> validator, IAccountStore accounts)
{
    // Same message for an unknown email and a bad token.
    public const string InvalidRequest = "Invalid password reset request.";

    public async Task<Result> HandleAsync(ResetPasswordCommand command, CancellationToken cancellationToken = default)
    {
        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToError();
        }

        return await accounts.ResetPasswordAsync(command.Email, command.Token, command.Password)
            ? Result.Success()
            : Error.Validation(InvalidRequest);
    }
}
