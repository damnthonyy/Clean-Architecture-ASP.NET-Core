using CleanArch.Application.Contracts.Identity;
using CleanArch.Application.Contracts.Infrastructure;
using CleanArch.Application.CQRS;
using CleanArch.Application.Exceptions;
using CleanArch.Domain.Common;
using CleanArch.Domain.Enum;
using CleanArch.Domain.Services.Mail;
using Microsoft.FeatureManagement;

namespace CleanArch.Application.Features.Account.Commands.Register;

public class RegisterCommandHandler(
    IAccountStore accounts,
    IAccountLinks links,
    IEmailService emailService,
    IFeatureManager featureManager)
    : ICommandHandler<RegisterCommand, BaseResponse<string>>
{
    public async Task<BaseResponse<string>> Handle(RegisterCommand command, CancellationToken cancellationToken = default)
    {
        // TODO (ADR 0005): these two messages reveal which user names and emails exist.
        if (await accounts.UserNameExistsAsync(command.UserName))
        {
            throw new ApiException($"Username '{command.UserName}' is already taken.");
        }
        if (await accounts.EmailExistsAsync(command.Email))
        {
            throw new ApiException($"Email {command.Email} is already registered.");
        }

        var creation = await accounts.CreateAsync(
            new NewAccount(command.UserName, command.Email, command.FirstName, command.LastName),
            command.Password,
            Roles.Basic.ToString());
        if (!creation.Succeeded)
        {
            throw new ApiException(creation.Errors[0]);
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

        return new BaseResponse<string>(creation.UserId,
            message: $"User Registered. Please confirm your account by visiting this URL {confirmationLink}");
    }
}
