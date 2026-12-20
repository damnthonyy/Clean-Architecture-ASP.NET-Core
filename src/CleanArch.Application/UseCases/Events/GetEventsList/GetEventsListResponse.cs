namespace CleanArch.Application.UseCases.Events.GetEventsList;

public sealed record GetEventsListResponse(IReadOnlyList<GetEventsListResponse.Item> Items)
{
    public sealed record Item(Guid EventId, string Name, DateTime Date);
}
