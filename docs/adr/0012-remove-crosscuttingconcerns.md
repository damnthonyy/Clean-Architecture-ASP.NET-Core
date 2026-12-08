# ADR 0012: Remove CrossCuttingConcerns, use TimeProvider

- **Status:** Accepted
- **Date:** 2026-12-08

## Context

`CleanArch.CrossCuttingConcerns` contains:

- `ILoggedInUserService` (who is logged in), used by Persistence;
- `IDateTimeProvider` (current time), used by Persistence;
- a Swagger operation filter (`FileResultContentType*`), used by Api, which makes the project depend on Swashbuckle.

A "cross-cutting" project has no place in the Clean Architecture rings: it sits next to everything and becomes a catch-all. **Application does not reference it**, which is why `CreateEventCommandValidator` uses `DateTime.Now` directly and cannot be tested at a fixed date.

Since .NET 8, the base class library provides `TimeProvider`, with `FakeTimeProvider` for tests.

## Decision

Delete the project and move each element where it belongs:

| Element | New home |
|---|---|
| `IDateTimeProvider` and `DateTimeProvider` | Removed, replaced by `TimeProvider.System` |
| `ILoggedInUserService` | `Application/Contracts/Identity/ICurrentUser` ([ADR 0008](0008-contracts-named-by-need.md)) |
| `LoggedInUserService` (reads `HttpContext`) | Api |
| Swagger filter | `Api/Swagger/` |

`DateTime.Now` and `DateTime.UtcNow` are not used anywhere in the solution; code asks `TimeProvider` for the time.

## Consequences

- Application can use the current time and the current user, and its rules become testable at a fixed date.
- One project less. The tests of the moved classes follow them (`CurrentUser` and the Swagger filter are tested in `CleanArch.Api.UnitTests`); `DateTimeProvider` and its tests are deleted.
