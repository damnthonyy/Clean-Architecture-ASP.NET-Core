using MapsterMapper;
using CleanArch.Application.Contracts.Infrastructure;
using CleanArch.Application.Contracts.Persistence;
using CleanArch.Domain.Entities;
using CleanArch.Domain.Services.Mail;
using CleanArch.Application.CQRS;
using CleanArch.Application.Settings;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CleanArch.Application.Features.Events.Commands.CreateEvent;

public class CreateEventCommandHandler(
    IMapper mapper,
    IEventRepository eventRepository,
    IUnitOfWork unitOfWork,
    IEmailService emailService,
    IOptions<NotificationSettings> notificationSettings,
    TimeProvider timeProvider,
    ILogger<CreateEventCommandHandler> logger)
    : ICommandHandler<CreateEventCommand, Guid>
{
    private readonly string _adminEmail = notificationSettings.Value.AdminEmail;

    public async Task<Guid> Handle(CreateEventCommand request, CancellationToken cancellationToken)
    {
        var validator = new CreateEventCommandValidator(eventRepository, timeProvider);
        var validationResult = await validator.ValidateAsync(request, cancellationToken);

        if (validationResult.Errors.Count > 0)
        {
            throw new Exceptions.ValidationException(validationResult);
        }

        var @event = mapper.Map<Event>(request);

        eventRepository.Add(@event);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(_adminEmail))
        {
            return @event.Id;
        }

        var email = new MailRequest() { ToEmail = _adminEmail, Body = $"A new event was created: {request}", Subject = "A new event was created" };

        try
        {
            await emailService.SendEmailAsync(email);
        }
        catch (Exception ex)
        {
            //this shouldn't stop the API from doing else so this can be logged
            logger.LogError($"Mailing about event {@event.Id} failed due to an error with the mail service: {ex.Message}");
        }

        return @event.Id;
    }
}