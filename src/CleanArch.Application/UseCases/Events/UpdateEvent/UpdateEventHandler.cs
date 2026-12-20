using CleanArch.Application.Common;
using CleanArch.Application.Contracts.Data;
using CleanArch.Domain.Common;
using FluentValidation;

namespace CleanArch.Application.UseCases.Events.UpdateEvent;

public class UpdateEventHandler(
    IValidator<UpdateEventCommand> validator,
    IEventRepository events,
    ICategoryRepository categories,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task<Result> HandleAsync(UpdateEventCommand command, CancellationToken cancellationToken = default)
    {
        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToError();
        }

        var @event = await events.GetByIdAsync(command.EventId, cancellationToken);
        if (@event is null)
        {
            return Error.NotFound("Event", command.EventId);
        }

        if (command.CategoryId != @event.CategoryId && !await categories.ExistsAsync(command.CategoryId, cancellationToken))
        {
            return EventRules.UnknownCategory(command.CategoryId);
        }

        // Same rule as CreateEvent, unless the event keeps its own name and day.
        var movesOrRenames = command.Name != @event.Name || command.Date.Date != @event.Date.Date;
        if (movesOrRenames && await events.ExistsWithNameOnDayAsync(command.Name, command.Date, cancellationToken))
        {
            return Error.Conflict(EventRules.DuplicateOnSameDay);
        }

        try
        {
            @event.Rename(command.Name);
            @event.Reschedule(command.Date, timeProvider.GetLocalNow().DateTime);
            @event.ChangeCategory(command.CategoryId);
        }
        catch (DomainException ex)
        {
            // Nothing is saved: the tracked event is dropped with the request.
            return Error.Validation(ex.Message);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
