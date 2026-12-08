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
