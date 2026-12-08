# ADR 0005: Result for expected failures, exceptions for unexpected ones

- **Status:** Accepted
- **Date:** 2026-12-08

## Context

Use cases report failures in three different ways:

- `CreateCategory` returns a `BaseResponse` with `Success = false`;
- `CreateEvent` throws a `ValidationException`;
- `UpdateEvent` and `UpdateCategory` throw `NotFoundException`, then validate and throw.

Authentication throws `ApiException` for a wrong password or an unknown account, which `GlobalExceptionHandler` maps to **500**: a user typo is reported as a server crash.

Some exception names carry HTTP vocabulary (`ApiException`, `BadRequestException`) although Application should not know it is exposed over HTTP. `ValidationException` clashes with FluentValidation's class of the same name.

## Decision

Ask one question: **is this part of the normal operation of the application?**

- **Yes → `Result`.** Validation errors, an unknown id, a duplicate name, wrong credentials, an email already registered. These are expected refusals the caller must handle. Use cases return `Result` or `Result<T>`, carrying an `Error` with a type (`Validation`, `NotFound`, `Conflict`, `Unauthorized`) and a message.
- **No → exception.** Database unreachable, missing configuration, a violated domain invariant that validation should have prevented (`DomainException`, [ADR 0004](0004-rich-model-for-event.md)). Nobody can handle these locally; they bubble up to `GlobalExceptionHandler`, which returns 500 and logs them.

In Api, a single `ToActionResult()` extension translates a `Result` into an HTTP response (400, 401, 404, 409 as RFC 9457 problem details).

`BaseResponse<T>`, `ApiException`, `BadRequestException`, `NotFoundException` and Application's `ValidationException` are removed.

## Consequences

- A failure is visible in the method signature and cannot be ignored silently.
- Wrong credentials return 401 instead of 500.
- `GlobalExceptionHandler` only deals with the unexpected.
- Exceptions are no longer used for control flow, which also avoids their cost on common paths.

## Alternatives considered

- **Exceptions everywhere**, mapped by `GlobalExceptionHandler`. Rejected: failures are invisible in signatures, and expected cases pay the cost of exceptions.
- **A third-party Result library.** Not needed: the type is a few dozen lines.
