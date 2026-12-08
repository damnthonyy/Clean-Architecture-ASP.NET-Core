# ADR 0008: Contracts named by need, not by implementing layer

- **Status:** Accepted
- **Date:** 2026-12-08

## Context

Application declares the interfaces it needs from the outside world in `Contracts/`, which outer layers implement (dependency inversion). The principle is right, but the folders are named after the layer expected to implement them: `Contracts/Persistence/` and `Contracts/Infrastructure/`.

Application should not know who implements its needs. The naming is already wrong: `IAuthenticationService` sits in `Contracts/Persistence/` although it mostly issues tokens and sends emails; it is split by need in [ADR 0011](0011-authentication-in-infrastructure.md).

Interfaces needed by Application also live outside it: `ILoggedInUserService` is in CrossCuttingConcerns, which Application does not reference ([ADR 0012](0012-remove-crosscuttingconcerns.md)).

## Decision

Group contracts by **capability**:

```
Application/Contracts/
├── Data/        IEventRepository, ICategoryRepository, IUnitOfWork
├── Identity/    IAccountStore, IAccessTokenIssuer, IAccountLinks, ICurrentUser
├── Messaging/   IEmailService
└── Export/      ICsvExporter, EventExportRow
```

Every interface Application depends on is declared in `Application/Contracts`, nowhere else.

## Consequences

- Swapping an implementation (SMTP to an email API, SQL Server to another store) changes no namespace in Application.
- `ILoggedInUserService` becomes `ICurrentUser` in `Contracts/Identity`.
- A contract that depends on one use case's types is avoided: types exchanged with a contract live next to it (`Contracts/Export/EventExportRow`, [ADR 0007](0007-vertical-slices.md)).

## Implementation notes

- Infrastructure folders follow the same names: `Messaging/` (was `Mail/`) and `Export/` (was `FileExport/`).
- `EventExportDto`, which a use case defined and the exporter consumed, becomes `Contracts/Export/EventExportRow`.
