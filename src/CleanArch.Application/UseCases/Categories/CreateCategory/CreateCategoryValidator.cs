using FluentValidation;

namespace CleanArch.Application.UseCases.Categories.CreateCategory;

public class CreateCategoryValidator : AbstractValidator<CreateCategoryCommand>
{
    public CreateCategoryValidator()
    {
        RuleFor(c => c.Name)
            .NotEmpty().WithMessage("{PropertyName} is required.")
            .MaximumLength(CategoryRules.NameMaxLength).WithMessage("{PropertyName} must not exceed {MaxLength} characters.");
    }
}
