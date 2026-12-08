using FluentValidation;

namespace CleanArch.Application.UseCases.Events.CreateEvent;

public class CreateEventValidator : AbstractValidator<CreateEventCommand>
{
    public CreateEventValidator(TimeProvider timeProvider)
    {
        RuleFor(e => e.Name)
            .NotEmpty().WithMessage("{PropertyName} is required.")
            .MaximumLength(EventRules.NameMaxLength).WithMessage("{PropertyName} must not exceed {MaxLength} characters.");

        RuleFor(e => e.Date)
            .NotEmpty().WithMessage("{PropertyName} is required.")
            // Read the clock at validation time, not once when the validator is built.
            .GreaterThan(_ => timeProvider.GetLocalNow().DateTime).WithMessage("{PropertyName} must be in the future.");
    }
}
