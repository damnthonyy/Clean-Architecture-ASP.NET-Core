# ADR 0010: Entity configuration in Persistence

- **Status:** Accepted
- **Date:** 2026-12-08

## Context

`ApplicationDbContext` calls `ApplyConfigurationsFromAssembly`, but no `IEntityTypeConfiguration` exists. Entities are mapped by convention plus a `[Key]` attribute in Domain. As a result:

- `Name` columns are `nvarchar(max)` while validators limit them to 50 characters;
- a persistence concern (`[Key]`) lives in Domain.

A loop forces `decimal` columns to `decimal(18,2)`, but no entity has a decimal property.

## Decision

- Each entity has a configuration class in `Persistence/Configurations/` (`EventConfiguration`, `CategoryConfiguration`, `AuditTrailConfiguration`) that declares keys, lengths, required columns, relationships and indexes.
- The `[Key]` attribute is removed from Domain.
- The unused decimal loop is removed; precision is declared per property when a decimal appears.

## Consequences

- The database schema matches the business limits; a new migration applies the column changes.
- Domain stays free of persistence attributes ([ADR 0002](0002-domain-has-no-framework-dependency.md)).
- A unique index on `(Name, Date)` for events can back up the uniqueness rule at database level.

## Implementation notes

- Migration `ConfigureEntityColumns`: `Name` is `nvarchar(50) NOT NULL` for categories and events; `CreatedBy`, `LastModifiedBy` and `AuditTrails.UserId` are `nvarchar(450)` like the Identity user id; `AuditTrails.Type` and `TableName` are required and bounded. It only alters columns; a `NULL` name in existing data becomes an empty string.
- Deleting a category still deletes its events (cascade), now declared explicitly.
- No unique index on events: the rule is "same name on the same *day*", which an index on `(Name, Date)` does not express.
