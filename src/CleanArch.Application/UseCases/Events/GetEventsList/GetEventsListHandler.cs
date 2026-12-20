using CleanArch.Application.Contracts.Data;

namespace CleanArch.Application.UseCases.Events.GetEventsList;

/// <summary>Cannot be refused, so it returns the response itself rather than a Result.</summary>
public class GetEventsListHandler(IEventRepository events)
{
    public async Task<GetEventsListResponse> HandleAsync(CancellationToken cancellationToken = default)
    {
        var all = await events.GetAllByDateAsync(cancellationToken);
        return new GetEventsListResponse(all.Select(e => new GetEventsListResponse.Item(e.Id, e.Name, e.Date)).ToList());
    }
}
