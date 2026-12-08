# ADR 0014: Api structure, role-based authorization and Program.cs split

- **Status:** Accepted
- **Date:** 2026-12-08

## Context

**Structure.** Controllers are spread across three logics: by feature (`Account/`), by feature and version (`Category/v1/`, `Event/v1/`), and by technical type (`Controllers/`). Only v1 exists. `AccountController` is not versioned (`api/Account`) while the others are (`api/v1/...`); names mix singular and plural.

**Authorization.** `[Authorize]` on `BaseController` requires a logged-in user everywhere, but no endpoint checks roles. Anyone who registers gets the `Basic` role and can create, update and delete every event and category. The roles defined in the seeds are never used.

**Confirmation links** are built from the request's `Origin` header, which the client controls: a registration can produce a link pointing to any site.

**Missing routes.** `UpdateCategory` and `DeleteCategory` handlers exist but no endpoint exposes them.

**`Program.cs`** is about 180 lines mixing layer wiring, logging, CORS, health checks, versioning, Swagger, migrations and the HTTP pipeline. It contains an unused CORS policy (`CustomPolicy`) and a health check on the original author's personal website.

## Decision

**Layout**

```
CleanArch.Api/
├── Controllers/         AccountController, CategoriesController, EventsController, MetaController
├── ExceptionHandling/   GlobalExceptionHandler, ResultExtensions (Result → HTTP)
├── Services/            CurrentUser, ClientContext (read the HTTP request)
├── Swagger/             FileResultContentType filter
├── Extensions/          AddApiDocumentation, AddApiHealthChecks, AddCorsPolicies, AddJwtAuthentication, ...
└── Program.cs
```

- All routes are versioned (`api/v1/...`), `Account` included. A `v2/` folder is created only when a v2 exists.
- Controller names are plural.

**Authorization**

| Role | Read | Create, update, delete |
|---|---|---|
| Basic | Yes | No |
| Moderator, Admin, SuperAdmin | Yes | Yes |

Implemented with named authorization policies (`CanRead`, `CanWrite`), applied on controller actions. Redundant per-action `[Authorize]` attributes are removed.

**Other**

- The base URL of confirmation and reset links comes from configuration.
- Routes are added for updating and deleting a category.
- `Program.cs` reads as a table of contents; each concern lives in an `Extensions/` method.
- `CustomPolicy` and the external-website health check are removed.

## Consequences

- A newly registered user can no longer modify data.
- Clients must call `api/v1/Account/...` instead of `api/Account/...`.
- Adding a concern to the API means adding one extension method and one line in `Program.cs`.
