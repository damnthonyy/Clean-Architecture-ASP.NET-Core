using CleanArch.Application.Common;
using CleanArch.Application.Contracts.Identity;
using CleanArch.Application.Contracts.Messaging;
using CleanArch.Domain.Enum;
using CleanArch.Domain.Services.Mail;
using FluentValidation;
using Microsoft.Extensions.Logging;
using Microsoft.FeatureManagement;

namespace CleanArch.Application.UseCases.Account.Register;

public class RegisterHandler(
    IValidator<RegisterCommand> validator,
    IAccountStore accounts,
    IAccountLinks links,
    IEmailService emailService,
    IFeatureManager featureManager,
    ILogger<RegisterHandler> logger)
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

        if (await featureManager.IsEnabledAsync(nameof(FeatureManagement.EnableEmailService)))
        {
            await emailService.SendEmailAsync(new MailRequest
            {
                ToEmail = command.Email,
                Subject = "Confirm Registration",
                Body = $"Please confirm your account by visiting this URL {confirmationLink}"
            });
        }
        else
        {
            // Without email, the link is only in the logs, for local development.
            // It is never returned to the caller: that would let anyone confirm someone else's address.
            logger.LogWarning("Email sending is disabled. Confirmation link for user {UserId}: {ConfirmationLink}",
                creation.UserId, confirmationLink);
        }

        return creation.UserId;
    }
}
