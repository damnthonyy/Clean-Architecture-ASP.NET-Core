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
