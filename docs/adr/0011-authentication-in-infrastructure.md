# ADR 0011: Split authentication: accounts in Persistence, tokens in Infrastructure, use cases in Application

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

`AuthenticationService` is removed. Each of its jobs goes to the layer it belongs to, behind a contract declared in `Application/Contracts/Identity`:

| Job | Contract | Implementation |
|---|---|---|
| Store accounts, check passwords, lock out, confirm emails, reset passwords | `IAccountStore` | `Persistence/Identity/AccountStore` (wraps `UserManager`) |
| Issue the JWT | `IAccessTokenIssuer` | `Infrastructure/Identity/JwtAccessTokenIssuer`, with `JwtSettings` |
| Build the links emailed to users | `IAccountLinks` | `Api/Services/AccountLinks` (only Api knows its public URL and routes) |
| Send emails | `IEmailService` | Infrastructure (unchanged) |

- **Account operations are use cases** (`Register`, `Authenticate`, `ConfirmEmail`, `ForgotPassword`, `ResetPassword`) that orchestrate these contracts, like every other use case. They move to `UseCases/Account/` with the rest of Application ([ADR 0007](0007-vertical-slices.md)).
- `ApplicationUser`, the Identity part of the `DbContext` and the Identity seeds live in **Persistence/Identity**: storing accounts is persistence. Contracts exchange a plain `UserAccount` record, never an Identity type.
- Identity is registered with `AddIdentityCore`, without the cookie authentication that `AddIdentity` adds: the API authenticates with JWT only.
- JWT bearer validation (how incoming requests are authenticated) moves to **Api** (`Extensions/JwtAuthenticationExtensions`).
- The unused refresh token is removed, and so is the `ip` claim, which held the *server's* address (`IpHelper`). Refresh tokens can be added later, properly stored and rotated, with their own ADR.
- Email recipients come from configuration, never from code.

## Consequences

- Domain no longer depends on ASP.NET Core Identity ([ADR 0002](0002-domain-has-no-framework-dependency.md)).
- One style for all endpoints.
- Infrastructure and Persistence stay independent of each other: neither references the other.
- The account rules (which messages, when to send an email, generic errors that do not reveal which emails exist) are in Application and tested without a database.
- If the business ever needs a person concept (an organiser, a member), it becomes a Domain entity linked to the account by its id.

## Alternatives considered

- **Move `AuthenticationService` whole to Infrastructure.** Rejected: it uses `UserManager<ApplicationUser>`, so Infrastructure would have to reference Persistence, and would see the `DbContext`.
- **Replace `ApplicationUser` with `IdentityUser`**, so that Infrastructure needs no Persistence type. Rejected for now: it drops two columns and changes the registration API.
- **Keep `ApplicationUser : IdentityUser` in Domain**, a common compromise in .NET templates. Rejected: it is the main reason Domain depended on ASP.NET Core, and the type carries no business meaning here.
