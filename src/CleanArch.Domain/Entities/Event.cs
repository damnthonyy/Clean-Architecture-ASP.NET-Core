using CleanArch.Domain.Common;

namespace CleanArch.Domain.Entities;

/// <summary>
/// An event in the calendar. Its state only changes through its methods, which keep it valid (ADR 0004):
/// it always has a name and a category, and it is never scheduled in the past.
/// </summary>
public class Event : BaseEntity<Guid>
{
    public const string ScheduledInThePast = "An event must be scheduled in the future.";
    public const string NameRequired = "An event must have a name.";
    public const string CategoryRequired = "An event must belong to a category.";

    /// <param name="now">The current time, from the application's clock.</param>
    public Event(string name, string description, DateTime date, Guid categoryId, DateTime now)
    {
        Rename(name);
        Description = description;
        EnsureInTheFuture(date, now);
        Date = date;
        ChangeCategory(categoryId);
    }

    // For EF Core, which sets the properties itself when it loads an event.
    private Event()
    {
    }

    public string Name { get; private set; }
    public string Description { get; private set; }
    public DateTime Date { get; private set; }
    public Guid CategoryId { get; private set; }
    public Category Category { get; private set; }

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException(NameRequired);
        }

        Name = name;
    }

    /// <summary>
    /// Moves the event to <paramref name="date"/>. Keeping the current date is always allowed,
    /// so an event that already took place can still be renamed.
    /// </summary>
    public void Reschedule(DateTime date, DateTime now)
    {
        if (date == Date)
        {
            return;
        }

        EnsureInTheFuture(date, now);
        Date = date;
    }

    public void ChangeCategory(Guid categoryId)
    {
        if (categoryId == Guid.Empty)
        {
            throw new DomainException(CategoryRequired);
        }

        CategoryId = categoryId;
    }

    private static void EnsureInTheFuture(DateTime date, DateTime now)
    {
        if (date <= now)
        {
            throw new DomainException(ScheduledInThePast);
        }
    }
}
