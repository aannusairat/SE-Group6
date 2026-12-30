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
| POST /api/auth/change-password | Signed in | Send currentPassword, newPassword, confirmation and expectedVersion. Revoke all sessions for the user |
| GET /api/users | Administrator | List active and inactive accounts in pages |
| GET /api/users/{id} | Administrator | Return one account with its version |
| POST /api/users | Administrator | Create an active account with fullName, email, role and password, plus optional phoneNumber and specialization |
| PUT /api/users/{id} | Administrator | Send expectedVersion with fullName, email, role, phoneNumber and specialization. Optionally reset the password of another account. A password for your own account returns 400 with `urn:mms:own-password` |
| POST /api/users/{id}/deactivate | Administrator | Send expectedVersion. Keep the record and revoke its sessions |
| POST /api/users/{id}/reactivate | Administrator | Send expectedVersion. Restore the same account and require a fresh login |

After bootstrap, BR-02 requires at least one active Administrator. Check this within the write transaction. A blocked change returns 409 with problem type `urn:mms:last-administrator` and preserves the session.

Use Administrator, Supervisor or Technician. Names allow 150 characters across the UI, API and SQLite. An omitted optional field is saved as empty. A stale expectedVersion returns 409 with `urn:mms:stale-version`. A wrong current password returns 400 with `urn:mms:current-password`. See [profile rules](docs/data_model.md#profile-fields). Email uses browser-compatible syntax, up to 254 characters, trimmed and lowercased. New passwords require 12–128 characters. See [security](docs/security.md).

## Facility and equipment API

| Route | Access | Behavior |
|---|---|---|
| GET /api/facility | Administrator | Return the facility profile |
| PUT /api/facility | Administrator | Send expectedVersion, name and location, plus optional description, contactEmail and contactPhone |
| GET /api/equipment, GET /api/equipment/{id} | Signed in | List summaries in pages or return one record |
| POST /api/equipment | Administrator | Send name, status, category and location, plus optional details. Return the record with its generated asset tag |
| PUT /api/equipment/{id} | Administrator | Send expectedVersion and the editable details |

Requests with unknown fields return 400. This includes a client-supplied `assetTag`.

A user, facility or equipment PUT with unchanged data returns 204 and keeps the version. All checks still apply.

## Activity and request review API

| Route | Access | Behavior |
|---|---|---|
| GET /api/activity | Administrator | List account, facility and equipment events in pages. Filter by eventType, actor, search, from and before |
| GET /api/requests/{id}/history | Supervisor, owning technician | List the decisions and reopenings of a request in pages |
| POST /api/requests/{id}/approve | Supervisor | Send expectedVersion and expectedCycle |
| POST /api/requests/{id}/reject | Supervisor | Also send reason |
| POST /api/requests/{id}/reopen | Supervisor | Also send reason and `confirmed: true`. Starts a new Pending cycle |

Write the activity event in the same transaction as the change it records. Add no update or delete route for events. A stale version or cycle returns 409 with `urn:mms:stale-version`. Reviewing a decided request returns `urn:mms:request-reviewed`. Reopening a pending request returns `urn:mms:request-pending`. A server clock behind the last event returns `urn:mms:server-clock`.

## Review and release

1. Run `dotnet build MMS.slnx --no-restore`, `dotnet test MMS.slnx --no-build`, `dotnet ef migrations has-pending-model-changes --project src/backend --no-build` and `npm.cmd --prefix src/frontend run build`. Check role boundaries, SQLite concurrency, failure paths and 360/1280 px keyboard flows.
2. Save the task in `prompts/`. Record exact skills, AI actions, corrections and student review in the [AI log](docs/ai_development_log.md). Link requirements, design, code and tests in [traceability](docs/traceability_matrix.md). Record actual results in [testing](docs/testing.md) and justified refactors in the [refactoring log](docs/refactoring_log.md).
3. Review the working diff and untracked files. Check security, maintainability, dependency versions and lockfiles. Include scope, evidence, migration steps and limitations in the pull request. Students review and merge the PR, then tag the merged checkpoint using the planned version. Keep design tags distinct from working releases.
