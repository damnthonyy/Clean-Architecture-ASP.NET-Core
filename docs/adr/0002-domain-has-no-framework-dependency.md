# ADR 0002: Domain has no framework dependency

- **Status:** Accepted
- **Date:** 2026-12-08

## Context

`CleanArch.Domain.csproj` references the whole ASP.NET Core shared framework (`<FrameworkReference Include="Microsoft.AspNetCore.App" />`). It was added for two types only:

- `ApplicationUser`, which inherits from ASP.NET Core Identity's `IdentityUser`;
- `MailRequest`, whose attachments are `IFormFile`, an HTTP type.

Because every other project references Domain, this dependency leaks everywhere, and nothing stops new framework types from creeping into the core of the application.

## Decision

`CleanArch.Domain` has **no** `PackageReference` and **no** `FrameworkReference`. It depends on the .NET base class library only.

The rule is enforced automatically by architecture tests (NetArchTest or ArchUnitNET) that run in CI and fail when:

- Domain references any other project or any assembly outside the base class library;
- Application references Persistence, Infrastructure or Api;
- a controller in Api uses a type from Persistence or Infrastructure (only `Program.cs` and its registration extensions may, see [ADR 0014](0014-api-structure-and-authorization.md)).

## Consequences

- `ApplicationUser` and `MailRequest` must leave Domain ([ADR 0003](0003-what-belongs-in-domain.md), [ADR 0011](0011-authentication-in-infrastructure.md)).
- The `[Key]` data annotation on `BaseEntity` is removed; keys are configured in Persistence ([ADR 0010](0010-entity-configuration-in-persistence.md)).
- A framework upgrade can no longer force a change in Domain.
- Layer violations are caught by the build, not by code review.

## Alternatives considered

- **Keep the reference and rely on review.** Rejected: the current state shows that review alone did not prevent the drift.
