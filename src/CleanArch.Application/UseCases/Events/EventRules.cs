using CleanArch.Application.Common;

namespace CleanArch.Application.UseCases.Events;

/// <summary>
/// Input limits and errors shared by the event use cases. The database columns match the limits (EventConfiguration).
/// The rules that hold whatever the use case live in the <see cref="Domain.Entities.Event"/> entity (ADR 0004).
/// </summary>
public static class EventRules
{
    public const int NameMaxLength = 50;

    public const string DuplicateOnSameDay = "An event with the same name already exists on that day.";

    public static Error UnknownCategory(Guid categoryId) =>
        Error.Validation(new Dictionary<string, string[]> { ["CategoryId"] = [$"Category {categoryId} does not exist."] });
}
