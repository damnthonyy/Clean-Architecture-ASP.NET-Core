namespace CleanArch.Application.UseCases.Categories.GetCategoriesList;

public sealed record GetCategoriesListResponse(IReadOnlyList<GetCategoriesListResponse.Item> Items)
{
    public sealed record Item(Guid CategoryId, string Name);
}
