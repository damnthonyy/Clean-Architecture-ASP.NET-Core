using CleanArch.Application.Contracts.Persistence;
using CleanArch.Domain.Entities;
using CleanArch.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Persistence.Repositories;

public class EventRepository(ApplicationDbContext dbContext) : IEventRepository
{
    public Task<Event> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Events.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public Task<Event> GetWithCategoryAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Events.AsNoTracking()
            .Include(e => e.Category)
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Event>> GetAllByDateAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Events.AsNoTracking()
            .OrderBy(e => e.Date)
            .ToListAsync(cancellationToken);

    public Task<bool> ExistsWithNameOnDayAsync(string name, DateTime date, CancellationToken cancellationToken = default) =>
        dbContext.Events.AnyAsync(e => e.Name == name && e.Date.Date == date.Date, cancellationToken);

    public void Add(Event @event) => dbContext.Events.Add(@event);

    public void Remove(Event @event) => dbContext.Events.Remove(@event);
}
