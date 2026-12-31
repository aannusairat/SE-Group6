# MMS security design

## v0.2.0 account controls

The [API host](../src/backend/Program.cs) requires authentication by default. Anonymous access covers GET health, development OpenAPI, the antiforgery token and the login action. The global MVC filter checks every unsafe controller request, including login and logout. The browser obtains a fresh request token via GET `/api/auth/csrf` for each mutation and sends it in `X-CSRF-TOKEN`. The token is bound to the current identity and cookie. Account responses use no-store.

| Control | Implementation and verification |
|---|---|
| Credentials | [AdministrationService](../src/backend/Services/AdministrationService.cs) hashes passwords with ASP.NET Core `PasswordHasher<User>`. [AuthService](../src/backend/Services/AuthService.cs) verifies and upgrades hashes as needed. A failed login gives a generic 401 for an unknown address, wrong password or inactive account. |
| Storage | The [migration](../src/backend/Data/Migrations/20261229142830_AddUsers.cs) adds the six approved USERS columns. Trimmed lowercase email has a unique index. SQLite checks role, active flag, name, email and hash. Accounts retain their ID on deactivation. |
| Session | The protected ticket contains a random 256-bit reference, user ID and role. The [session store](../src/backend/Services/SessionStore.cs) binds the reference to a user and a 30-minute absolute expiry. There is no sliding renewal. Login rotates the current session. Logout revokes it. Role changes, password resets and deactivation revoke all sessions for the target after commit. |
| Access | Each protected request checks the live session and current active account and role. The administrator policy covers the entire users controller. Writes recheck the actor in the SQLite transaction. The API returns 401 for missing or stale sessions and 403 for insufficient roles. |
| Concurrency | Login verifies the password before acquiring the SQLite writer and rechecks the account inside the transaction. A process-local gate prevents session checks from observing the gap between commit and revocation. Failed writes preserve existing sessions. |
| Browser | Both `__Host-MMS` and `__Host-MMS-CSRF` use Secure, HttpOnly, SameSite=Strict, path / and host-only scope. The browser uses same-origin HTTPS. Vite verifies the API certificate. HTTP development serves the health demonstration only. |
| Limits | Login allows 20 requests per remote IP and five validated attempts per normalized email per minute. A full account counter store rejects new keys. Health allows 60 requests per IP per minute. Exceeding a limit returns 429. |
| Disclosure | DTOs expose account ID, name, email, role and active state. Validation and unexpected failures use safe problem details. Keep request bodies, cookies, credentials and keys out of logs and version control. |

The [test evidence](testing.md) includes HTTP replay, negative authorization, migration constraints and browser checks. The [review](refactoring_log.md) records corrections.

## Deployment and operational limits

- Run one API instance. Sessions and login counters are process-local. Restarting the process invalidates sessions and resets limits. Coordinate any multi-instance design with the team before deployment.
- A proxy may share its IP across users. Configure trusted forwarding only for known proxies. Serve the browser and API at one HTTPS origin, restrict allowed hosts and protect the TLS and data-protection keys. The production pipeline uses HSTS.
- Use the [local bootstrap](../README.md) only on an empty user table. Protect the database, backups and service account. Use a deployment secret store for production. UC05 permits self-deactivation or demotion only when another active Administrator remains. The service checks this inside the SQLite write transaction. Rejection returns 409 and preserves the existing session. This protects changes through the application. Restrict direct database writes.

## v0.3.0 facility and equipment

The [facility controller](../src/backend/Controllers/FacilityController.cs) restricts GET and PUT to Administrators under UC06. The [equipment controller](../src/backend/Controllers/EquipmentController.cs) permits all authenticated roles to list and read details under UC03. Registration and updates require Administrator access. The [service](../src/backend/Services/AdministrationService.Equipment.cs) rechecks the active actor inside each SQLite write transaction.

