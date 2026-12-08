# ADR 0007: Vertical slices in `UseCases/`, without Commands/Queries folders

- **Status:** Accepted
- **Date:** 2026-12-08

## Context

`Application/Features/` is the most consistent part of the codebase: each use case has its own folder with its command or query, handler, validator and output types. It is nested one level too deep (`Features/Events/Commands/CreateEvent/`), and naming is mixed: `Dto` and `Vm` (view model, a UI term) are both used, and two different `CategoryDto` classes exist.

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
    │   └── EventListItem.cs
    └── ...
```

Naming rules:

- inputs end in `Command` (changes state) or `Query` (reads);
- handlers end in `Handler`;
- outputs are named after what they are (`EventListItem`, `EventDetail`), without `Dto` or `Vm` suffixes;
- everything a use case needs lives in its folder, including its input and output types (there is no central `Dtos/` folder); a type shared by several use cases of one area goes in the area folder.

Mapping is written by hand inside each use case, or as a LINQ projection in the repository query. Mapster is removed.

`UseCases` is the vocabulary of Clean Architecture for this ring, and it says what the folder holds: one folder is one thing a user can do. "Feature" is vaguer (a feature can span several layers, or be a feature flag).

## Consequences

- Understanding a use case means opening one folder.
- Renaming a property breaks the build instead of silently breaking a convention-based mapping.
- Projections let the database return only the needed columns.
- Hand-written mapping is a few more lines per use case.

## Alternatives considered

- **Keep `Features/`.** Rejected: the name does not tell a newcomer that each subfolder is exactly one use case.
- **A central `Dtos/` folder.** Rejected: it couples use cases (two of them start sharing a type, then one change breaks the other) and splits a use case across the tree.
- **Keep Mapster.** Rejected: the saved lines do not outweigh the hidden coupling, given the small number of mappings.
