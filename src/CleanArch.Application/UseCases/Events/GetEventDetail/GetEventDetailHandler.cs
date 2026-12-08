using CleanArch.Application.Common;
using CleanArch.Application.Contracts.Data;

namespace CleanArch.Application.UseCases.Events.GetEventDetail;

public class GetEventDetailHandler(IEventRepository events)
{
    public async Task<Result<GetEventDetailResponse>> HandleAsync(Guid eventId, CancellationToken cancellationToken = default)
    {
        // One query: the category is required, so it is always there.
        var @event = await events.GetWithCategoryAsync(eventId, cancellationToken);
        if (@event is null)
        {
            return Error.NotFound("Event", eventId);
        }

        return new GetEventDetailResponse(
            @event.Id,
            @event.Name,
            @event.Description,
            @event.Date,
            @event.CategoryId,
            new GetEventDetailResponse.CategoryInfo(@event.Category.Id, @event.Category.Name));
    }
}
