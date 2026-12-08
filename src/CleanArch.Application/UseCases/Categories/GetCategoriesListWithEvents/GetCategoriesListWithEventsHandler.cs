using CleanArch.Application.Contracts.Data;

namespace CleanArch.Application.UseCases.Categories.GetCategoriesListWithEvents;

public class GetCategoriesListWithEventsHandler(ICategoryRepository categories)
{
    public async Task<GetCategoriesListWithEventsResponse> HandleAsync(GetCategoriesListWithEventsQuery query, CancellationToken cancellationToken = default)
    {
        var all = await categories.GetAllWithEventsAsync(query.IncludeHistory, cancellationToken);

        return new GetCategoriesListWithEventsResponse(all
            .Select(c => new GetCategoriesListWithEventsResponse.Item(
                c.Id,
                c.Name,
                (c.Events ?? []).Select(e => new GetCategoriesListWithEventsResponse.Event(e.Id, e.Name, e.Date, e.CategoryId)).ToList()))
            .ToList());
    }
}
