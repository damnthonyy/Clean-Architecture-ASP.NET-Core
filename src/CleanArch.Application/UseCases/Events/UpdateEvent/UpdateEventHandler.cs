using CleanArch.Application.Common;
using CleanArch.Application.Contracts.Data;
using FluentValidation;

namespace CleanArch.Application.UseCases.Events.UpdateEvent;

public class UpdateEventHandler(IValidator<UpdateEventCommand> validator, IEventRepository events, IUnitOfWork unitOfWork)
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

        // The event is tracked: saving writes the changed columns only.
        @event.Name = command.Name;
        @event.Date = command.Date;
        @event.CategoryId = command.CategoryId;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
