using FluentValidation;

namespace CleanArch.Application.UseCases.Categories.UpdateCategory;

public class UpdateCategoryValidator : AbstractValidator<UpdateCategoryCommand>
{
    public UpdateCategoryValidator()
    {
        RuleFor(c => c.Name)
            .NotEmpty().WithMessage("{PropertyName} is required.")
            .MaximumLength(CategoryRules.NameMaxLength).WithMessage("{PropertyName} must not exceed {MaxLength} characters.");
    }
}
