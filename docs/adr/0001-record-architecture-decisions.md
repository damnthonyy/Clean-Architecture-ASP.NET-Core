# ADR 0001: Record architecture decisions

- **Status:** Accepted
- **Date:** 2026-12-07

## Context

The solution follows Clean Architecture: the layers (Domain, Application, Persistence, Infrastructure, Api, App) are fixed.
Inside each layer, however, no convention was ever written down, so everyone placed types where it felt right.
As a result, some types sit in the wrong layer (configuration classes, API DTOs and a network helper live in Domain), use cases follow different styles, and nothing records why these choices were made.

A full layer-by-layer review is under way and will lead to many structural changes.

## Decision

Every architecture decision coming out of the review is recorded as an ADR (Architecture Decision Record) in `docs/adr/`.

- One file per decision, numbered: `NNNN-short-title.md`.
- Sections: **Context** (the problem), **Decision** (what we do), **Consequences** (what it implies, drawbacks included), and **Alternatives considered** when there were any.
- Statuses: `Proposed`, `Accepted`, `Superseded by NNNN`. An accepted ADR is never rewritten: if the decision changes, a new ADR supersedes it.
- The original code is kept on the `old` branch so the before and after can be compared.

## Consequences

- Anyone new to the repository can understand **why** the code is organised the way it is, not only how.
- A structural change with no matching ADR should be questioned in code review.
- Each structural decision takes a little extra time to write up.
