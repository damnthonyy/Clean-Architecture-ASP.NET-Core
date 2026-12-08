using CleanArch.Application.Common;
using CleanArch.Application.Contracts.Data;

namespace CleanArch.Application.UseCases.Events.DeleteEvent;

/// <summary>Takes the event id only: a single value needs no command type.</summary>
public class DeleteEventHandler(IEventRepository events, IUnitOfWork unitOfWork)
{
    public async Task<Result> HandleAsync(Guid eventId, CancellationToken cancellationToken = default)
    {
        var @event = await events.GetByIdAsync(eventId, cancellationToken);
        if (@event is null)
        {
            return Error.NotFound("Event", eventId);
        }

        events.Remove(@event);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
