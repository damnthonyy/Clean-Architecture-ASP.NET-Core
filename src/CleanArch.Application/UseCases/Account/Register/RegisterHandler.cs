using CleanArch.Domain.Enums;
using CleanArch.Application.Common;
using CleanArch.Application.Contracts.Identity;
using CleanArch.Application.Contracts.Messaging;
using FluentValidation;

namespace CleanArch.Application.UseCases.Account.Register;

public class RegisterHandler(
    IValidator<RegisterCommand> validator,
    IAccountStore accounts,
    IAccountLinks links,
    IEmailService emailService)
{
    // One message for both cases, so the response does not say which of the two is taken.
    public const string AlreadyInUse = "The user name or email address is already in use.";

    /// <returns>The new user's id. The confirmation link is only ever sent by email.</returns>
    public async Task<Result<string>> HandleAsync(RegisterCommand command, CancellationToken cancellationToken = default)
    {
        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToError();
        }

        if (await accounts.UserNameExistsAsync(command.UserName) || await accounts.EmailExistsAsync(command.Email))
        {
            return Error.Conflict(AlreadyInUse);
        }

        var creation = await accounts.CreateAsync(
            new NewAccount(command.UserName, command.Email, command.FirstName, command.LastName),
            command.Password,
            Roles.Basic.ToString());
        if (!creation.Succeeded)
        {
            // Identity's refusals are about the input, the password strength for instance.
            return Error.Validation(new Dictionary<string, string[]> { [nameof(command.Password)] = creation.Errors.ToArray() });
        }

        var code = await accounts.GenerateEmailConfirmationCodeAsync(creation.UserId);
        var confirmationLink = links.EmailConfirmation(creation.UserId, code);

        // Never returned to the caller: that would let anyone confirm someone else's address.
        await emailService.SendEmailAsync(new MailRequest
        {
            ToEmail = command.Email,
            Subject = "Confirm Registration",
            Body = $"Please confirm your account by visiting this URL {confirmationLink}"
        });

        return creation.UserId;
    }
}
