using CleanArch.Application.Contracts.Persistence;
using CleanArch.Persistence.Context;

namespace CleanArch.Persistence.Repositories;

/// <summary>One DbContext per request: saving it commits every repository's changes in one transaction.</summary>
public class UnitOfWork(ApplicationDbContext dbContext) : IUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
