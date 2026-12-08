# ADR 0007: Vertical slices in `UseCases/`, without Commands/Queries folders

- **Status:** Accepted
- **Date:** 2026-12-08

## Context

`Application/Features/` is the most consistent part of the codebase: each use case has its own folder with its command or query, handler, validator and output types. It is nested one level too deep (`Features/Events/Commands/CreateEvent/`), and naming is mixed: five suffixes (`Dto`, `Vm`, `Response`, `CommandResponse`, `Request`) mean the same thing, and two different `CategoryDto` classes exist. Without a `Dtos/` folder, only the name can tell an input from an output.

Mapping is configured in a central `Mappings/MappingConfig.cs` with Mapster, which contradicts the per-feature organisation and hides renames behind conventions.

## Decision

Rename `Features/` to `UseCases/`, and organise it by **business area, then use case**, with no `Commands/` or `Queries/` level:

```
UseCases/
└── Events/
    ├── CreateEvent/
    │   ├── CreateEventCommand.cs
    │   ├── CreateEventHandler.cs
    │   └── CreateEventValidator.cs
    ├── GetEventsList/
    │   ├── GetEventsListQuery.cs
    │   ├── GetEventsListHandler.cs
    │   └── GetEventsListResponse.cs
    └── ...
```

Naming rules. Every type in a use-case folder starts with the use-case name, which is the folder name, a verb first (`CreateEvent`, `GetEventsList`, `Authenticate`). Its suffix says what it is:

| Suffix | Role | Example |
|---|---|---|
| `Command` | Input of a use case that changes state | `CreateEventCommand` |
| `Query` | Input of a use case that only reads | `GetCategoriesListWithEventsQuery` |
| `Response` | Output | `GetEventDetailResponse` |
| `Handler` | Does the work | `GetEventDetailHandler` |
| `Validator` | Checks the input | `CreateEventValidator` |

- **One input, at most one output per use case.** A use case that returns only an id or nothing has no `Response` (`CreateEvent` returns `Result<Guid>`). A use case whose only input is an id takes the `Guid` directly (`DeleteEvent`, `GetEventDetail`), and one without input has no `Query` type (`GetEventsList`).
- **Lists are wrapped**: `GetEventsListResponse` has an `Items` property, so paging information can be added without breaking clients.
- **Nested output types are nested records** inside the `Response` (`GetEventsListResponse.Item`, `GetEventDetailResponse.CategoryInfo`), so no other use case can reuse them by accident. Api configures Swagger to name schemas with their declaring type (`GetEventsListResponse.Item`).
- **No `Dto`, `Vm` or `Request` suffix** anywhere in Application. `Request` is reserved for HTTP: an Api controller may have its own `...Request` body type if the HTTP shape differs from the command.
- **Types exchanged with a contract are not use-case outputs.** They live next to the contract and are named after what they are (`Contracts/Export/EventExportRow`).
- Everything a use case needs lives in its folder; there is no central `Dtos/` folder.

Current names and their replacement:

| Today | Target |
|---|---|
| `CreateCategoryCommandResponse`, `CreateCategoryDto` | none: `CreateCategory` returns `Result<Guid>` |
| `CategoryListVm` | `GetCategoriesListResponse.Item` |
| `CategoryEventListVm`, `CategoryEventDto` | `GetCategoriesListWithEventsResponse.Item`, `.Event` |
| `EventListVm` | `GetEventsListResponse.Item` |
| `EventDetailVm`, `CategoryDto` | `GetEventDetailResponse`, `.CategoryInfo` |
| `EventExportFileVm` | `GetEventsExportResponse` |
| `EventExportDto` | `Contracts/Export/EventExportRow` |
| `AuthenticationRequest`, `RegistrationRequest`, `ForgotPasswordRequest`, `ResetPasswordRequest` | `AuthenticateCommand`, `RegisterCommand`, `ForgotPasswordCommand`, `ResetPasswordCommand` |
| `AuthenticationResponse`, `RegistrationResponse` | `AuthenticateResponse`; `Register` returns `Result<string>` (the user id) |
| `XxxCommandHandler`, `XxxQueryHandler`, `XxxCommandValidator` | `XxxHandler`, `XxxValidator` |

Mapping is written by hand inside each use case, or as a LINQ projection in the repository query. Mapster is removed.

`UseCases` is the vocabulary of Clean Architecture for this ring, and it says what the folder holds: one folder is one thing a user can do. "Feature" is vaguer (a feature can span several layers, or be a feature flag).

## Consequences

- Understanding a use case means opening one folder. Reading a type name tells which use case owns it and whether it goes in or out.
- Renaming a property breaks the build instead of silently breaking a convention-based mapping.
- Projections let the database return only the needed columns.
- Hand-written mapping is a few more lines per use case.

## Alternatives considered

- **Name outputs after what they are** (`EventListItem`, `EventDetail`). Rejected: it needs judgement for every new type, and nothing in the name says it is an output or which use case owns it.
- **A `Dto` suffix for both directions.** Rejected: it does not distinguish input from output.
- **Keep `Features/`.** Rejected: the name does not tell a newcomer that each subfolder is exactly one use case.
- **A central `Dtos/` folder.** Rejected: it couples use cases (two of them start sharing a type, then one change breaks the other) and splits a use case across the tree.
- **Keep Mapster.** Rejected: the saved lines do not outweigh the hidden coupling, given the small number of mappings.

## Implementation notes

- A nested type cannot share its name with the property that holds it, so the event's category is `GetEventDetailResponse.CategoryInfo` (property `Category`).
- Mapping is written by hand in each handler. Repositories still return entities: with this little data, projections in the queries are not worth a second set of repository methods yet.
- Account inputs used to be validated with DataAnnotations on the request classes; they now have FluentValidation validators like the other use cases (`RegisterValidator`, `ForgotPasswordValidator`, `ResetPasswordValidator`).
- Lists are now returned as `{ "items": [...] }`: a breaking change for API clients.
