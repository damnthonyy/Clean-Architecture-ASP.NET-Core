namespace CleanArch.Application.UseCases.Categories.GetCategoriesListWithEvents;

public sealed record GetCategoriesListWithEventsResponse(IReadOnlyList<GetCategoriesListWithEventsResponse.Item> Items)
{
    public sealed record Item(Guid CategoryId, string Name, IReadOnlyList<Event> Events);

    public sealed record Event(Guid EventId, string Name, DateTime Date, Guid CategoryId);
}
