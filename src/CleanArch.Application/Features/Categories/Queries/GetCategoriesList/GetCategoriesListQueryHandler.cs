using MapsterMapper;
using CleanArch.Application.Contracts.Persistence;
using CleanArch.Domain.Entities;
using CleanArch.Application.CQRS;

namespace CleanArch.Application.Features.Categories.Queries.GetCategoriesList;

public class GetCategoriesListQueryHandler(IMapper mapper, ICategoryRepository categoryRepository)
    : IQueryHandler<GetCategoriesListQuery, List<CategoryListVm>>
{
    public async Task<List<CategoryListVm>> Handle(GetCategoriesListQuery request, CancellationToken cancellationToken)
    {
        var allCategories = await categoryRepository.GetAllByNameAsync(cancellationToken);
        return mapper.Map<List<CategoryListVm>>(allCategories);
    }
}