using CleanArch.Application.Contracts.Data;

namespace CleanArch.Application.UseCases.Categories.GetCategoriesList;

public class GetCategoriesListHandler(ICategoryRepository categories)
{
    public async Task<GetCategoriesListResponse> HandleAsync(CancellationToken cancellationToken = default)
    {
        var all = await categories.GetAllByNameAsync(cancellationToken);
        return new GetCategoriesListResponse(all.Select(c => new GetCategoriesListResponse.Item(c.Id, c.Name)).ToList());
    }
}
