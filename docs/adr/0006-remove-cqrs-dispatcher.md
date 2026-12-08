# ADR 0006: Remove the CQRS dispatcher, inject handlers directly

- **Status:** Accepted
- **Date:** 2026-12-08

## Context

`Application/CQRS/` is a home-made replacement for MediatR: `ICommand`, `IQuery`, their handlers, a reflection-based `Dispatcher`, an `IPipelineBehavior` abstraction and an assembly scan that registers every handler.

Controllers call `Dispatcher.Send(command)` and never see which class handles it. "Go to definition" leads to the dispatcher, not to the handler.

The main benefit of a dispatcher is the pipeline, where cross-cutting behaviours (validation, logging, transactions) run around every handler. Here **no pipeline behaviour is implemented**. The indirection costs readability and buys nothing.

Three ideas are mixed under the "CQRS" label:

1. separating reads from writes, as a design idea;
2. one class per use case;
3. a mediator that routes requests to handlers.

Only the third one is complexity.

## Decision

- Keep **one handler class per use case** and the read/write naming (`CreateEvent`, `GetEventsList`).
- **Remove** `IDispatcher`, `Dispatcher`, `IPipelineBehavior`, `ICommand`, `IQuery` and the CQRS folder.
- Controllers receive the handler they need through dependency injection (`[FromServices] CreateEventHandler handler`).
- Handlers are registered explicitly in `ApplicationServiceRegistration`, one line each.
- Validation is done by the handler, which receives its `IValidator<T>` by injection instead of creating it with `new`.

## Consequences

- "Go to definition" from a controller lands in the handler.
- About 150 lines of reflection-based plumbing disappear.
- Registering handlers by hand adds one line per new use case, and makes the list of use cases readable in one place.
- Cross-cutting behaviour, if ever needed, goes into ASP.NET Core filters or a decorator. If several entry points (API, background jobs, message consumers) appear and need a shared pipeline, a dispatcher can be reintroduced with a new ADR.

## Alternatives considered

- **Keep the dispatcher and implement a `ValidationBehavior`.** Rejected: it would justify the pipeline for a single behaviour that a handler can do in one line.
- **Back to MediatR.** Rejected: same indirection, plus a commercial licence.

## Implementation notes

- Controllers take their handler as an action parameter with `[FromServices]`, so each action only builds the handler it calls. `BaseController` keeps only the shared attributes (`[ApiController]`, `[Authorize]`, route, version).
- Handlers that check their input receive an `IValidator<T>` and call it first; validators are registered by assembly scan, handlers one by one in `ApplicationServiceRegistration`.
- A test resolves every handler from the container with `ValidateOnBuild`, so a missing registration or dependency fails the build of the test suite rather than a request.
