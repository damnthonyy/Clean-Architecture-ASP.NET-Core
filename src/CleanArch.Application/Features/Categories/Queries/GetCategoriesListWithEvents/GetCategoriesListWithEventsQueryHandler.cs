using MapsterMapper;
using CleanArch.Application.Contracts.Persistence;
using CleanArch.Application.CQRS;

namespace CleanArch.Application.Features.Categories.Queries.GetCategoriesListWithEvents;

public class GetCategoriesListWithEventsQueryHandler(IMapper mapper, ICategoryRepository categoryRepository)
    : IQueryHandler<GetCategoriesListWithEventsQuery, List<CategoryEventListVm>>
{
    public async Task<List<CategoryEventListVm>> Handle(GetCategoriesListWithEventsQuery request, CancellationToken cancellationToken)
    {
        var list = await categoryRepository.GetAllWithEventsAsync(request.IncludeHistory, cancellationToken);
        return mapper.Map<List<CategoryEventListVm>>(list);
    }
}