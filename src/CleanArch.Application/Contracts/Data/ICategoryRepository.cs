using CleanArch.Domain.Entities;

namespace CleanArch.Application.Contracts.Data;

/// <summary>
/// Categories, as the use cases need them. Reads return detached entities. Entities returned by
/// <see cref="GetByIdAsync"/> are tracked: their changes are saved by <see cref="IUnitOfWork"/>.
/// </summary>
public interface ICategoryRepository
{
    /// <summary>The category to change or delete, or <c>null</c>.</summary>
    Task<Category> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>All categories, sorted by name.</summary>
    Task<IReadOnlyList<Category>> GetAllByNameAsync(CancellationToken cancellationToken = default);

    /// <summary>All categories with their events; past events only when <paramref name="includePastEvents"/>.</summary>
    Task<IReadOnlyList<Category>> GetAllWithEventsAsync(bool includePastEvents, CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> ExistsWithNameAsync(string name, CancellationToken cancellationToken = default);

    void Add(Category category);

    void Remove(Category category);
}
