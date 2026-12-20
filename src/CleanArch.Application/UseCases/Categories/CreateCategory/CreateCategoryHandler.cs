using CleanArch.Application.Common;
using CleanArch.Application.Contracts.Data;
using CleanArch.Domain.Entities;
using FluentValidation;

namespace CleanArch.Application.UseCases.Categories.CreateCategory;

public class CreateCategoryHandler(IValidator<CreateCategoryCommand> validator, ICategoryRepository categories, IUnitOfWork unitOfWork)
{
    public async Task<Result<Guid>> HandleAsync(CreateCategoryCommand command, CancellationToken cancellationToken = default)
    {
        var validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToError();
        }

        if (await categories.ExistsWithNameAsync(command.Name, cancellationToken))
        {
            return Error.Conflict("A category with the same name already exists.");
        }

        var category = new Category { Name = command.Name };
        categories.Add(category);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return category.Id;
    }
}
