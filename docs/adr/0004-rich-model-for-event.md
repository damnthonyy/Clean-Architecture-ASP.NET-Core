# ADR 0004: Rich model for Event only

- **Status:** Accepted
- **Date:** 2026-12-08

## Context

Entities are anemic: only public getters and setters, no behaviour. Business rules live in FluentValidation validators, one per use case, and must be copied into every use case that needs them.

This has already produced a bug: `CreateEventCommandValidator` rejects a date in the past, `UpdateEventCommandValidator` does not. An event can be created in the future and then moved into the past.

Full Domain-Driven Design (aggregates, domain events, value objects everywhere) would be oversized for an application that is mostly CRUD.

## Decision

Apply a **"DDD light"** approach, entity by entity, only where real business rules exist:

- `Event` gets private setters, a constructor that enforces its invariants, and intention-revealing methods (`Reschedule`, `Rename`, `ChangeCategory`). A violated invariant throws a `DomainException`.
- `Category` stays a simple data holder: it has no business rule today.

To decide where a rule goes:

| The rule... | Where it goes | Example |
|---|---|---|
| must hold whatever the use case | The entity | "An event is never in the past" |
| checks the shape of user input | The validator | "Name is at most 50 characters" |
| needs the database to be checked | The handler or the validator | "No two events with the same name on the same date" |

The current time is passed in (from `TimeProvider`, [ADR 0012](0012-remove-crosscuttingconcerns.md)) so entities stay testable.

## Consequences

- A rule written in the entity cannot be forgotten by a future use case: the compiler rejects `@event.Date = ...`.
- Entity rules are unit-tested without a database.
- Mapping from commands onto entities with Mapster no longer works for `Event`; handlers call the entity's methods instead.
- EF Core needs a private parameterless constructor on `Event`.
- The same question is asked for every new entity, using the table above.

## Alternatives considered

- **Stay anemic everywhere.** Rejected: rules already diverge between use cases.
- **Full DDD.** Rejected: aggregates and domain events bring ceremony with no matching business complexity.

## Implementation notes

- The rule is "an event is never **scheduled** in the past": the constructor and `Reschedule` check it. Keeping the current date is always allowed, so an event that already took place can still be renamed. Without that exception, every past event would be frozen.
- `Event` checks three invariants: a name, a category, a date in the future. The maximum name length stays in the validators and the database column: it is a limit of the input and of the storage, not a business rule.
- Handlers turn a `DomainException` into a validation error (400). The message is in the problem's `detail`, not attached to a field: the entity does not know the shape of the request. Any other `DomainException` is a bug and ends as a 500.
- The current time comes from `TimeProvider`. The seed data passes a fixed creation date, so seeding never depends on the real clock.
- Two rules that need the database, and that had diverged the same way, move to the handlers:
  - `UpdateEvent` now refuses a name already used on the same day, like `CreateEvent` (409). An event keeping its own name and day is not a conflict.
  - `CreateEvent` and `UpdateEvent` refuse an unknown category with a 400 on `CategoryId`, instead of a 500 from the foreign key.
- EF Core materialises `Event` through its private constructor and private setters; the model and the migrations are unchanged.
- `Category` stays a simple data holder.
