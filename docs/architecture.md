# Architecture

This page explains what each project is for, where things go, and why. The reasons behind each rule are in the
[architecture decision records](adr/README.md).

> This describes the **target** architecture. The migration is in progress on the `refactor/architecture-review`
> branch; the original code is kept on the `old` branch.

## The layers in one picture

```
        ┌──────────────────────────────────────────────┐
        │  Api            (HTTP: controllers, auth)    │
        │  ┌───────────────────┐ ┌───────────────────┐ │
        │  │ Persistence       │ │ Infrastructure    │ │
        │  │ (database)        │ │ (email, CSV, JWT) │ │
        │  └─────────┬─────────┘ └─────────┬─────────┘ │
        └────────────┼─────────────────────┼───────────┘
                     ▼                     ▼
              ┌──────────────────────────────────┐
              │  Application  (use cases)        │
              │      ┌────────────────────┐      │
              │      │ Domain (business)  │      │
              │      └────────────────────┘      │
              └──────────────────────────────────┘
```

Arrows point **inwards only**. Domain knows nobody. Application knows Domain. Persistence and Infrastructure know
Application. Api knows everyone, because it assembles the application at startup (it is the *composition root*).

## What each layer does: a restaurant

| Layer | In a restaurant | In this code | It never... |
|---|---|---|---|
| **Domain** | The house rules: what a dish is, what makes it valid | `Event`, `Category`, their rules (an event cannot be scheduled in the past) | ...knows about databases, HTTP or any package |
| **Application** | The kitchen: one written procedure per order type | One folder per use case: `CreateEvent`, `GetEventsList`... | ...knows *who* stores data or sends emails |
| **Persistence** | The pantry | EF Core `DbContext`, repositories, migrations, seeds | ...decides a business rule |
| **Infrastructure** | The suppliers and the delivery service | Email (MailKit), CSV export, JWT issuing | ...decides a business rule |
| **Api** | The waiter | Controllers, authentication, error responses, Swagger | ...cooks: no business logic in a controller |

The kitchen does not care which supplier delivers the tomatoes. It fills in an order form ("I need tomatoes"), and
whoever is hired fulfils it. In code, the order forms are the **contracts**: interfaces declared in Application
(`IEmailService`) and implemented outside (`EmailService` in Infrastructure). Changing supplier changes nothing in
the kitchen.

## Application, the busiest layer

Application holds three families of things, each in its own folder:

```
CleanArch.Application/
├── UseCases/     what the application does: one folder per use case
├── Contracts/    what it needs from outside: interfaces, grouped by need
└── Common/       small shared building blocks: Result, Error
```

### UseCases: one folder, one thing a user can do

```
UseCases/
└── Events/
    ├── CreateEvent/
    │   ├── CreateEventCommand.cs      input
    │   ├── CreateEventValidator.cs    checks the input
    │   └── CreateEventHandler.cs      does the work, returns Result<Guid>
    └── GetEventsList/
        ├── GetEventsListQuery.cs      input
        ├── GetEventsListHandler.cs    does the work
        └── GetEventsListResponse.cs   output
```

To understand a use case, open one folder. To delete it, delete one folder.

### Contracts: grouped by need, not by who implements them

```
Contracts/
├── Data/        IEventRepository, ICategoryRepository, IUnitOfWork
├── Identity/    IAccountStore, IAccessTokenIssuer, IAccountLinks, ICurrentUser
├── Messaging/   IEmailService
└── Export/      ICsvExporter
```

## Where are the DTOs?

There is **no `Dtos/` folder, on purpose**. A DTO (data transfer object) is a plain class that carries data across a
boundary, and each one belongs to the use case that defines that boundary. Data takes three shapes:

| Shape | Example | Where it lives | Who sees it |
|---|---|---|---|
| **Input** | `CreateEventCommand`, `GetEventsListQuery` | In the use-case folder | Api builds it from the HTTP request |
| **Output** | `GetEventsListResponse`, `GetEventDetailResponse` | In the use-case folder | Api returns it as JSON |
| **Entity** | `Event`, `Category` | Domain | Application and Persistence only; **never returned by the API** |

Example: `GET /api/v1/events` → the controller calls `GetEventsListHandler` → the handler asks `IEventRepository`
for the events → it returns a `GetEventsListResponse` whose `Items` hold id, name and date, not the `Event` entities.

### Naming: the suffix tells the direction

Every type in a use-case folder is named **use case + suffix**. The use case starts with a verb and is the folder name.

