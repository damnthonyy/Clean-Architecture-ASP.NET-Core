using CleanArch.Application.Contracts.Data;
using CleanArch.Domain.Entities;
using CleanArch.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Persistence.Repositories;

public class CategoryRepository(ApplicationDbContext dbContext, TimeProvider timeProvider) : ICategoryRepository
{
    public Task<Category> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Category>> GetAllByNameAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Categories.AsNoTracking()
            .OrderBy(c => c.Name)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Category>> GetAllWithEventsAsync(bool includePastEvents, CancellationToken cancellationToken = default)
    {
        var categories = dbContext.Categories.AsNoTracking();

        if (includePastEvents)
        {
            return await categories.Include(c => c.Events).ToListAsync(cancellationToken);
        }

        // Filtered include: past events are left out by the database, not in memory.
        var today = timeProvider.GetLocalNow().Date;
        return await categories.Include(c => c.Events.Where(e => e.Date >= today)).ToListAsync(cancellationToken);
    }

    public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Categories.AnyAsync(c => c.Id == id, cancellationToken);

    public Task<bool> ExistsWithNameAsync(string name, CancellationToken cancellationToken = default) =>
        dbContext.Categories.AnyAsync(c => c.Name == name, cancellationToken);

    public void Add(Category category) => dbContext.Categories.Add(category);

    public void Remove(Category category) => dbContext.Categories.Remove(category);
}
