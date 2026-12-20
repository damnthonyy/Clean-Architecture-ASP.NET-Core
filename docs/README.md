![.NET Core](https://github.com/Amitpnk/Clean-Architecture-ASP.NET-Core/workflows/.NET%20Core/badge.svg)

# Complete solution for Clean architecture using .NET Core

<br />
<p align="center">
  <a href="#">
    <img src="img/logo.png" alt="Logo" width="80" height="80">
  </a>

  <h3 align="center">Clean Architecture</h3>

  <p align="center">
    Complete solution template which is built on Clean Architecture with all essential feature using .NET Core!
    <br />
    <a href="https://amitpnk.github.io/Clean-Architecture-ASP.NET-Core"><strong>Explore the docs »</strong></a>
    <br />
    <br />
    <a href="https://marketplace.visualstudio.com/items?itemName=AmitNaik.CleanArchitecture">Download from Marketplace</a>
    ·
    <a href="https://github.com/Amitpnk/Clean-architecture-ASP.NET-Core/issues">Report Bug</a>
    ·
    <a href="https://github.com/Amitpnk/Clean-architecture-ASP.NET-Core/issues/new">Request Feature</a>
  </p>
</p>

## Give a Star! :star:
If you like or are using this project to learn or start your solution, please give it a star. Thanks!

## Support This Project

If you have found this project helpful, either as a library that you use or as a learning tool, please consider buying me a coffee:

<a href="https://www.buymeacoffee.com/codewithamit" target="_blank"><img src="https://www.buymeacoffee.com/assets/img/custom_images/orange_img.png" alt="Buy Me A Coffee" style="height: 41px !important;width: 174px !important" ></a>

## Clean Architecture

Clean Architecture was introduced by Robert C. Martin (Uncle Bob) to provide a better way to build applications in perspective of better testability, maintainability, and dependability on the infrastructures like databases and services

Domain in center and building layer top of it. You can call it as Domain-centric Architecture too.

Though layer architectures like onion, Hexagonal all vary somewhat in their details, they are very similar. All DDD approach have the same objective, which is the separation of concerns. 

### Reference

* [Clean Architecture by Robert C. Martin (Uncle Bob)](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html)

## About The Project

This project provides complete solution which is built on Clean Architecture with all essential features, CI/CD, best practice, testing Strategy using .NET 10.

![image](img/clean-architecture.png)

## Technology stack

Architecture Pattern

- [x] Clean architecture
- [x] (Includes)
    - [x] Screaming architecture-[Functional organisation design](http://blog.cleancoder.com/uncle-bob/2011/09/30/Screaming-Architecture.html)
    - [x] Onion architecture

Design Pattern
- [x] Use cases as vertical slices (`UseCases/{Area}/{UseCase}`: command or query, handler, validator, response), handlers injected directly into controllers
- [x] Result pattern (`Result` / `Error`): expected failures are return values, mapped to HTTP status codes in one place
- [ ] Decorator design pattern
- [x] Repository design pattern
- [x] Value Object pattern
- [x] Options pattern (`IOptions<JwtSettings>`, `IOptions<MailSettings>`)
- [x] Unit of work (`IUnitOfWork`: one save per use case)
- [x] Factory design pattern
 
Backend
- [x] Language: C#
- [x] Framework: .NET 10 (LTS), ASP.NET Core 10

UI
    - [x] JWT sign-in, registration and email confirmation, with protected routes
    - [x] Dashboard, categories, and events (list, details, create, edit, delete, CSV export)
    - [x] API errors (RFC 9457 problem details) shown inline, with validation messages

Database
- [x] MS SQL and Inmemory DB
- [x] DB Connectivity : Entity Framework Core 10 - Code First (migrations included)

Cloud server
- [x] Azure (deployment script)

Service
- [x] Web API (Restful service)
- [ ] gRPC
- [ ] Graphql

Feature
- [x] Dataseeding
- [x] Global exception handler (`IExceptionHandler` + RFC 9457 `ProblemDetails`)
- [x] Fluent validation
- [x] Serilog (console + rolling file)
- [x] Swagger UI (Swashbuckle, OpenAPI 3)
- [x] Advanced Pagination
- [x] API Versioning (Asp.Versioning)
- [x] User Auditing (audit columns + AuditTrails table)
- [x] Mailkit (Mail service)
- [ ] Hangfire
- [x] CORS (allowed origins from configuration)
- [x] Feature flags (Microsoft.FeatureManagement, e.g. `EnableEmailService`)
- [x] CSV export (CsvHelper) with a custom Swagger operation filter for file responses
- [x] `/info` endpoint (`MetaController`)
- [ ] BenchmarkDotNet

Authentication
- [x] JWT Authentication with ASP.NET Core Identity
- [x] Account flows: register, email confirmation, forgot password and reset password
- [ ] Refresh tokens (not implemented; see ADR 0011)
- [x] Role-based authorization: `CanRead` (every role) and `CanWrite` (Moderator, Admin, SuperAdmin) policies

Monitoring tool
- [x] Health check UI
- [x] Health checks: EF DbContext, SQL Server and external URL, exposed at `/healthz`
- [ ] Kibana dashboard  

Testing
- [x] Unit testing for every layer (xUnit v3, Moq, EF Core InMemory)
- [x] Integration testing (xUnit v3 + Testcontainers: real SQL Server in Docker; `WebApplicationFactory` for the API)

Caching
- [ ] Inmemory Caching
- [ ] Distributed Redis Caching

CI/CD
- [x] Task runner: GitHub Actions and CircleCI
- [x] CI quality gates: GitHub Actions matrix build (Debug and Release), coverlet coverage collection, EF Core migrations up-to-date check
- [ ] Coverage report: Sonarcloud.io
- [ ] Quality report: Codacy
- [x] Docker image (multi-stage Dockerfile) and docker-compose (API + SQL Server)
- [ ] Kubernetes
- [ ] Cloud server: Azure for cloud

Documentation
- [x] Conventional commit - commit and commit message    
- [x] Docsify

Tooling
- [x] Central package management (Directory.Packages.props) with NuGet vulnerability audit
- [x] SDK pinned via global.json; dotnet-ef as a local tool (dotnet-tools.json)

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

## Licence Used

[![GitHub license](https://img.shields.io/badge/license-MIT-blue.svg)](https://github.com/Amitpnk/Clean-architecture-ASP.NET-Core/blob/develop/LICENSE)

See the contents of the LICENSE file for details

## Contact

Having any issues or troubles getting started? Drop a mail to amit.naik8103@gmail.com or [Raise a Bug or Feature Request](https://github.com/Amitpnk/Clean-architecture-ASP.NET-Core/issues/new). Always happy to help.
