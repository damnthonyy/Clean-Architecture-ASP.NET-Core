using MapsterMapper;
using CleanArch.Application.Contracts.Persistence;
using CleanArch.Application.Exceptions;
using CleanArch.Domain.Entities;
using CleanArch.Application.CQRS;

namespace CleanArch.Application.Features.Events.Queries.GetEventDetail;

public class GetEventDetailQueryHandler(
    IMapper mapper,
    IEventRepository eventRepository)
    : IQueryHandler<GetEventDetailQuery, EventDetailVm>
{
    public async Task<EventDetailVm> Handle(GetEventDetailQuery request, CancellationToken cancellationToken)
    {
        // One query: the category is required, so it is always there.
        var @event = await eventRepository.GetWithCategoryAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Event), request.Id);
        var eventDetailDto = mapper.Map<EventDetailVm>(@event);
        eventDetailDto.Category = mapper.Map<CategoryDto>(@event.Category);

        return eventDetailDto;
    }
}