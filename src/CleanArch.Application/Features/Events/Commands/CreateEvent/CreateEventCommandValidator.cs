using CleanArch.Application.Contracts.Persistence;
using FluentValidation;

namespace CleanArch.Application.Features.Events.Commands.CreateEvent;

public class CreateEventCommandValidator : AbstractValidator<CreateEventCommand>
{
    private readonly IEventRepository _eventRepository;
    public CreateEventCommandValidator(IEventRepository eventRepository, TimeProvider timeProvider)
    {
        _eventRepository = eventRepository;

        RuleFor(p => p.Name)
            .NotEmpty().WithMessage("{PropertyName} is required.")
            .NotNull()
            .MaximumLength(50).WithMessage("{PropertyName} must not exceed 50 characters.");

        RuleFor(p => p.Date)
            .NotEmpty().WithMessage("{PropertyName} is required.")
            .NotNull()
            // Read the clock at validation time, not once when the validator is built.
            .GreaterThan(_ => timeProvider.GetLocalNow().DateTime);

        RuleFor(e => e)
            .MustAsync(NoEventWithSameNameOnSameDay)
            .WithMessage("An event with the same name and date already exists.");
    }

    private async Task<bool> NoEventWithSameNameOnSameDay(CreateEventCommand e, CancellationToken token)
    {
        return !await _eventRepository.ExistsWithNameOnDayAsync(e.Name, e.Date, token);
    }
}