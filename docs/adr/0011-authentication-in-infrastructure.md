# ADR 0011: Authentication moves to Infrastructure, ApplicationUser to Persistence

- **Status:** Accepted
- **Date:** 2026-12-08

## Context

`Persistence/Repositories/AuthenticationService.cs` is not a repository. It checks passwords, issues JWTs, sends emails, reads feature flags and builds confirmation URLs. `Persistence/IdentityServiceExtensions.cs` configures JWT bearer authentication, an HTTP concern.

`ApplicationUser` (in Domain) extends ASP.NET Core Identity's `IdentityUser` with `FirstName` and `LastName`. These fields are written at registration and never read; no business entity references a user. It is a login account, not a business concept.

The account endpoints bypass the use-case layer: `AccountController` calls `IAuthenticationService` directly, unlike every other controller.

Other defects found in this code:

- a registration email is sent to a hard-coded personal address of the original author;
- the refresh token is generated, marked `[JsonIgnore]`, never stored and never usable;
- `ConfirmEmailAsync` throws `NullReferenceException` for an unknown user id;
- an injected `RoleManager` is unused.

## Decision

- `ApplicationUser`, the Identity `DbContext` part and the Identity seeds stay in **Persistence**: storing accounts is persistence.
- `AuthenticationService`, JWT issuing and `JwtSettings` move to **Infrastructure/Identity**.
- JWT bearer validation (how incoming requests are authenticated) moves to **Api**.
- Account operations become use cases in `Application/UseCases/Account/` (`Register`, `Authenticate`, `ConfirmEmail`, `ForgotPassword`, `ResetPassword`) calling `IAuthenticationService`, like every other use case.
- The unused refresh token is removed. Refresh tokens can be added later, properly stored and rotated, with their own ADR.
- Email recipients come from configuration, never from code.

## Consequences

- Domain no longer depends on ASP.NET Core Identity ([ADR 0002](0002-domain-has-no-framework-dependency.md)).
- One style for all endpoints.
- If the business ever needs a person concept (an organiser, a member), it becomes a Domain entity linked to the account by its id.

## Alternatives considered

- **Keep `ApplicationUser : IdentityUser` in Domain**, a common compromise in .NET templates. Rejected: it is the main reason Domain depended on ASP.NET Core, and the type carries no business meaning here.
