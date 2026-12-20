using FluentValidation;

namespace CleanArch.Application.UseCases.Events.CreateEvent;

/// <summary>Checks the shape of the input. "Scheduled in the future" is a rule of the Event entity (ADR 0004).</summary>
public class CreateEventValidator : AbstractValidator<CreateEventCommand>
{
    public CreateEventValidator()
    {
        RuleFor(e => e.Name)
            .NotEmpty().WithMessage("{PropertyName} is required.")
            .MaximumLength(EventRules.NameMaxLength).WithMessage("{PropertyName} must not exceed {MaxLength} characters.");
    }
}
