[![CI](https://github.com/damnthonyy/Clean-Architecture-ASP.NET-Core/actions/workflows/dotnet-core.yml/badge.svg?branch=main)](https://github.com/damnthonyy/Clean-Architecture-ASP.NET-Core/actions/workflows/dotnet-core.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](../LICENSE)

<p align="center">
  <img src="img/logo.png" alt="Logo" width="80" height="80">
</p>

<h1 align="center">Clean Architecture with ASP.NET Core 10</h1>

<p align="center">
  A backend template built on Clean Architecture, where every structural choice is explained in a decision record.
  <br />
  <a href="architecture.md"><strong>Architecture</strong></a>
  ·
  <a href="adr/README.md"><strong>Decision records</strong></a>
  ·
  <a href="https://github.com/damnthonyy/Clean-Architecture-ASP.NET-Core/issues/new">Report a bug</a>
</p>

> Based on [Amitpnk/Clean-Architecture-ASP.NET-Core](https://github.com/Amitpnk/Clean-Architecture-ASP.NET-Core) by Amit P Naik (MIT licence).
> The project was then reviewed layer by layer; the code as it was before that review is kept on the `old` branch.

## Support

If this project helps you, you can [sponsor its development on GitHub](https://github.com/sponsors/damnthonyy).

## Clean Architecture

Clean Architecture, introduced by Robert C. Martin, puts the business rules at the centre and the frameworks at the edges.
Dependencies only point inwards: the Domain knows nothing about the database or HTTP, so it can be tested and changed on its own.

![image](img/clean-architecture.png)

| Project | Role |
| --- | --- |
| `CleanArch.Domain` | Business types and their rules (`Event`, `Category`). No dependency at all. |
| `CleanArch.Application` | Use cases: one folder per use case, with its request, handler, validator and response. Declares the contracts it needs (repositories, email, tokens). |
| `CleanArch.Persistence` | EF Core and ASP.NET Core Identity: database, repositories, migrations, audit trail. |
| `CleanArch.Infrastructure` | External services: email (MailKit), JWT tokens, CSV export. |
| `CleanArch.Api` | HTTP: controllers, authorization, error responses, configuration. |

These rules are checked by tests (`CleanArch.ArchitectureTests`), so a wrong dependency fails the build.

Reference: [The Clean Architecture, by Robert C. Martin](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html)

## Features

Design
- Use cases as vertical slices (`UseCases/{Area}/{UseCase}`), handlers injected directly into controllers
- Result pattern (`Result` / `Error`): expected failures are return values, mapped to HTTP status codes in one place
- Rich `Event` entity that guards its own rules (name, category, date in the future)
- Specific repositories and a unit of work (`IUnitOfWork`: one save per use case)
- Options pattern, validated at startup (`IOptions<JwtSettings>`, `IOptions<MailSettings>`)

Backend
- C#, .NET 10 (LTS), ASP.NET Core 10
- SQL Server with Entity Framework Core 10, code first, migrations included
- REST API, versioned (`api/v1/...`, Asp.Versioning)
- FluentValidation
- Global exception handler and RFC 9457 problem details for every error, 401 and 403 included
- Serilog (console and rolling file)
- Swagger UI (Development only)
- CORS, allowed origins from configuration
- Feature flags (Microsoft.FeatureManagement): emails are logged instead of sent while `EnableEmailService` is off
- Email with MailKit
- CSV export (CsvHelper)
- Audit columns and an `AuditTrails` table that never stores passwords or tokens
- `/info` endpoint

Authentication
- JWT authentication with ASP.NET Core Identity
- Register, email confirmation, forgot password and reset password
- Role-based authorization: `CanRead` (every role) and `CanWrite` (Moderator, Admin, SuperAdmin)
- No secret in the repository; demo accounts are created in Development only
- Not included: refresh tokens (see ADR 0011)

Monitoring
- Health checks (EF Core context and SQL Server) at `/healthz`, and a health check UI

Testing
- Unit tests for every layer (xUnit v3, Moq, EF Core InMemory)
- Integration tests against a real SQL Server in Docker (Testcontainers) and through `WebApplicationFactory`
- Architecture tests (ArchUnitNET)

CI/CD and tooling
- GitHub Actions: Debug and Release build, tests, coverage collection, EF Core migrations up-to-date check
- Docker image (multi-stage Dockerfile) and docker-compose (API and SQL Server)
- Azure deployment script (`deploy/`)
- Central package management (`Directory.Packages.props`) with NuGet vulnerability audit
- SDK pinned in `global.json`; `dotnet-ef` as a local tool
- Conventional commits; documentation served with Docsify

## Architecture

How the layers are cut, where things go and why: [architecture.md](architecture.md).
Each decision is recorded in [adr/](adr/README.md).

## Running with Docker

```bash
docker compose up --build
```

This starts SQL Server 2022 and the API in the `Development` environment: pending migrations are applied and the demo accounts are created on startup.

| What | URL |
| --- | --- |
| Swagger | http://localhost:8080/swagger |
| Health check UI | http://localhost:8080/healthcheck-ui |

Sign in with `superadmin@example.com` (SuperAdmin) or `basicuser@example.com` (Basic), password `Password@123` (`DemoAccounts:Password` in `appsettings.Development.json`). Override the SQL `sa` password with the `SA_PASSWORD` environment variable.

## Running locally

The API needs SQL Server; see `ConnectionStrings` in `appsettings.json`.

```bash
dotnet run --project src/CleanArch.Api --launch-profile CleanArch.Api   # https://localhost:5001
```

Only in `Development`:

- pending migrations are applied on startup;
- the demo accounts are created (see above);
- Swagger UI is published at `/swagger`.

In any other environment, apply migrations from the deployment pipeline before starting the API:

```bash
dotnet ef database update --project src/CleanArch.Persistence --startup-project src/CleanArch.Api --context ApplicationDbContext
```

No account is created outside `Development`: create the first administrator yourself.

The front end lives in its own repository. Its origin must be listed in the API's `CORS:AllowedOrigins`;
`http://localhost:3000` already is.

## Configuration and secrets

No secret is stored in the repository.

| Setting | Development | Other environments |
| --- | --- | --- |
| `JwtSettings:Key` (at least 32 bytes) | Optional. Without it, a temporary key is generated at startup and tokens stop working after a restart. To keep one: `dotnet user-secrets set "JwtSettings:Key" "<value>" --project src/CleanArch.Api` | **Required** (`JwtSettings__Key` environment variable or a secret store). The API refuses to start without it. |
| `PublicUrls:Api` | `https://localhost:5001` (in `appsettings.Development.json`) | **Required**: the public base URL of the API, used in the links emailed to users. |
| `Notifications:AdminEmail` | Optional | Optional. Receives an email when an event is created. |
| `FeatureManagement:EnableEmailService` | `false`: emails are written to the log instead of being sent. | Set to `true` wherever real users register. While it is `false`, confirmation links and reset codes end up in the logs. |
| `MailSettings:Mail`, `Password`, `Host`, `Port` | Only if you turn emails on: `dotnet user-secrets set "MailSettings:Password" "<value>" --project src/CleanArch.Api` | **Required** when emails are on (`MailSettings__Password`, ...). The API refuses to start if one is missing. |
| `DemoAccounts:Password` | `Password@123` (in `appsettings.Development.json`) | Not used. |

The JWT key that used to be committed in `appsettings.json` is public: never use it in any environment.

## Tests

| Project | Framework | Covers |
| --- | --- | --- |
| `CleanArch.Domain.UnitTests` | xUnit v3 | `ValueObject`, entities, `Event` invariants |
| `CleanArch.Application.UnitTests` | xUnit v3 | Every use case handler and validator (account use cases included), `Result`, service registration |
| `CleanArch.Infrastructure.UnitTests` | xUnit v3 | CSV export, JWT issuing, service registration |
| `CleanArch.Persistence.UnitTests` | xUnit v3 | Repositories, audit trail, seed data and seed ids, `AccountStore` (real Identity over EF InMemory) |
| `CleanArch.Api.UnitTests` | xUnit v3 | `Result` to HTTP mapping, global exception handler, current user, account links, JWT signing key, Swagger schema ids and file-result filter |
| `CleanArch.Persistence.IntegrationTests` | xUnit v3 | Migrations and repositories against real SQL Server |
| `CleanArch.Api.IntegrationTests` | xUnit v3 | HTTP endpoints, status codes and JWT auth against real SQL Server (emails captured in memory) |
| `CleanArch.ArchitectureTests` | xUnit v3 + ArchUnitNET | Dependency rules between layers: Domain has no dependency, Application knows neither HTTP nor EF Core, controllers only call use cases |

The integration tests use [Testcontainers](https://dotnet.testcontainers.org/) to start a throwaway SQL Server
container per test assembly, so Docker must be running. To run only the unit tests:

```bash
dotnet test CleanArch.sln --filter "FullyQualifiedName!~IntegrationTests"
```

## Licence

MIT. See [LICENSE](../LICENSE): it keeps the original copyright notice next to this project's.

## Contact

Questions, bugs or ideas: [open an issue](https://github.com/damnthonyy/Clean-Architecture-ASP.NET-Core/issues/new).
