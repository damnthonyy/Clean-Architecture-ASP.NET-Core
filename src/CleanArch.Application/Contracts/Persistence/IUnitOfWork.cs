namespace CleanArch.Application.Contracts.Persistence;

/// <summary>
/// Saves every change made through the repositories during a use case, all at once or not at all.
/// Repositories never save on their own.
/// </summary>
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
