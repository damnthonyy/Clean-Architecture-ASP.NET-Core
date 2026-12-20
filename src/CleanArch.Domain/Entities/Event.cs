using CleanArch.Domain.Common;

namespace CleanArch.Domain.Entities;

/// <summary>
/// An event in the calendar. Its state only changes through its methods, which keep it valid (ADR 0004):
/// it always has a name and a category, and it is never scheduled in the past.
/// </summary>
/// <remarks>
/// Reading order: the data the event holds, how it is created, how it changes, then the internal checks.
/// <see cref="BaseEntity{TKey}"/> adds the <c>Id</c> and the audit columns (<c>CreatedBy</c>, <c>CreatedDate</c>, ...).
/// </remarks>
public class Event : BaseEntity<Guid>
{
    // ---------------------------------------------------------------------
    // Error messages, written once and reused by the handlers and the tests.
    // ---------------------------------------------------------------------

    public const string ScheduledInThePast = "An event must be scheduled in the future.";
    public const string NameRequired = "An event must have a name.";
    public const string CategoryRequired = "An event must belong to a category.";

    // ---------------------------------------------------------------------
    // Data: what an event holds. Anyone can read it; only the methods below can change it (private set).
    // ---------------------------------------------------------------------

    public string Name { get; private set; }
    public string Description { get; private set; }
    public DateTime Date { get; private set; }

    /// <summary>The category's id, stored in the database (foreign key).</summary>
    public Guid CategoryId { get; private set; }

    /// <summary>The whole category. Loaded by EF Core only when a query asks for it, null otherwise.</summary>
    public Category Category { get; private set; }

    // ---------------------------------------------------------------------
    // Creation
    // ---------------------------------------------------------------------

    /// <summary>
    /// Creates a new event: the only way for the application code to build one.
    /// The parameters are copied into the properties above, after the same checks as the methods below.
    /// </summary>
    /// <param name="now">The current time, from the application's clock.</param>
    public Event(string name, string description, DateTime date, Guid categoryId, DateTime now)
    {
        Rename(name);
        Description = description;
        EnsureInTheFuture(date, now);
        Date = date;
        ChangeCategory(categoryId);
    }

    /// <summary>
    /// Used by EF Core only: it creates an empty event, then fills the properties from the database row.
    /// Private, so the application code must use the constructor above.
    /// </summary>
    private Event()
    {
    }

    // ---------------------------------------------------------------------
    // Changes: each method checks its rule, then updates the data, or throws a DomainException.
    // ---------------------------------------------------------------------

    /// <summary>Changes the name, which cannot be empty.</summary>
    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException(NameRequired);
        }

        Name = name;
    }

    /// <summary>
    /// Moves the event to <paramref name="date"/>, which must be in the future. Keeping the current date
    /// is always allowed, so an event that already took place can still be renamed.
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

    /// <summary>Moves the event to another category. The id cannot be empty.</summary>
    public void ChangeCategory(Guid categoryId)
    {
        if (categoryId == Guid.Empty)
        {
            throw new DomainException(CategoryRequired);
        }

        CategoryId = categoryId;
    }

    // ---------------------------------------------------------------------
    // Internal checks, shared by the constructor and the methods.
    // ---------------------------------------------------------------------

    private static void EnsureInTheFuture(DateTime date, DateTime now)
    {
        if (date <= now)
        {
            throw new DomainException(ScheduledInThePast);
        }
    }
}
