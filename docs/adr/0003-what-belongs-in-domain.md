# ADR 0003: What belongs in Domain

- **Status:** Accepted
- **Date:** 2026-12-08

## Context

Domain is the only project referenced by every other one, so it became the place where any type needed by two layers was dropped. Today it contains, next to real business entities:

- an HTTP response envelope (`BaseResponse<T>`);
- a network helper doing a DNS lookup (`IpHelper`);
- configuration classes bound from `appsettings.json` (`JwtSettings`, `MailSettings`, `AppSettings`, `ApplicationDetail`, `CORS`);
- API request/response DTOs with validation and serialization attributes (`AuthenticationRequest`, `RegistrationRequest`, ...);
- authentication plumbing (`ApplicationUser`, `RefreshToken`);
- persistence-only types (`AuditTrail`, `AuditType`, the seed ids in `Constants`);
- a folder named `Services/` that contains no service.

## Decision

A type belongs in Domain only if **both** are true:

1. **A business expert would understand its name.** It is part of the vocabulary shared with the business (the *ubiquitous language*): `Event`, `Category`, `Roles` pass; `JwtSettings`, `BaseResponse`, `AuditType`, `RefreshToken` do not.
2. **It compiles with no package and no framework** ([ADR 0002](0002-domain-has-no-framework-dependency.md)).

Base building blocks (`BaseEntity`, `AuditableEntity`, `ValueObject`) are the exception to rule 1: they are the grammar used to write business concepts. They live in `Domain/Common` and must still satisfy rule 2.

Target layout:

```
CleanArch.Domain/
├── Common/      BaseEntity, AuditableEntity, ValueObject, DomainException
├── Entities/    Event, Category
└── Enums/       Roles
```

Every other type moves to the layer that uses it:

| Type | New home |
|---|---|
| `BaseResponse<T>` | Removed, replaced by `Result` ([ADR 0005](0005-result-for-expected-failures.md)) |
| `IpHelper` | Removed, replaced by a client-context service in Api ([ADR 0014](0014-api-structure-and-authorization.md)) |
| `JwtSettings`, `MailSettings` | Infrastructure ([ADR 0011](0011-authentication-in-infrastructure.md)) |
| `AppSettings`, `ApplicationDetail`, `CORS` | Api |
| Authentication request/response DTOs | Application |
| `MailRequest` | Application, with attachments that are not `IFormFile` |
| `ApplicationUser` | Persistence ([ADR 0011](0011-authentication-in-infrastructure.md)) |
| `RefreshToken` | Removed: it is generated but never stored, returned or used |
| `AuditTrail`, `AuditType` | Persistence |
| `Constants` (seed ids) | Persistence, next to the seeds |
| `IHasKey` | Removed ([ADR 0009](0009-specific-repositories-only.md)) |

The folder `Enum` is renamed `Enums`: the namespace `CleanArch.Domain.Enum` hides `System.Enum`.

## Consequences

- Domain only changes for business reasons.
- Rule 1 is a judgement call; when in doubt, the type stays out of Domain.
- `IpHelper` was also wrong: it returned the server's address, not the client's, so `CreatedByIp` and the `ip` claim always held the same value. Removing it fixes that.

## Implementation notes

Where each type went:

| Type | Now |
|---|---|
| `MailRequest` | `Application/Contracts/Messaging`; attachments are `MailAttachment(FileName, ContentType, Content)` records |
| `MailSettings` | `Infrastructure/Messaging` |
| `AppSettings`, `ApplicationDetail`, `CORS` | `Api/Configuration`; `CORS` is renamed `CorsSettings` (the configuration section keeps its name) |
| `AuditTrail`, `AuditType` | `Persistence/Auditing`, with `AuditEntry`; the migration snapshots name the new CLR type, the table is unchanged |
| `Constants` | `Persistence/Context/Seeds/Identity/SeedIds`, with explicit names (`BasicRole`, `BasicUser`) |
| `FeatureManagement` enum | Not in the table above: a feature flag is not business vocabulary. Replaced by `Application/Settings/FeatureFlags` constants |

Domain now holds `Common/` (`BaseEntity`, `AuditableEntity`, `ValueObject`, `DomainException`), `Entities/` (`Event`, `Category`) and `Enums/` (`Roles`). `Roles` stays: role names are part of the business vocabulary ("an admin can...").
