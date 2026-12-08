using CleanArch.Application.Contracts.Persistence;
using CleanArch.Application.CQRS;
using CleanArch.Application.Exceptions;
using CleanArch.Domain.Entities;
using MapsterMapper;

namespace CleanArch.Application.Features.Categories.Commands.UpdateCategory;

public class UpdateCategoryCommandHandler(IMapper mapper, ICategoryRepository categoryRepository, IUnitOfWork unitOfWork)
    : CommandHandler<UpdateCategoryCommand>
{
    protected override async Task HandleAsync(UpdateCategoryCommand request, CancellationToken cancellationToken)
    {
        var categoryToUpdate = await categoryRepository.GetByIdAsync(request.CategoryId, cancellationToken)
            ?? throw new NotFoundException(nameof(Category), request.CategoryId);

        var validator = new UpdateCategoryCommandValidator();
        var validationResult = await validator.ValidateAsync(request, cancellationToken);

        if (validationResult.Errors.Count > 0)
            throw new ValidationException(validationResult);

        mapper.Map(request, categoryToUpdate);

        // The category is tracked: saving writes the changed columns only.
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
