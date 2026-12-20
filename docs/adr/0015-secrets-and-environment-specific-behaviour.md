# ADR 0015: Secrets out of the repository, development-only conveniences

- **Status:** Accepted
- **Date:** 2026-12-08

## Context

- The JWT signing key is committed in `appsettings.json`. Anyone with the repository can forge a valid token for any role.
- The seeds create a SuperAdmin and a Basic account with the password `Password@123`, written in a code comment. Deployed as is, anyone can log in as administrator.
- `Database.MigrateAsync()` runs at startup in every environment. With several instances, migrations can run concurrently against production.
- Swagger UI is enabled in every environment, publishing the full API description in production.
- `appsettings.Production.json` is empty.
- The audit trail copies every changed column, so sensitive Identity columns (`PasswordHash`, `SecurityStamp`) can be written to `AuditTrails` in clear.
- The `FeatureManagement` section is missing, so `EnableEmailService` is always false, and only one of the three email senders checks it.

## Decision

- **No secret in the repository.** The JWT key, SMTP credentials and connection strings with passwords come from user secrets in development and environment variables (or a secret store) elsewhere. `appsettings.json` holds placeholders only, and startup fails fast when a required secret is missing.
- **Demo accounts are seeded in Development only**, outside EF `HasData` migrations.
- **Migrations run automatically in Development only.** Other environments apply them in the deployment pipeline.
- **Swagger UI is enabled in Development only.**
- **The audit trail excludes sensitive columns** through an explicit exclusion list.
- **The email feature flag is checked in one place**, inside `EmailService`, and declared in configuration.

## Consequences

- A fresh clone needs a one-time `dotnet user-secrets` setup, documented in the README.
- Production deployments must run migrations explicitly.
- Integration tests provide their own secrets and seed data.
- The committed JWT key must be considered compromised and replaced in any environment that used it.

## Implementation notes

- **JWT key:** `JwtSigningKey` requires `JwtSettings:Key` outside Development and generates a temporary key in Development (done with the security fixes).
- **Email flag:** `FeatureManagement:EnableEmailService` is declared in `appsettings.json` (`false`). Only `EmailService` checks it: when it is off, the email (recipient, subject, body) is written to the log as a warning. `FeatureFlags` and the `Microsoft.FeatureManagement` package move to Infrastructure; Application no longer references them, nor the ASP.NET Core shared framework (only `Microsoft.Extensions.Logging.Abstractions` and `Options.ConfigurationExtensions`).
- **Mail settings:** `MailSettings` holds placeholders only. When the flag is on, `Mail`, `Password`, `Host` and `Port` are validated at startup (`ValidateOnStart`), so a missing SMTP secret stops the API instead of failing on the first email.
- **Demo accounts:** the two users and their role links are removed from `HasData`; the `RemoveSeededAccounts` migration deletes them from existing databases. Roles stay seeded by migration. In Development, `DevelopmentDatabase.PrepareAsync` applies migrations, then `DemoAccounts` creates `superadmin@example.com` and `basicuser@example.com` through `UserManager`, with the password from `DemoAccounts:Password` (`appsettings.Development.json`). It runs at every start and creates only missing accounts.
- **Migrations and Swagger** run only when `app.Environment.IsDevelopment()`. Docker Compose runs the API in Development, so `docker compose up` still works from an empty database.
- **Audit trail:** `AuditableContext` skips the values of `ApplicationUser.PasswordHash`, `ApplicationUser.SecurityStamp` and `IdentityUserToken<string>.Value`. The column name is still recorded, so the trail shows that a password changed without holding it.
- **`appsettings.Production.json`** stays empty: production values come from environment variables or a secret store.
- **Caveat:** with the email flag off, confirmation links and reset codes are written to the logs. Turn the flag on in any environment where real users register.
