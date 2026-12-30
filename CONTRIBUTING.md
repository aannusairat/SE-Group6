# Contributing to MMS

## Start an increment

Follow [AGENTS.md](AGENTS.md), the [course instructions](docs/project%20instructions.pdf) and the [increment plan](docs/incremental_development_plan.md). Start a short-lived `feature/<scope>` branch from the agreed merged checkpoint. For this increment use `feature/authentication-user-management` on `v0.1.0`. Check the relevant requirements, use cases and diagrams against `v0.4.0-design` at `66baca2`. Get student approval for changes to the requirements, security, architecture or logical schema.

Use the [Windows setup](README.md#43-run-mms-locally) for .NET 10, Node 24 and npm 11. Run the baseline before changing executable code. Use separate test databases and synthetic data. Keep local settings, keys, credentials, data, logs, dependencies and build output outside Git.

## Module conventions

- Add typed HTTP requests and responses in `src/backend/Dtos`. Validate writable fields at the boundary. Keep controllers thin, use scoped services for transactions and access checks, and enforce invariants in `Domain`. Use async EF queries with cancellation and parameterized LINQ. Derive the actor from the validated principal.
- Add only agreed entities in `Data/MmsDbContext.cs`. Generate a named migration with `dotnet ef migrations add Name --project src/backend --output-dir Data/Migrations`. Review the SQL, snapshot, constraints and rollback. Test a fresh database and an upgrade from the previous release. Back up real data before applying migrations.
- Use protected routes under `/api`. Apply role and ownership checks on the server. Use 200 for reads, 204 for successful commands, 400 for invalid input or CSRF, 401 for authentication, 403 for denied access, 404 for missing records, 409 for conflicts and 429 for throttling. Return safe problem details and avoid exposing entities.
- Use `useAuth().request<T>()` from [Auth](src/frontend/src/Auth.tsx) for protected calls. Pass a relative route such as `users`. The [client](src/frontend/src/api.ts) handles same-origin cookies, the antiforgery header and status errors. Keep authentication in memory. Reuse [shared fields and notices](src/frontend/src/Shared.tsx), Bootstrap styles and the layout. Provide loading, retry, validation and success feedback. Use labelled controls and keyboard-accessible navigation.

## Account API

| Route | Access | Behavior |
|---|---|---|
| GET /api/auth/csrf | Public | Return the request token for the next unsafe call |
| POST /api/auth/login | Public | Submit email and password, then load the current user |
| GET /api/auth/me | Signed in | Return the current account |
| POST /api/auth/logout | Signed in | Revoke the current session |
| GET /api/users | Administrator | List active and inactive accounts |
| POST /api/users | Administrator | Create an active account with fullName, email, role and password |
| PUT /api/users/{id} | Administrator | Update fullName, email and role, optionally replace the password |
| POST /api/users/{id}/deactivate | Administrator | Keep the record and revoke its sessions |

After bootstrap, BR-02 requires at least one active Administrator. Check this within the write transaction. A blocked change returns 409 with problem type `urn:mms:last-administrator` and preserves the session.

Use Administrator, Supervisor or Technician. The v0.4.0 name limit is 100 characters. The approved B3 design raises it to 150 across the UI, API and SQLite. See [profile rules](docs/data_model.md#profile-fields). Email uses browser-compatible syntax, up to 254 characters, trimmed and lowercased. New passwords require 12–128 characters. See [security](docs/security.md).

## Review and release

1. Run `dotnet build MMS.slnx --no-restore`, `dotnet test MMS.slnx --no-build`, `dotnet ef migrations has-pending-model-changes --project src/backend --no-build` and `npm.cmd --prefix src/frontend run build`. Check role boundaries, SQLite concurrency, failure paths and 360/1280 px keyboard flows.
2. Save the task in `prompts/`. Record exact skills, AI actions, corrections and student review in the [AI log](docs/ai_development_log.md). Link requirements, design, code and tests in [traceability](docs/traceability_matrix.md). Record actual results in [testing](docs/testing.md) and justified refactors in the [refactoring log](docs/refactoring_log.md).
3. Review the working diff and untracked files. Check security, maintainability, dependency versions and lockfiles. Include scope, evidence, migration steps and limitations in the pull request. Students review and merge the PR, then tag the merged checkpoint using the planned version. Keep design tags distinct from working releases.
