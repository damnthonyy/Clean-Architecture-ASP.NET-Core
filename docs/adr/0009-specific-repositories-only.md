# ADR 0009: Specific repositories only, remove the generic repository and IHasKey

- **Status:** Accepted
- **Date:** 2026-12-08

## Context

Application exposes `IGenericRepositoryAsync<T>` (`GetByIdAsync`, `ListAllAsync`, `AddAsync`, `UpdateAsync`, `DeleteAsync`, `GetPagedResponseAsync`), implemented by `GenericRepository<T>` in Persistence. Specific repositories inherit from it. Problems:

- `ListAllAsync` loads whole tables; list queries then sort in memory.
- Every write method calls `SaveChangesAsync`, so a use case with two writes cannot be all-or-nothing.
- `GetByIdAsync(Guid)` hard-codes the key type.
- `GetPagedResponseAsync` is never called.
- Handlers mix `IGenericRepositoryAsync<Category>` and `ICategoryRepository` with no rule.
- `IsCategoryName` and `IsEventNameAndDateUnique` run synchronous queries wrapped in `Task.FromResult`.

`IHasKey<T>` ("I have an Id") is implemented by entities but consumed by nothing: EF Core already knows each entity's key.

## Decision

- Remove `IGenericRepositoryAsync<T>` from Application.
- Each repository interface exposes **exactly** the operations its use cases need, with intention-revealing names (`GetUpcomingAsync`, `ExistsWithNameAsync`), filtering, sorting and projecting in the database.
- Repositories do not save. A separate `IUnitOfWork.SaveChangesAsync()` commits all changes of a use case at once.
- Code shared by repositories may live in an `internal` base class in Persistence, invisible to Application.
- All queries are asynchronous (`AnyAsync`, `ToListAsync`).
- Remove `IHasKey<T>`.

## Consequences

- No use case can accidentally load a whole table.
- A use case either saves everything or nothing.
- Slightly more code per repository, in exchange for explicit queries.

## Alternatives considered

- **Keep the generic repository.** Rejected for the reasons above.
- **No repository, handlers use the DbContext directly.** Rejected: Application would depend on Entity Framework Core, breaking the dependency rule.
