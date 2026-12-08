using CleanArch.Application.Common;
using CleanArch.Application.Contracts.Data;

namespace CleanArch.Application.UseCases.Categories.DeleteCategory;

/// <summary>Deletes the category and, by cascade, its events. Takes the id only: no command type.</summary>
public class DeleteCategoryHandler(ICategoryRepository categories, IUnitOfWork unitOfWork)
{
    public async Task<Result> HandleAsync(Guid categoryId, CancellationToken cancellationToken = default)
    {
        var category = await categories.GetByIdAsync(categoryId, cancellationToken);
        if (category is null)
        {
            return Error.NotFound("Category", categoryId);
        }

        categories.Remove(category);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
