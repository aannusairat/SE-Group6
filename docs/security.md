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
| Limits | Login allows 20 requests per remote IP and five validated attempts per normalized email per minute. A full account counter cache rejects new keys. Health allows 60 requests per IP per minute. Exceeding a limit returns 429. |
| Disclosure | DTOs expose account ID, name, email, role and active state. Validation and unexpected failures use safe problem details. Keep request bodies, cookies, credentials and keys out of logs and version control. |

The [test evidence](testing.md) includes HTTP replay, negative authorization, migration constraints and browser checks. The [review](refactoring_log.md) records corrections.

## Deployment and operational limits

- Run one API instance. Sessions and login counters are process-local. Restarting the process invalidates sessions and resets limits. Coordinate any multi-instance design with the team before deployment.
- A proxy may share its IP across users. Configure trusted forwarding only for known proxies. Serve the browser and API at one HTTPS origin, restrict allowed hosts and protect the TLS and data-protection keys. The production pipeline uses HSTS.
- Use the [local bootstrap](../README.md) only on an empty user table. Protect the database, backups and service account. Use a deployment secret store for production. UC05 permits self-deactivation or demotion only when another active Administrator remains. The service checks this inside the SQLite write transaction. Rejection returns 409 and preserves the existing session. This protects changes through the application. Restrict direct database writes.
- For future work orders, scope technician access by assignee using the authenticated ID. Test access to another user's record and apply BR-05, BR-06 and BR-12.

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