The existing HTTPS, cookie, antiforgery and no-store controls cover these routes. [Requests](../src/backend/Dtos/FacilityEquipment.cs) reject extra fields, including a client-supplied facility ID or a replacement asset tag. The service trims tags and checks uniqueness before insertion. SQLite serializes writers and enforces a unique index with ASCII case-insensitive comparison. A duplicate returns 409. [Tests](testing.md#v030-facility-and-equipment) cover anonymous and inactive denial, forbidden writes, missing tokens and concurrent duplicates.

## Planned business writes and browser output

Use typed DTOs with explicit writable fields, length, range and enum validation, and business checks for state, ownership and references. Render untrusted text through React's escaping and avoid raw HTML. Use parameterized EF Core LINQ queries and allowlisted sorting. Never concatenate user input into SQL.

Enforce foreign keys, unique keys, source exclusivity and valid quantities, costs and timestamps as tables are introduced. Use atomic transactions for order creation and schedule advancement, completion and stock deductions, and sensor readings with alerts. Check expected status and stock on update, handle conflicts and roll back failed writes. Verify duplicate submissions and concurrent operations with SQLite integration tests.

### v0.3.0 asset-tag validation

The [registration validator](../src/backend/Dtos/FacilityEquipment.cs) accepts multilingual tags with a visible base character. Combining marks may accompany a base, including Arabic diacritics. It rejects whitespace-only and combining-only input, control and format characters such as U+200B and bidirectional overrides, unassigned code points, and selected invisible fillers, joiners and variation selectors. The 64 UTF-16 code unit limit applies before trimming. The service trims surrounding whitespace and keeps the stored tag immutable.

SQLite `NOCASE` folds ASCII letters only. The application lookup and unique index use that comparison. Non-ASCII case variants, composed and decomposed spellings, and visually similar characters from different scripts can remain distinct. Validation does not guarantee visual uniqueness or rewrite existing records.

## v0.4.0 maintenance requests

The [controller](../src/backend/Controllers/MaintenanceRequestsController.cs) applies the existing session, HTTPS, antiforgery and no-store controls. Administrators receive 403. The [service](../src/backend/Services/MaintenanceService.cs) scopes both reads by the authenticated technician ID before projection. A foreign or missing ID returns 404. Supervisors can read all submissions. Writes recheck the live actor inside the SQLite transaction.

| Endpoint | Role | Accepted JSON |
|---|---|---|
| GET /api/requests and GET /api/requests/{id} | Technician, Supervisor | None |
| POST /api/requests | Technician | equipmentId, description |
| POST /api/requests/{id}/approve | Supervisor | Empty object |
| POST /api/requests/{id}/reject | Supervisor | reason |

[DTOs](../src/backend/Dtos/MaintenanceRequests.cs) reject unknown fields. Descriptions and reasons require visible text and allow up to 2,000 UTF-16 code units after trimming surrounding whitespace. The server supplies identities and UTC timestamps. Successful writes return 204. A stale review returns 409 with type `urn:mms:request-reviewed`. SQLite serializes writers and EF checks the original status on update. Restricted foreign keys preserve historical identities. The UI displays current equipment details and technician names from those links.

[Verification](testing.md#v040-maintenance-requests) covers overposting, forbidden roles, inactive sessions, direct IDs, invalid tokens and concurrent decisions.

The [domain](../src/backend/Domain/MaintenanceRequest.cs) validates required text for both commands. SQLite `length(trim(...))` counts Unicode code points up to the first NUL, and default `trim` removes ordinary spaces. Direct writes can therefore store tabs alone, invisible text or more than 2,000 UTF-16 units. Restrict database writes to the application. The [review page](../src/frontend/src/Requests.tsx) disables decisions after an uncertain response until an authoritative GET succeeds. Retry refresh issues only a GET.

## Approved enhancement controls

The preceding sections describe the released baseline. Batches 2 to 4 and v0.5.0 implement the controls below. They follow [BR-13–15](requirements.md#5-business-rules) and the [ActivityLog contract](data_model.md#activitylog).

- Administrator-only activation preserves identity, role and history. Never restore old sessions. Recheck the last active administrator and open assignments inside the write transaction. Reject client-supplied activation flags on ordinary profile edits.
- Self-change uses the authenticated principal, current-password verification, the existing 12–128 character policy, CSRF and bounded attempts. Recheck the credential and version inside the transaction. Commit the hash and event before revoking every session under the existing session gate. Apply the same revocation to administrator resets. Never log passwords, hashes, tokens, cookies, secrets or raw request bodies.
- Expose general activity only to administrators. Return event ID, type, actor display name, UTC time and authorized target identifiers. Exclude request events. Supervisors see request history and technicians see only their own. Return cycle, action, actor display name, time and reason. Apply ownership before filtering or paging. Use 404 for foreign request IDs and 403 for excluded roles. Preserve no-store and React text escaping.
- Reject stale mutations with typed 409 responses. Reopening and order creation check the same request version and cycle. Deny an old assignee access after reassignment. Batch 2 implements the account counter and IP protection described below.

## D07–D10 safeguards

Require supervisor authority, confirmation, a visible reason, an expected order version and a different active technician. Check account changes under the same SQLite writer. Reject terminal orders and stale commands. Preserve the original start time and maintenance data. The previous assignee immediately loses progress access. Expose the reassignment event only through the administrator projection, including both assignees and reason.

Landing pages do not grant permissions. Validate profile fields server-side using the [D10 rules](data_model.md#profile-fields). Preserve the existing authorization roles.

## Batch 2 controls

The [account limiter](../src/backend/Services/LoginAttempts.cs) serializes access to a dictionary and expiry queue. Each normalized email occupies one entry in each structure for a fixed minute measured by a monotonic clock. At 10,000 live entries new keys receive 429 until space opens. Existing windows retain their five-attempt limit. The separate 20-per-IP limit remains in the API host. The store is process-local. A restart resets counters and sessions. Capacity pressure can temporarily deny legitimate new identities.

The [visible text validator](../src/backend/Domain/VisibleText.cs) checks trimmed UTF-16 lengths and requires a visible base. It preserves legitimate marks and joiners with visible content. Names and locations reject controls. Request descriptions and rejection reasons allow tabs and line breaks. Asset tags retain their stricter identifier rules. Password validation stays separate.

The [account projection](../src/backend/Services/AdministrationService.cs) selects public fields and the version. Session validation projects active identity fields. The login path retrieves the hash for credential verification. Account detail reads require Administrator access. Request ownership precedes search, status filtering and paging.

Updates and deactivation require `expectedVersion`. Reviews also require `expectedCycle`. The service rechecks the active actor and expected state under the SQLite writer. EF includes the original concurrency tokens in the update predicate. Stale writes return 409 with `urn:mms:stale-version`. The browser requires a fresh read and explicit user action before writing again. Review conflicts and uncertain decisions trigger a GET.

Technician submissions require `submissionId`, `equipmentId` and `description`. The authenticated technician scopes the key. New and equivalent replay responses return 200 with `requestId`. Different validated content under the same owner and key returns 409 with `urn:mms:submission-conflict`. The browser retains the pending UUID and a SHA-256 fingerprint of the payload in per-user tab session storage. The server compares the original equipment and trimmed description. The fingerprint is solely a client-side retry check. Closing the tab can remove recovery information. A blocked or unreadable store prevents unsafe submission while history remains available.

## Batch 3 controls

Activation and self-service password change above are now implemented. [Batch 4](#batch-4-controls) records their events. Release both batches together.

- **Password change.** [AuthService](../src/backend/Services/AuthService.cs) derives the user from the session, checks the expected version, verifies the current password and hashes the replacement. It then rechecks the session, version and stored hash inside the transaction. Commit and revocation of every session share one gate. The route allows five attempts per user per minute and shares the 20-per-IP limit with login.
- **Reactivation.** Administrators restore the same account ID. Existing sessions stay invalid and the user signs in again.
- **Profiles.** Phone and specialization grant nothing. Only Role reaches authorization. Write contracts reject unknown members, including `employeeId`, `jobTitle`, `facilityType`, `address` and `assetTag`.
- **Asset tags.** The server allocates tags under the SQLite writer. A lost registration response warns the administrator to check the list before retrying. The server has no registration idempotency key, so ignoring the warning can create a second record.

- **Own password (D11).** `PUT /api/users/{id}` rejects a password for the signed-in administrator's own account with 400 and `urn:mms:own-password`. The check compares the authenticated ID with the target inside the write transaction, after the version check and before any change. The form hides the field. A borrowed administrator session can no longer replace that account's password through this route. My account still requires the current password.
- **Resets for other accounts.** An administrator can reset any other account, including another administrator. The reset checks the version and revokes every session of the target.

**Remaining limit.** An administrator can create or use a second administrator account to reset the first. This follows from full administrator authority. ActivityLog records these actions.

## Final design security decisions

- **Bootstrap (D13).** The first Administrator comes from a local command without an authenticated actor. It writes no activity event. CreatedAt is the evidence.
- **Audit stages (D12).** The v0.5.0 rebuild of ACTIVITY_LOG must preserve every record and keep restricted foreign keys, typed targets and append-only writes.
- **Scoped lookups.** `listActiveTechnicians()` returns ID and name to supervisors only. Administrators and supervisors read spare part prices through the inventory list. Only administrators create or update inventory. Technicians may use the paged part list only while they have an assigned InProgress order; their response contains part IDs, names, descriptions and available quantities without prices. Other roles are denied by the controller and service (D15). See the [contracts](architecture.md#13-final-design-corrections).

## Batch 4 controls

- **Atomic audit.** A sensitive change and its events share one transaction. If the event cannot be saved, the change is rolled back and sessions stay as they were. Rejected, stale and unauthorized requests record nothing.
- **Unchanged updates.** The role, CSRF, validation, version, duplicate email, last administrator and own-password checks run first. Only then does an update with the same normalized data return without a write or event. A password reset always replaces the hash, records an event and ends the sessions of the user, even if the password is the same.
- **Append-only.** No route updates or deletes an event. The application refuses to save a changed or deleted event. This guards normal application saves only. It is not database-level protection, so bulk commands and direct file access could bypass it. The application uses neither for events.
- **Content.** An event holds the actor, UTC time, type, target, and the cycle and reason for request decisions. It holds no password, hash, email, token or changed values.
- **General log.** Only administrators can read it. The controller and the service both check the role. Request decisions are excluded.
- **Decision history.** Supervisors read any request. Technicians read their own and receive 404 for others. Administrators receive 403.
- **Reopening.** Requires an active supervisor, CSRF token, current version and cycle, visible reason and `confirmed: true`. A direct change between Approved and Rejected is impossible. A pending request returns 409 with `urn:mms:request-pending`. An action dated before the last recorded event returns 409 with `urn:mms:server-clock`.
- **Uncertain results.** After a conflict or lost response the browser reads the saved request before allowing another action. It never repeats the write by itself. If nothing was saved, the dialog returns with the typed reason and the user decides.

**Remaining limits.** Reasons are free text, so a supervisor could type personal data. The log grows for the life of the system. The linked-order check arrived with [v0.5.0](#v050-controls).

## Batch 5 controls

- **New reads.** Each summary, option and suggestion route checks the session and role in the controller, like the existing lists. The service also limits a technician's totals to their own requests. Administrators receive 403 for request totals. Suggestions are for administrators, because only they edit equipment.
- **Exposure.** Location was already visible to every signed-in user in the equipment details. The picker returns the ID, tag, name and location only.
- **Search input.** Limits match the existing lists. Search ignores the case of English letters. Role and ownership limits apply before it. The `%`, `_` and escape characters are matched literally.
- **Navigation.** The interface hides pages by role for clarity only. The API still refuses direct access.
- **Browser storage.** Local storage holds one layout preference, the collapsed sidebar. Session storage keeps the submission recovery entry described in Batch 2. No account data or token is stored.
- **Fonts.** They are served by MMS. The browser contacts no other server.
- **Review data.** The [review script](../tests/README.md#review-the-interface) refuses folders inside the repository, creates its own database and writes a random local password outside Git. The [browser tests](../tests/README.md#run-the-browser-tests) read that password from the environment. Their session files are ignored by Git.

## v0.5.0 controls

- **Access.** Technicians read and change only the orders assigned to them now. Any other order returns 404, so a former assignee loses access at once. Supervisors read all orders and cannot start or complete them. Administrators receive 403. The controller and the service both check the role.
- **Exposure.** The assigned technician sees the problem text of the request, not who reported it. The technician list returns ID and name only. Only supervisors see which order belongs to a request.
- **Eligibility.** Creation and reassignment accept active technicians only. An account with open orders cannot be deactivated or lose the technician role. MMS returns 409 with `urn:mms:open-assignments`.
- **Transitions.** Assigned, InProgress, Completed, Reviewed. A wrong status returns 409 with `urn:mms:order-status`, and an old version `urn:mms:stale-version`. A request with an order cannot be reopened (`urn:mms:order-exists`).
- **Input.** Unknown fields are refused. Shutdown times must be UTC, both present or both absent, in order and not in the future. The server sets every other time and identity.
- **Expired session.** A 401 removes the page as before. The entries of a changed completion form stay in the memory of that tab, never in browser storage, and are not shown on the sign-in page. They return only to the same user ID on the same order. Another sign-in, sign-out or a reload discards them. The session limit is unchanged.
- **Audit.** A reassignment and its event share one transaction. Only administrators read the event, with the reason and both names. Creation, start, completion and review are not events. The order row holds the actors and times.

**Remaining limits.** Maintenance details and reasons are free text and can hold personal data. A completed or reviewed order cannot be corrected (D18). Until the next sign-in or reload, someone with developer tools on an unlocked computer could read a kept draft from memory.

## v0.6.0 controls

- **Access.** Only supervisors reach schedules. The controller and the service both check the role, and the service checks it again inside each write transaction. Technicians see the task and due date of their own orders, not the schedule.
- **Integrity.** An order needs the current schedule version and due date. An old one returns 409 with `urn:mms:stale-version`. An inactive schedule returns `urn:mms:schedule-inactive`, a due date that already has an order `urn:mms:occurrence-exists`, and an ineligible technician `urn:mms:technician-unavailable`. A filtered unique index also allows one order per schedule and due date.
- **Input.** Unknown fields are refused, including the equipment on an edit. The server sets the source, the due date of the order and the next due date.

**Remaining limits.** Schedule changes are not in the Activity log. The task is free text and can hold personal data.

## v0.8.0 controls

- **Access.** Every signed-in user reads the maintenance history. Only administrators and supervisors read the dashboard and reports, and technicians receive 403. The controller and the service both check the role and the session.
- **Exposure.** Technicians see the type of work, completion time, maintenance details and downtime. The server sends them no work order number, technician name or cost. No reporting route returns the text of a request.
- **Administrators.** They see request, work order and schedule numbers with their equipment, and the task text of due schedules, on the dashboard. The lists and records behind them still return 403, so the page shows no links to them.
- **Sensor alerts.** The dashboard shows the newest alerts. Its readers are the same roles that may read the monitoring page (BR-12).
- **Integrity.** All three routes only read. They add no way to change a completed order.

**Remaining limits.** Maintenance details are free text that every signed-in user can read, as BR-12 allows. A hint beside the field asks technicians for technical details only, without personal or confidential information. MMS cannot check this.

## v0.9.0 controls

- **Access.** Only administrators and supervisors read sensors, readings and alerts. The controller and the service both check the role. Technicians receive 403, and their pages request no sensor data.
- **Writes.** No route creates or changes sensors, readings or alerts. The internal worker is the only writer of readings. Sensors come from the local setup command, which needs access to the server and the database file.
- **Setup input.** Unknown, missing, duplicate or invalid entries stop the command before anything is saved. It prints the reason without a stack trace.
- **Failures.** Worker errors go to the server log only. An API user never sees them.

**Remaining limits.** Setup and simulation write no activity events, because the approved event list has none. MMS never deletes readings, so the database grows. See the [approved decisions](enhancement_checklist.md#v090-approved-decisions).
