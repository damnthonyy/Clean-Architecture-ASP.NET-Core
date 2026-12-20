# ADR 0016: Remove the Blazor app, backend-only repository

- **Status:** Accepted
- **Date:** 2026-12-08

## Context

The solution contains `CleanArch.App`, a Blazor front end, with its own test project and a docker-compose service. The real front end of this product lives in a separate repository; this repository is not meant to be a monorepo.

Keeping the Blazor app means maintaining a second client for every API change. It also duplicates contracts (it has its own copy of `BaseResponse<T>`) and blurs what the repository is: a backend built with Clean Architecture.

## Decision

Remove:

- `src/CleanArch.App/`;
- `test/CleanArch.App.UnitTests/`;
- both project entries in `CleanArch.sln`;
- the UI service in `docker-compose.yml`;
- the Blazor app ports (`7200`, `5200`, `8081`) from `CORS:AllowedOrigins`.

The allowed origins list only contains the real front end's origins, set per environment.

## Consequences

- The repository contains the backend only.
- The API is tested through its own integration tests and Swagger, not through a bundled UI.
- The Blazor code remains available on the `old` branch.
