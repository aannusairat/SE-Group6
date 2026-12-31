# Contributing to MMS

## Start an increment

1. Read [AGENTS.md](AGENTS.md), its [course rules](AGENTS.md#course-rules) and the scope in the [increment plan](docs/incremental_development_plan.md).
2. Complete the [first-time setup](README.md#first-time-setup).
3. Create a short-lived `feature/<scope>` branch from the latest `dev`. The current release is `v0.9.1` at `f27aa9e`.
4. Check the relevant requirements, use cases and diagrams against `v0.4.0-design` at `66baca2` and the [approved decisions](docs/enhancement_checklist.md). Get student approval for changes to the requirements, security, architecture or logical schema.
5. Run the baseline before changing executable code. Use separate test databases and synthetic data. Keep local settings, keys, credentials, data, logs, dependencies and build output outside Git.

## Work in parallel

Agree on the scope, shared files and migration order before starting.

**Order.** Preventive maintenance (v0.6.0) and spare parts (v0.7.0) both extend work orders. Reports (v0.8.0) read the data of both. Monitoring (v0.9.0) depends on them least. Design, new pages and tests can proceed in parallel. Integrate in version order.

**Shared files.** Announce changes to these files, keep them small and merge them early:

| Area | Files |
|---|---|
| Data | `MmsDbContext.cs`, `Data/Migrations`, `ActivityLog.cs` |
| Services | `Program.cs`, `MaintenanceService.cs`, `WorkOrderService.cs`, `AdministrationService*.cs` |
| Interface | `App.tsx`, `Shell.tsx`, `Auth.tsx`, `Commands.tsx`, `api.ts`, `router.tsx`, `src/frontend/src/ui` |
| Tests | `MmsApiTest.cs`, `tests/browser/mms.ts`, `tests/visual-review/seed.mjs` |
| Records | Files in `docs`, `CD02`, the ERD and both package lockfiles |

**Migrations.** Only one branch at a time may add a migration, because every migration changes the same EF snapshot.

- Merge that branch before another one adds a migration.
- Never edit or delete a merged migration.
- If two branches still add one, the later branch merges `dev`, keeps the snapshot from `dev`, removes only its own unmerged migration and generates it again. Copy any handwritten SQL into the new file.
- After switching between branches with different migrations, use a new review database.

**Integration.** Open pull requests against `dev` and merge one at a time. The next branch then merges the latest `dev`, resolves conflicts, and repeats the [release checks](#review-and-release) before its own review. Do not rebase shared branches or delete any branch. `main` is reserved for the final release integration.

## Module conventions

- Add typed HTTP requests and responses in `src/backend/Dtos`. Validate writable fields at the boundary. Keep controllers thin, use scoped services for transactions and access checks, and enforce invariants in `Domain`. Use async EF queries with cancellation and parameterized LINQ. Derive the actor from the validated principal.
- Add only agreed entities in `Data/MmsDbContext.cs`. Generate a named migration with `dotnet ef migrations add Name --project src/backend --output-dir Data/Migrations`. Review the SQL, snapshot, constraints and rollback. Test a fresh database and an upgrade from the previous release. Back up real data before applying migrations.
- Use protected routes under `/api`. Apply role and ownership checks on the server. Use 200 for reads, 204 for successful commands, 400 for invalid input or CSRF, 401 for authentication, 403 for denied access, 404 for missing records, 409 for conflicts and 429 for throttling. Return safe problem details and avoid exposing entities.
- Use `useAuth().request<T>()` from [Auth](src/frontend/src/Auth.tsx) for protected calls. Pass a relative route such as `users`. The [client](src/frontend/src/api.ts) handles same-origin cookies, the antiforgery header and status errors. Keep authentication in memory. Build pages from the [design system](docs/design_system.md) components and tokens. Provide loading, retry, validation and success feedback. Use labelled controls and keyboard-accessible navigation.

## Account API

| Route | Access | Behavior |
|---|---|---|
| GET /api/auth/csrf | Public | Return the request token for the next unsafe call |
| POST /api/auth/login | Public | Submit email and password, then load the current user |
| GET /api/auth/me | Signed in | Return the current account |
| POST /api/auth/logout | Signed in | Revoke the current session |
| POST /api/auth/change-password | Signed in | Send currentPassword, newPassword, confirmation and expectedVersion. Revoke all sessions for the user |
| GET /api/users | Administrator | List active and inactive accounts in pages |
| GET /api/users/summary | Administrator | Count all, active and inactive accounts |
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
| GET /api/equipment/summary | Signed in | Count equipment by status |
| GET /api/equipment/options | Signed in | Search names and tags for a picker, in pages |
| GET /api/equipment/suggestions | Administrator | Send field as `category` or `location` with an optional search. Return up to 20 saved values |
| POST /api/equipment | Administrator | Send name, status, category and location, plus optional details. Return the record with its generated asset tag |
| PUT /api/equipment/{id} | Administrator | Send expectedVersion and the editable details |

Requests with unknown fields return 400. This includes a client-supplied `assetTag`.

A user, facility or equipment PUT with unchanged data returns 204 and keeps the version. All checks still apply.

## Activity and request review API

| Route | Access | Behavior |
|---|---|---|
| GET /api/activity | Administrator | List account, facility and equipment events in pages. Filter by eventType, actor, search, from and before |
| GET /api/requests/summary | Supervisor, Technician | Count requests by status. A technician counts only their own |
| GET /api/requests/{id}/history | Supervisor, owning technician | List the decisions and reopenings of a request in pages |
| POST /api/requests/{id}/approve | Supervisor | Send expectedVersion and expectedCycle |
| POST /api/requests/{id}/reject | Supervisor | Also send reason |
| POST /api/requests/{id}/reopen | Supervisor | Also send reason and `confirmed: true`. Starts a new Pending cycle |

Every list response contains `items`, `page`, `pageSize`, `hasNext` and `totalCount`. The total follows the same filters and access rules as the items. Search ignores the case of English letters and treats `%` and `_` as ordinary characters. Build new searches with `SearchPattern`.

Write the activity event in the same transaction as the change it records. Add no update or delete route for events. A stale version or cycle returns 409 with `urn:mms:stale-version`. Reviewing a decided request returns `urn:mms:request-reviewed`. Reopening a pending request returns `urn:mms:request-pending`. A server clock behind the last event returns `urn:mms:server-clock`.

## Work order API

| Route | Access | Behavior |
|---|---|---|
| POST /api/requests/{id}/work-order | Supervisor | Send expectedVersion, expectedCycle, technicianId and priority (`Low`, `Medium` or `High`). Return the workOrderId |
| GET /api/work-orders | Supervisor, Technician | List orders in pages. Filter by search, status and priority. A technician lists only their own |
| GET /api/work-orders/summary | Supervisor, Technician | Count the same orders by status |
| GET /api/work-orders/technicians | Supervisor | List the ID and name of active technicians |
| GET /api/work-orders/{id} | Supervisor, assigned technician | Return one order with its version |
| POST /api/work-orders/{id}/start | Assigned technician | Send expectedVersion |
| POST /api/work-orders/{id}/complete | Assigned technician | Send expectedVersion, maintenanceDescription and otherCost. After a shutdown also send downtimeStart and downtimeEnd in UTC |
| POST /api/work-orders/{id}/reassign | Supervisor | Send expectedVersion, technicianId, reason and `confirmed: true` |
| POST /api/work-orders/{id}/review | Supervisor | Send expectedVersion |

Each order has a `source`, Corrective or Preventive, and a `description`: the text of its request, or the task saved from its schedule. `originalTaskMissing` is true for an older preventive order whose original task is unknown. Its `description` is then the current text of the schedule. The details add `requestId`, or `scheduleId` and `scheduledDueDate`.

The [security controls](docs/security.md#v050-controls) list the 409 problem types. In development, the running API also serves its [OpenAPI document](https://localhost:7180/openapi/v1.json).

## Schedule API

Supervisors only.

| Route | Behavior |
|---|---|
| GET /api/schedules | List schedules in pages, most urgent first. Filter by search and status (`Overdue`, `Upcoming` or `Inactive`) |
| GET /api/schedules/summary | Count schedules by the same statuses |
| GET /api/schedules/{id} | Return one schedule with its version and latest work order |
| POST /api/schedules | Send equipmentId, task, intervalDays and nextDueDate (`YYYY-MM-DD`). Return the scheduleId |
| PUT /api/schedules/{id} | Send expectedVersion, task, intervalDays, nextDueDate and isActive. The equipment is fixed |
| POST /api/schedules/{id}/work-order | Send expectedVersion, expectedDueDate, technicianId and priority. Return the workOrderId and advance the due date |

The [security controls](docs/security.md#v060-controls) list the 409 problem types.

## Reporting API

| Route | Access | Behavior |
|---|---|---|
| GET /api/equipment/{id}/history | Signed in | List completed work of the equipment in pages, newest first. `workOrderId`, `technicianName` and `totalCost` are null for technicians |
| GET /api/dashboard | Administrator, Supervisor | Totals by status for equipment, requests, work orders and schedules, with up to five waiting requests, due schedules, completed orders and sensor alerts |
| GET /api/reports | Administrator, Supervisor | First response and review-cycle durations in seconds, downtime and cost totals for each source, and the five pieces of equipment with the most downtime |

These routes only read. A duration is null when nothing was measured. Downtime is zero when there was no shutdown.

## Review and release

1. Stop MMS, then run:

   ```powershell
   dotnet build MMS.slnx --no-restore
   dotnet test MMS.slnx --no-build
   dotnet ef migrations has-pending-model-changes --project src/backend --no-build
   npm.cmd --prefix src/frontend run build
   ```

   Check role boundaries, SQLite concurrency, failure paths and keyboard flows at 360, 390, 768, 1280 and 1920 px with the [Quick Start](README.md#quick-start). For interface changes, also run the [browser tests](tests/README.md#run-the-browser-tests).
2. Update the records named in the [documentation policy](AGENTS.md#documentation), each in its own place.
3. Review the working diff and untracked files. Check security, maintainability, dependency versions and lockfiles. Include scope, evidence, migration steps and limitations in the pull request. Students review and merge the PR into `dev`, then tag the merged checkpoint using the planned version. Keep design tags distinct from working releases.
