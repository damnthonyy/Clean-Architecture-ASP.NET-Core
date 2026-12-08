using MapsterMapper;
using CleanArch.Application.Contracts.Persistence;
using CleanArch.Domain.Entities;
using CleanArch.Application.CQRS;

namespace CleanArch.Application.Features.Events.Queries.GetEventsList;

public class GetEventsListQueryHandler(IMapper mapper, IEventRepository eventRepository)
    : IQueryHandler<GetEventsListQuery, List<EventListVm>>
{
    public async Task<List<EventListVm>> Handle(GetEventsListQuery request, CancellationToken cancellationToken)
    {
        var allEvents = await eventRepository.GetAllByDateAsync(cancellationToken);
        return mapper.Map<List<EventListVm>>(allEvents);
    }
}