# Architecture Decision Records

This folder explains why the code is organised the way it is. Each file records one decision: the problem, the choice made and its consequences.

The code as it was before the architecture review is kept on the `old` branch.

| # | Decision | Status |
|---|---|---|
| [0001](0001-record-architecture-decisions.md) | Record architecture decisions | Accepted |
| [0002](0002-domain-has-no-framework-dependency.md) | Domain has no framework dependency | Accepted |
| [0003](0003-what-belongs-in-domain.md) | What belongs in Domain | Accepted |
| [0004](0004-rich-model-for-event.md) | Rich model for Event only | Accepted |
| [0005](0005-result-for-expected-failures.md) | Result for expected failures, exceptions for unexpected ones | Accepted |
| [0006](0006-remove-cqrs-dispatcher.md) | Remove the CQRS dispatcher, inject handlers directly | Accepted |
| [0007](0007-vertical-slices.md) | Vertical slices in `UseCases/`, without Commands/Queries folders | Accepted |
| [0008](0008-contracts-named-by-need.md) | Contracts named by need, not by implementing layer | Accepted |
| [0009](0009-specific-repositories-only.md) | Specific repositories only, remove the generic repository and IHasKey | Accepted |
| [0010](0010-entity-configuration-in-persistence.md) | Entity configuration in Persistence | Accepted |
| [0011](0011-authentication-in-infrastructure.md) | Split authentication: accounts in Persistence, tokens in Infrastructure, use cases in Application | Accepted |
| [0012](0012-remove-crosscuttingconcerns.md) | Remove CrossCuttingConcerns, use TimeProvider | Accepted |
| [0013](0013-projects-own-packages-and-registration.md) | Each project declares its own packages and registers its own services | Accepted |
| [0014](0014-api-structure-and-authorization.md) | Api structure, role-based authorization and Program.cs split | Accepted |
| [0015](0015-secrets-and-environment-specific-behaviour.md) | Secrets out of the repository, development-only conveniences | Accepted |
| [0016](0016-remove-blazor-app.md) | Remove the Blazor app, backend-only repository | Accepted |
