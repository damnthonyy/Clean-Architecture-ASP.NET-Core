using CleanArch.Application.Common;
using CleanArch.Application.Contracts.Data;
using FluentValidation;

namespace CleanArch.Application.UseCases.Categories.UpdateCategory;

public class UpdateCategoryHandler(IValidator<UpdateCategoryCommand> validator, ICategoryRepository categories, IUnitOfWork unitOfWork)
{
    public async Task<Result> HandleAsync(UpdateCategoryCommand command, CancellationToken cancellationToken = default)
    {
        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToError();
        }

        var category = await categories.GetByIdAsync(command.CategoryId, cancellationToken);
        if (category is null)
        {
            return Error.NotFound("Category", command.CategoryId);
        }

        if (category.Name != command.Name && await categories.ExistsWithNameAsync(command.Name, cancellationToken))
        {
            return Error.Conflict("A category with the same name already exists.");
        }

        // The category is tracked: saving writes the changed columns only.
        category.Name = command.Name;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
