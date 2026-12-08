using CleanArch.Domain.Entities;

namespace CleanArch.Application.Contracts.Persistence;

/// <summary>
/// Events, as the use cases need them. Reads return detached entities. Entities returned by
/// <see cref="GetByIdAsync"/> are tracked: their changes are saved by <see cref="IUnitOfWork"/>.
/// </summary>
public interface IEventRepository
{
    /// <summary>The event to change or delete, or <c>null</c>.</summary>
    Task<Event> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>The event with its category, read-only, or <c>null</c>.</summary>
    Task<Event> GetWithCategoryAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>All events, earliest first.</summary>
    Task<IReadOnlyList<Event>> GetAllByDateAsync(CancellationToken cancellationToken = default);

    /// <summary>Whether an event with this name exists on the same day.</summary>
    Task<bool> ExistsWithNameOnDayAsync(string name, DateTime date, CancellationToken cancellationToken = default);

    void Add(Event @event);

    void Remove(Event @event);
}
