using FluentValidation;

namespace CleanArch.Application.UseCases.Events.UpdateEvent;

public class UpdateEventValidator : AbstractValidator<UpdateEventCommand>
{
    public UpdateEventValidator()
    {
        RuleFor(e => e.Name)
            .NotEmpty().WithMessage("{PropertyName} is required.")
            .MaximumLength(EventRules.NameMaxLength).WithMessage("{PropertyName} must not exceed {MaxLength} characters.");
    }
}