| Suffix | Means | Example |
|---|---|---|
| `Command` | input, changes state | `CreateEventCommand` |
| `Query` | input, only reads | `GetEventDetailQuery` |
| `Response` | output | `GetEventDetailResponse` |
| `Handler` | does the work | `CreateEventHandler` |
| `Validator` | checks the input | `CreateEventValidator` |

So `Command` or `Query` means it comes in, `Response` means it goes out, and the prefix tells which use case owns it.

- At most one `Response` per use case. If the use case returns only an id or nothing, there is none.
- A list is wrapped: `GetEventsListResponse { Items }`.
- A type inside an output is a nested record: `GetEventDetailResponse.Category`. Nobody else can reuse it by accident.
- `Dto`, `Vm` and `Request` are not used in Application. `Request` is kept for HTTP bodies in Api.

Why not one central folder? Because two use cases would soon share a DTO, then one of them needs an extra field and
the other one changes by accident. Details and the list of renames: [ADR 0007](adr/0007-vertical-slices.md).

## Where do I add...?

| I want to... | Add it in |
|---|---|
| a business rule ("an event is scheduled in the future") | Domain, on the entity |
| a new thing the user can do | Application, a new folder in `UseCases/<Area>/` |
| an input check (required field, max length) | Application, the use case's validator |
| a database query | Persistence, the repository, behind a method in `Contracts/Data/` |
| a table or column setting | Persistence, `Configurations/` |
| a call to an external service | Interface in `Application/Contracts/<Need>/`, implementation in Infrastructure |
| an HTTP route | Api, the controller of that resource, calling one handler |
| a setting read from `appsettings.json` | An options class in the layer that uses it, registered by that layer |

## The "what moves?" test

A layer is well cut when a change in one technology moves only one layer:

| If I change... | Only this moves |
|---|---|
| SQL Server for PostgreSQL | Persistence |
| MailKit for an email API | Infrastructure |
| REST for gRPC | Api |
| "An event can be moved, never cancelled" | Domain, plus the use cases that rely on it |

If a change spreads further, something sits in the wrong layer.

## Errors

- **Expected refusals** (invalid input, unknown id, duplicate name, wrong password) are returned as a `Result` with
  an `Error`. Api turns it into 400, 401, 404 or 409.
- **Unexpected failures** (database down, missing configuration, a broken invariant) are exceptions. They reach
  `GlobalExceptionHandler`, which logs them and returns 500.

Details in [ADR 0005](adr/0005-result-for-expected-failures.md).

## Target tree

```
src/
├── CleanArch.Domain/
│   ├── Common/          BaseEntity, AuditableEntity, ValueObject, DomainException
│   ├── Entities/        Event, Category
│   └── Enums/           Roles
├── CleanArch.Application/
│   ├── UseCases/        Account/, Categories/, Events/
│   ├── Contracts/       Data/, Identity/, Messaging/, Export/
│   ├── Common/          Result, Error
│   ├── Settings/        NotificationSettings, FeatureFlags
│   └── ApplicationServiceRegistration.cs
├── CleanArch.Persistence/
│   ├── Context/         ApplicationDbContext, seeds
│   ├── Auditing/        AuditTrail, AuditEntry, AuditType
│   ├── Configurations/  one EF Core configuration per entity
│   ├── Repositories/    EventRepository, CategoryRepository, UnitOfWork
│   ├── Identity/        ApplicationUser, AccountStore
│   ├── Migrations/
│   └── PersistenceServiceRegistration.cs
├── CleanArch.Infrastructure/
│   ├── Identity/        JwtAccessTokenIssuer, JwtSettings
│   ├── Messaging/       EmailService, MailSettings
│   ├── Export/          CsvExporter
│   └── InfrastructureServiceRegistration.cs
└── CleanArch.Api/
    ├── Controllers/     Account, Categories, Events, Meta (every route under api/v1/)
    ├── ExceptionHandling/
    ├── Services/        CurrentUser, AccountLinks
    ├── Swagger/
    ├── Extensions/      one method per concern: authorization policies, CORS, health checks, versioning and Swagger
    ├── Configuration/   CorsSettings, PublicUrlSettings, JwtSigningKey
    └── Program.cs
test/
└── CleanArch.ArchitectureTests/   the dependency rules above, checked on the compiled code
```

Each project declares the packages its own code uses and registers its own services through one `Add...Services`
method ([ADR 0013](adr/0013-projects-own-packages-and-registration.md)).
