using CleanArch.Application.Common;
using CleanArch.Application.Contracts.Data;
using CleanArch.Application.Contracts.Messaging;
using CleanArch.Application.Settings;
using CleanArch.Domain.Common;
using CleanArch.Domain.Entities;
using CleanArch.Domain.Services.Mail;
using FluentValidation;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CleanArch.Application.UseCases.Events.CreateEvent;

public class CreateEventHandler(
    IValidator<CreateEventCommand> validator,
    IEventRepository events,
    ICategoryRepository categories,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    IEmailService emailService,
    IOptions<NotificationSettings> notificationSettings,
    ILogger<CreateEventHandler> logger)
{
    private readonly string _adminEmail = notificationSettings.Value.AdminEmail;

    public async Task<Result<Guid>> HandleAsync(CreateEventCommand command, CancellationToken cancellationToken = default)
    {
        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToError();
        }

        Event @event;
        try
        {
            @event = new Event(command.Name, command.Description, command.Date, command.CategoryId, timeProvider.GetLocalNow().DateTime);
        }
        catch (DomainException ex)
        {
            return Error.Validation(ex.Message);
        }

        if (!await categories.ExistsAsync(command.CategoryId, cancellationToken))
        {
            return EventRules.UnknownCategory(command.CategoryId);
        }

        if (await events.ExistsWithNameOnDayAsync(command.Name, command.Date, cancellationToken))
        {
            return Error.Conflict(EventRules.DuplicateOnSameDay);
        }

        events.Add(@event);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await NotifyAdminAsync(@event);
        return @event.Id;
    }

    private async Task NotifyAdminAsync(Event @event)
    {
        if (string.IsNullOrWhiteSpace(_adminEmail))
        {
            return;
        }

        try
        {
            await emailService.SendEmailAsync(new MailRequest
            {
                ToEmail = _adminEmail,
                Subject = "A new event was created",
                Body = $"A new event was created: {@event.Name} on {@event.Date:d}."
            });
        }
        catch (Exception ex)
        {
            // The event is saved: a mail failure must not fail the request.
            logger.LogError(ex, "Mailing about event {EventId} failed", @event.Id);
        }
    }
}
