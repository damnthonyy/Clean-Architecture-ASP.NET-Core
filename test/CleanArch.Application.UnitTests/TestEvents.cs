using CleanArch.Domain.Entities;

namespace CleanArch.Application.UnitTests;

/// <summary>Builds events as the repository would return them.</summary>
internal static class TestEvents
{
    /// <summary>An event on <paramref name="date"/>, scheduled the day before (so any date is allowed, past ones too).</summary>
    public static Event On(DateTime date, string name = "Live", Guid? categoryId = null, string description = null) =>
        new(name, description, date, categoryId ?? Guid.NewGuid(), now: date.AddDays(-1)) { Id = Guid.NewGuid() };

    /// <summary>Sets the category navigation, as EF Core does with an Include.</summary>
    public static Event WithCategory(this Event @event, Category category)
    {
        typeof(Event).GetProperty(nameof(Event.Category))!.SetValue(@event, category);
        return @event;
    }
}
