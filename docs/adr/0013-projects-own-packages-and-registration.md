# ADR 0013: Each project declares its own packages and registers its own services

- **Status:** Accepted
- **Date:** 2026-12-08

## Context

- Infrastructure declares Serilog, HealthChecks and IdentityModel packages that none of its files use; Api uses them and only compiles because it inherits them transitively.
- Application declares `Newtonsoft.Json` and the ASP.NET Core framework reference without using them.
- `LoggedInUserService` and `DateTimeProvider` live in Infrastructure but are registered in Api's `Program.cs`.
- `AddValidatorsFromAssembly` registers validators that nothing injects.

Reading a project file no longer tells what the project depends on, and reading a registration method no longer tells what the project provides.

## Decision

- A project declares **exactly** the packages its own code uses.
- Each project exposes a single `Add<Layer>Services` extension method that registers **everything** it provides, and nothing else registers its types.
- Api's `Program.cs` only calls these methods; it does not register types from other projects.

## Consequences

- Removing or replacing a project fails at compile time where it is really used.
- Serilog and HealthChecks packages move to Api; unused packages are removed from Application.
- The architecture tests from [ADR 0002](0002-domain-has-no-framework-dependency.md) can check that Api's controllers do not use Infrastructure or Persistence types.
