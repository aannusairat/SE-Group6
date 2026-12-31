# MMS testing strategy

Use xUnit unit tests for isolated business rules and integration tests for HTTP, DI, security, migrations and SQLite constraints. Use the real relational provider and isolated test databases. Exercise rollback, stale updates and competing writes as each workflow arrives.

For each increment, record the environment, commands, test type, result and failures in this file. Link each scenario to its requirement, design and module in the [matrix](traceability_matrix.md). Use the role, ownership and alternate paths in the [use cases](use_case_descriptions.md) for system tests. Check responsive navigation at 360 and 1280 px. For NFR-04, measure the 95th percentile of equipment and request list calls with five concurrent users, 50 equipment and 200 requests. The target is at most three seconds.

## v0.1.0 foundation results

Run on Windows PowerShell with .NET SDK 10.0.405, runtime 10.0.16, Node.js 24.19.0 and npm 11.17.0. The [README](../README.md) contains the commands. These are local checks on the working branch.

| Check | Result |
|---|---|
| `dotnet tool restore`, `dotnet restore MMS.slnx` | Restored EF CLI 10.0.16 and both projects. NuGet retried three timed-out requests during the initial restore. |
| `dotnet build MMS.slnx --no-restore` | Passed, zero warnings and errors. |
| `dotnet ef database update --project src/backend --no-build` | Applied InitialFacility. The first attempt failed on a missing parent directory. Added directory creation, rebuilt and reran successfully. |
| `dotnet ef migrations has-pending-model-changes --project src/backend --no-build` | No pending changes. |
| `npm.cmd --prefix src/frontend ci` and `npm.cmd --prefix src/frontend run build` | Installed the lockfile, type-checked and built successfully. A running Vite process initially locked a native module. Stopping Vite resolved it. |
| `dotnet test MMS.slnx --no-build` | 10 passed, 0 failed, 0 skipped. VSTest reported a fallback to a private temporary directory for test artifacts. |
| Dependency checks | npm reported zero vulnerabilities. NuGet reported no vulnerable direct or transitive packages for the configured sources. |

### Automated test coverage

[FoundationTests](../tests/Mms.Api.Tests/FoundationTests.cs) uses isolated temporary SQLite files and ASP.NET Core's test host. The DI checks inspect configured cookie and antiforgery settings and verify randomized password hashing with synthetic inputs. Integration checks exercise the following paths.

- Migration and seed, foreign-key enforcement and rejection of a second facility.
- Health response, cache and MIME headers, safe 503 for a missing schema and 429 on request 61.
- HTTPS redirection, development OpenAPI, production HSTS and blocked OpenAPI access.
- Default 401 on a protected test route and 400 on an unsafe test request without a CSRF token.

The first test runs exposed Windows Event Log permissions, pooled file handles, a scoped service resolution error, an unregistered MVC antiforgery filter and a login redirect. Isolated test logging and keys, released the test pool, resolved the hasher in a scope, registered MVC view services and set explicit API status codes. The test routes exist only in the test assembly.

### Browser and connectivity

Node fetch with the exported public certificate returned HTTP 200 from HTTPS health and OpenAPI, and 401 for an unknown API route. Windows curl with Schannel failed to load the certificate, so the direct HTTPS check used Node. Playwright with local Chrome checked `http://localhost:5173/` at 360 × 720 and 1280 × 800. The live Vite proxy returned HTTP 200 and the status page displayed the healthy message at both widths. No horizontal overflow, Vite overlay or normal-load console errors remained after fixing a missing favicon.

On mobile, Check again received an injected HTTP 503 and displayed Retry. Retry made a live request and returned to healthy. The injected failure produced the expected browser resource error. These checks covered the foundation only. Business workflows, role navigation, concurrent writes and the NFR-04 workload remain pending.

## v0.1.0 review regression results

Windows PowerShell, SDK 10.0.405, EF Core 10.0.16, Node.js 24.19.0 and npm 11.17.0. Commands ran against the uncommitted working tree. The [refactoring log](refactoring_log.md) links the findings to the affected modules.

| Verification | Before | After |
|---|---|---|
| `dotnet build MMS.slnx --no-restore` | Passed, 0 warnings and 0 errors | Passed, 0 warnings and 0 errors |
| `npm.cmd --prefix src/frontend run build` | Passed | Passed |
| `dotnet test MMS.slnx --no-build` | 10 passed, 0 failed, 0 skipped | 11 passed, 0 failed, 0 skipped |
| Missing database path | New test reproduced creation of the missing directory | 503 with no directory creation. With an existing parent, 503 with no database file creation. |
| `dotnet ef migrations has-pending-model-changes --project src/backend --no-build` | No pending changes | No pending changes |

The expanded security test rejected a protected, signed test ticket with 401. Cookie tests checked host scope, expiry, Secure, HttpOnly, SameSite and path. The missing-schema test now uses a real empty file. VSTest reported its private temporary directory fallback for test artifacts.

The EF CLI applied InitialFacility to a fresh nested temporary path. A second update applied nothing. SQLite reported one facility row, one migration history row and `integrity_check` returned `ok`. The local database migration list showed InitialFacility. The initial sandboxed migration list and scans needed access to the local database, NuGet settings and package registries. The reruns succeeded.

- `npm.cmd --prefix src/frontend audit --audit-level=low` reported zero vulnerabilities.
- `dotnet list MMS.slnx package --vulnerable --include-transitive --no-restore` reported no vulnerable packages for either project from the configured sources.

### Browser regression

The Browser plugin was unavailable. Playwright used local Chrome at `http://localhost:5173/` with 360 × 720 and 1280 × 800 viewports. Verified the page title, main landmark, level-one heading, button and status role. The accessibility tree reflected success and error text. No screen reader audio test was performed.

The page displayed loading, then healthy after a real HTTPS API response through Vite. Tab focused Check again. Enter triggered a delayed, simulated 503. Another Enter during loading sent no extra request. Space activated Retry and a live 200 restored healthy status. Both viewports showed the sequence 200, 503, 200 with focus on the button through the retry. The only console error was the injected 503. No overflow or Vite overlay appeared.

Computed normal-state contrast ratios were 4.69:1 for secondary text, 14.42:1 for the heading and status text, and 4.50:1 for the button. Screenshots were kept outside the repository. The review covered the status page only.

## v0.2.0 authentication and user management

Windows PowerShell, .NET SDK 10.0.405, EF Core 10.0.16, Node 24.19.0 and npm 11.17.0. The branch started at `v0.1.0` (`e12993e`). The [matrix](traceability_matrix.md) links requirements and design to the [integration suite](../tests/Mms.Api.Tests/AccountTests.cs) and [Foundation tests](../tests/Mms.Api.Tests/FoundationTests.cs).

| Check | Baseline | Candidate |
|---|---|---|
| `dotnet build MMS.slnx --no-restore` | Passed, zero warnings and errors | Passed, zero warnings and errors |
| `dotnet test MMS.slnx --no-build` | 11 passed | 27 passed, 0 failed, 0 skipped |
| `npm.cmd --prefix src/frontend ci` and `npm.cmd --prefix src/frontend run build` | Passed | Passed with the updated lockfile |
| EF CLI update on isolated SQLite | InitialFacility | InitialFacility and AddUsers. No pending model changes |
| Bootstrap command | — | First run created the administrator. A repeat returned exit 1 |

The 16 new cases exercise real middleware, cookies, antiforgery, authorization, isolated SQLite files and password hashing. The test fixture upgrades from InitialFacility and reruns the migration. Assertions cover normalized duplicate addresses, invalid input, persistent account IDs, role and active constraints, stored password verification, both login limits and cache capacity. Captured cookies fail after rotation, logout, expiry, role changes, resets and deactivation. The clock advances 30 minutes without waiting. Competing creates leave one account. Concurrent login and password reset allow either ordering and reject the old session afterward. An injected SQLite trigger fails an update and the prior session stays valid.

The sandbox initially blocked NuGet configuration access. Restore succeeded with the cached packages and an isolated config. EF generation used `--no-build` after a successful explicit build. Windows Event Log permissions masked the first ten new test results. Matching the Foundation console logger yielded 21 passes. A later quoted-email regression reproduced a 204 instead of 400. The corrected validator and expanded suite passed. VSTest reported its private temporary artifact directory fallback.

### Browser verification

The Browser plugin was unavailable. Playwright 1.64.1 used local Chrome at `https://localhost:5173/` with a temporary localhost certificate pinned for the browser and trusted by the Vite proxy. Windows data protection required access outside the sandbox. The isolated host used a fresh database and generated test credentials.

| Flow | 360 × 850 | 1280 × 850 |
|---|---|---|
| Title, visible login, Tab focus, malformed email, wrong credentials, Enter to sign in | Passed | Passed |
| Administrator navigation, create both staff roles, duplicate email, edit, confirm deactivation, inactive denial | Passed | Passed |
| Supervisor and Technician account views, hidden Users link, forbidden API and direct navigation | Passed | Passed |
| Sign out, health and keyboard recheck | Passed | Passed |
| Horizontal overflow, Vite overlay and unexpected console errors | None | None |

The browser received live 200, 204, 401, 403 and 409 responses. Screenshots showed stacked account rows and compact navigation on mobile, a sidebar and table on desktop, and visible status feedback. Without the certificate, HTTP sign-in displayed the HTTPS requirement without calling the account API. The health page still reached the API. Other browsers and the future NFR-04 workload remain outside this check.

`npm.cmd --prefix src/frontend audit --audit-level=low` found zero vulnerabilities. `dotnet list MMS.slnx package --vulnerable --include-transitive --no-restore` reported no vulnerable packages from the configured sources. These scans cover published advisories. The [independent review](refactoring_log.md) checked application behavior.

## v0.2.0 final correction

The [student-approved correction](../prompts/v0.2.0-authentication-review.md) extends BR-02. The same Windows environment produced 27 baseline passes. Both new protection cases initially returned 204 instead of 409. After the correction, `dotnet test MMS.slnx --no-build` passed **33 of 33** with zero skipped. The seven new cases replace one permissive case. `dotnet build MMS.slnx --no-restore` passed with zero warnings and errors. `npm.cmd --prefix src/frontend run build` passed. `dotnet ef migrations has-pending-model-changes --project src/backend --no-build` reported no changes.

The [account tests](../tests/Mms.Api.Tests/AccountTests.cs) check rejected and permitted deactivation and demotion, including an inactive former administrator. The three competing request pairs cover two deactivations, two demotions and one of each. Each returned one 204 and one 409. A fresh list showed exactly one active Administrator. The losing session remained usable. The injected failure test now adds a second administrator to reach the database trigger.

Playwright and local Chrome rechecked the affected flows over HTTPS at 360 × 850 and 1280 × 850. Keyboard actions triggered both conflicts and the specific alert. Cancel returned to the list, the duplicate-email alert remained distinct, and sign-out worked. No horizontal overflow or unexpected console errors appeared. The first script tried to activate Add user while the list was reloading. Waiting for the enabled button resolved the timeout. The earlier full role and health checks remain applicable.

The [matrix](traceability_matrix.md#v020-account-evidence) links each requirement to its evidence. The final amendment was checked through tests and a focused diff, not a second independent review. The prompt compliance tables for v0.2.0 and v0.3.0 are in this file at tag `v0.4.0`.

The correction checks cover application-managed accounts. Direct SQLite changes bypass the service. Sessions and limits remain local to one API process. The concurrency tests exercise competing requests without forcing an exact interleaving.

### v0.2.0 student manual smoke test

The student reported overall success and manually confirmed these scenarios.

- The backend and frontend started successfully.
- HTTP sign-in was restricted and HTTPS was configured.
- The database migration succeeded.
- Invalid administrator bootstrap was rejected.
- Administrator bootstrap and login succeeded with valid configuration.
- The current account information and user list were displayed.
- Supervisor and Technician accounts were created.
- The system rejected both demotion and deactivation of the last active Administrator.
- Validation feedback was clear.

These are the only scenarios confirmed in the student’s manual report.

## v0.3.0 facility and equipment

The [task](../prompts/v0.3.0-facility-equipment-management.md) started from clean `feature/facility-equipment-management` at `v0.2.0` (`f391a2b`). Windows PowerShell, .NET SDK 10.0.405, EF Core 10.0.16 and Node 24.19.0.

| Check | Baseline | Candidate |
|---|---|---|
| `dotnet test MMS.slnx --no-build` | 33 passed | 43 passed, 0 failed, 0 skipped |
| `dotnet build MMS.slnx --no-restore` | Passed | Passed, zero warnings and errors |
| `npm.cmd --prefix src/frontend run build` | Passed | Passed |
| `dotnet ef migrations has-pending-model-changes --project src/backend --no-build` | — | No pending changes |

The [10 new cases](../tests/Mms.Api.Tests/FacilityEquipmentTests.cs) verify facility retrieval and updates, rejected creation, equipment registration, listing, details, updates, all three statuses, invalid input, overposting, immutable tags, rejected deletion, missing records, anonymous and inactive denial, staff access, CSRF and database constraints. Competing registrations of trimmed case variants returned one 204 and one 409 and stored one row. The upgrade retained an existing user and edited facility name. EF CLI applied AddUsers to a fresh isolated database, bootstrap created an administrator, and two updates to the latest migration preserved login.

### Live browser checks

The Browser plugin was unavailable. Playwright 1.64.1 used local Chrome with an isolated HTTPS certificate and the live Vite proxy at `https://localhost:5173/`. All checks below passed at **360 × 850 and 1280 × 850**.

- Administrator used keyboard navigation to edit the facility, register equipment, view details and change status from Operational to Under maintenance. The initial empty list, blank-name validation, duplicate-tag feedback and read-only tag were checked.
- Supervisor and Technician opened the list and details, saw the updated status and description, and returned to the list. Facility navigation and edit controls were absent. Direct facility navigation displayed access denial.
- No page-level horizontal overflow or unexpected console errors appeared. The temporary database, browser script, certificate, key and dependencies were removed.

For the equipment portion of NFR-04, five concurrent authenticated browser sessions each made 20 list requests with 50 stored records. All 100 responses contained 50 items. The 95th percentile including JSON parsing was **20.9 ms**. Full acceptance requires the later 200-request dataset and request list endpoint.

### v0.3.0 review corrections

The [review task](../prompts/v0.3.0-facility-equipment-review.md) added 12 registration cases. Before the correction, all eight invisible-tag cases returned 204 instead of 400. Afterward, all eight returned 400 and the list stayed empty. Four valid tags preserved Arabic letters, Arabic diacritics, Chinese characters and a decomposed accent after trimming. The [tests](../tests/Mms.Api.Tests/FacilityEquipmentTests.cs) retain the duplicate and immutable-tag checks.

| Check | Result |
|---|---|
| FacilityEquipmentTests | 10 baseline, 22 passed after correction |
| Full suite | 43 previous, 55 passed, 0 failed, 0 skipped |
| Backend and frontend builds | Passed, zero backend warnings and errors |
| Chrome via Playwright at 360 × 850 and 1280 × 850 | Both U+200B inputs returned 400 and displayed guidance. Arabic registration succeeded. The visible Details button had the exact accessible name `Details for <asset tag>` and Enter opened the matching item. |

The targeted browser checks used the live HTTPS API and an isolated database. The earlier role, migration and performance evidence remains applicable. NFR-04 stays **PARTIAL**.

### v0.3.0 student manual smoke test

The student confirmed four checks and deferred all remaining manual scenarios to **v1.0.0 final system testing**. Final student approval remains pending.

| Scenario | Student manual result |
|---|---|
| Administrator login | PASS |
| View facility information | PASS |
| Register equipment | PASS |
| View equipment details | PASS |
| Edit the facility name and location, verify persistence and prevent additional facility creation | Deferred |
| View the equipment list and empty state, edit equipment details, change each operational status and verify persistence | Deferred |
| Verify immutable tags, duplicate and concurrent registration, required fields, invalid statuses, invisible characters, multilingual tags and validation feedback | Deferred |
| Verify Supervisor and Technician viewing, administrator-only controls, direct access restrictions, anonymous and inactive denial, antiforgery and rejected extra fields | Deferred |
| Verify responsive layouts at 360 and 1280 px, keyboard navigation, the Details accessible name, loading and error recovery | Deferred |
| Verify migration and preservation of existing data, and complete the NFR-04 equipment and request workload | Deferred |

Record the deferred outcomes during v1.0.0 verification. The 55 automated passes and independent review corrections above remain separate evidence.

## v0.4.0 maintenance requests

[Prompt](../prompts/v0.4.0-maintenance-requests.md) · [Traceability](traceability_matrix.md#v040-maintenance-requests-evidence) · [Integration tests](../tests/Mms.Api.Tests/MaintenanceRequestTests.cs)

Windows build 10.0.26300, Intel Core i7-13700H, 20 logical processors, 31.6 GiB RAM. PowerShell, .NET SDK 10.0.405, runtime and EF Core 10.0.16, Node 24.19.0, npm 11.17.0, Vite 8.4.6. Started on `feature/maintenance-requests` at `v0.3.0` (`ba3782e`).

| Check | Baseline | Candidate |
|---|---|---|
| `dotnet build MMS.slnx --no-restore` | PASS | PASS, zero warnings and errors |
| `npm.cmd --prefix src/frontend run build` | PASS | PASS |
| `dotnet test MMS.slnx --no-build` | 55 passed | 65 passed, zero failed or skipped |
| `dotnet ef migrations has-pending-model-changes --project src/backend --no-build` | — | No pending changes |

The ten xUnit cases use the shared fixture and isolated SQLite files. They cover submission for registered equipment, invalid references, strict payloads, UTC timestamps, ownership, supervisor reads, both decisions, repeat rejection, unsupported mutations, inactive and anonymous denial, CSRF and role restrictions. Approval against approval, rejection against rejection and approval against rejection each returned one 204 and one 409. The saved reviewer, reason and status matched the winner.

EF applied all four migrations to fresh databases. The upgrade test migrated from AddEquipment twice and retained the edited facility, two users and equipment. Invalid states, missing foreign keys and deletion of referenced records failed with SQLite constraint error 19. Reviewed the forward and rollback scripts. Rollback drops the request table and its history.

The initial EF implicit build failed. Explicit build and migration generation with `--no-build` succeeded. Nine request tests initially returned 500 on reads. EF could not translate filtering or ordering after the record projection. Applying both to the entity query first gave ten passes. TypeScript caught an unclosed JSX fragment. Closing it restored the frontend build. VSTest used its private temporary artifact directory.

### Browser checks

Browser plugin unavailable. Playwright 1.64.1 ran Chrome 159.0.8154.113 against `https://localhost:5173/#requests` at 360 × 850 and 1280 × 850. The sandbox blocked Windows key access and Schannel rejected ephemeral keys. A temporary WebApplicationFactory host started the application on Kestrel with an isolated key directory and a one-day PFX using Windows certificate access. Vite verified the API certificate. Chrome accepted the isolated test certificate. Each run used synthetic accounts and a separate database.

- Technician used Tab and Enter to navigate, selected equipment, saw blank-description feedback, submitted three requests and opened details. Reload showed the rejection reason and both timestamps. A second technician saw an empty list and received 404 for a foreign ID.
- Supervisor approved, rejected after blank-reason validation and opened a stale review. The competing supervisor approved first. The stale screen showed 409 feedback and refreshed to Approved without review controls.
- Administrator had no Requests link. Direct navigation showed access denial and the API returned 403.

Checked page identity, rendered content, screenshots, console, error overlays and page width. Both sizes passed with no horizontal overflow or unexpected errors. Expected console responses were 401 before login, 403, 404 and 409.

### NFR-04 local workload

**PASS** for the approved local workload. A separate SQLite database held exactly 50 equipment records and 200 pending requests. One technician submitted all 200. Four supervisors and that technician used five independent authenticated browser contexts. The administrator seeded data and signed out of the test workload by closing its context.

Each user made 20 calls per endpoint. Each batch started five calls together and all five overlapped in all 40 batches. Browser `performance.now()` measured from fetch start through JSON parsing over the HTTPS proxy. Every response returned 200 with the expected unique record count. The 95th percentile uses nearest rank. Setup and login were outside the measurement.

| GET | Samples | Within 3 s | p95 | Maximum |
|---|---:|---:|---:|---:|
| /api/equipment | 100 | 100% | 66.7 ms | 71.7 ms |
| /api/requests | 100 | 100% | 80.7 ms | 101.5 ms |
| Combined | 200 | 100% | 74.6 ms | 101.5 ms |

The target was at least 95% within three seconds. This is local list latency for one dataset. Student manual testing and approval remain pending. All earlier deferred scenarios remain scheduled for v1.0.0, including the final workload repeat.

### v0.4.0 independent review corrections

[Correction prompt](../prompts/v0.4.0-maintenance-requests-review.md) · [Regression cases](../tests/Mms.Api.Tests/MaintenanceRequestTests.cs)

The baseline passed both builds and 65 tests. The API returned 400 for 1,000 emoji padded with spaces. Two of three new cases failed before correction on padded 2,000-unit ASCII and emoji inputs. After trimming before checking length, all 13 request tests passed. Both fields accepted padded boundaries and mixed Arabic, English and emoji. Whitespace-only text, 2,001 ASCII characters and 1,001 emoji returned 400. Each invalid attempt preserved the sole pending record.

The final solution and frontend builds passed with zero backend warnings or errors. `dotnet test MMS.slnx --no-build` passed 68, failed zero and skipped zero. EF reported no pending model changes. The earlier NFR-04 measurements remain applicable because list endpoints and queries were unchanged.

Chrome 159 through Playwright 1.64.1 used the isolated HTTPS setup above at 360 × 850 and 1280 × 850. Before correction, dropping the response after a live 204 left Approve enabled while a technician read Approved. After correction, both widths passed these checks.

- Dropped committed approval and rejection responses. The refreshed status and rejection reason matched persistence and decision controls disappeared.
- Failed the first rejection refresh. The unconfirmed notice remained visible and both decisions stayed disabled. The first keyboard check exposed lost focus. After correction, Retry refresh received focus and Enter fetched the saved rejection without another POST.
- Aborted a write before delivery. The GET returned Pending and allowed a deliberate new decision. A validation 400 kept the form available. A competing 409 displayed the saved approval.
- Checked padded and excessive emoji, blank input, screenshots and page width. The test script waited for enabled navigation and counted the competing POST. Both widths passed without page overflow.

Student manual testing and approval remain pending.

### v0.4.0 maintenance request UI refinement

The [student-requested refinement](../prompts/v0.4.0-maintenance-requests-ui-refinement.md) followed manual smoke testing. Supervisors can review complete requests from cards or Details. Both views share confirmation dialogs, status badges and authoritative refresh.

**Student-reported manual results** — TC-MR-01 through TC-MR-07 all passed (7/7). The student reported coverage of submission, approval, rejection, mandatory rejection reason, cancellation, tracking, terminal decisions, role permissions and ownership. Final student approval remains pending.

**Codex regression run** — `npm.cmd --prefix src/frontend run build` passed. `dotnet test MMS.slnx --no-build` passed 68, failed zero and skipped zero, matching the baseline. EF reported no pending model changes. The UI refinement changed no backend, API, authorization or schema files. The browser host used the existing API binary, verified by matching SHA-256 hashes.

**Codex browser run** — Playwright 1.64.1 and Chrome 159.0.8154.113 at 360 × 850 and 1280 × 850. The isolated HTTPS Vite proxy used localhost:5197 and Kestrel used localhost:7197 because the standard ports were occupied. Both widths passed.

- Cards displayed full descriptions, equipment, submitter and submission time. Quick approval and rejection updated the badges and removed terminal actions. Details and the list agreed.
- Approval focused Cancel and rejection focused the reason field. Tab and Enter worked. Escape restored the opening button for both decisions in both views. Cancel and Escape sent no decision writes. The first Escape check lost focus. Waiting for native dialog close before unmounting fixed it.
- Empty, whitespace-only and oversized reasons were blocked. A stale length warning remained after correction. Clearing it on input restored the valid field state and the corrected reason was saved.
- A competing decision returned 409 and refreshed the saved status. Dropped responses after committed list approval and detail rejection were followed by failed reads. Decisions stayed disabled. Enter on focused Retry refresh fetched the terminal state without another write.
- Each width recorded seven decision POSTs, including the competing write and its conflicting attempt. Repeated Enter, cancellation, invalid input and refresh retries added zero writes.
- Technicians had no decision controls. Administrators had no Requests link and received 403 on direct API access. Screenshots and page width checks showed no horizontal overflow.

Browser verification covered Chrome. The previous NFR-04 list measurements remain applicable. The original plan deferred redesign to v1.0.0. Batch 1 moves search, filters and redesign before v0.5.0.

## Planned checks for later releases

The D07 tests and the corrective part of D08 now exist. See [v0.5.0](#v050-work-orders). The rest of D08 followed in v0.6.0 and v0.8.0. The [checklist](enhancement_checklist.md#approved-engineering-decisions) holds their rules.

- **D07, v0.5.0.** Race reassignment against completion, deactivation, role changes and another supervisor. Assert one valid outcome, no stranded order, preserved work and exactly one event per committed handoff. Test cancellation, empty reasons, inactive targets and both terminal states. The former assignee is denied immediately.
- **D08, v0.5.0 to v0.8.0.** Test both order sources with no shutdown, equal endpoints, a positive interval, missing endpoints and reversed timestamps. Use an order duration that differs from the downtime. Check separate report totals.

## Batch 2 reliability and security

Windows, .NET 10, EF Core 10.0.16, SQLite, Node 24.19.0 and local Chrome. The baseline at `0bb1382` passed 68 tests and both builds. Five new reproductions failed before correction. Four invisible labels returned 204 and cache pressure reopened a blocked account. The focused validation and authentication run passed 50 tests after correction.

| Command | Final result |
|---|---|
| `dotnet build MMS.slnx --no-restore` | Passed, zero warnings and errors |
| `dotnet test MMS.slnx --no-build` | 83 passed, zero failed or skipped. VSTest reported a temporary-directory fallback. |
| `npm.cmd --prefix src/frontend run build` | TypeScript and Vite passed |
| `dotnet ef migrations has-pending-model-changes --project src/backend --no-build` | No pending changes |
| `git diff --check HEAD` | Passed. Git reported Windows line-ending conversion notices. |

The [reliability tests](../tests/Mms.Api.Tests/ReliabilityTests.cs) cover Unicode, padded limits, account expiry, stale versions, competing edits, query validation, deterministic ties and executed SQL. The [request tests](../tests/Mms.Api.Tests/MaintenanceRequestTests.cs) cover ownership, role checks, CSRF, stale cycles, competing decisions, equivalent retries, different content, cross-user keys and concurrent duplicates. Direct duplicate insertion failed with SQLite extended error 2067. The existing account and equipment suites passed. A missing JSON body produced 415, so the missing-version test now sends an empty JSON object and checks 400.

The generated migration initially requested SQLite table rebuilds. EF warned about nontransactional foreign-key toggling and Windows denied event logging. The revised migration uses inline checks on added columns. A fresh isolated database applied all five migrations and bootstrapped an administrator. The upgrade fixture migrated a populated v0.4.0 database twice and verified the original facility, users, equipment, pending request, owner and equipment IDs. Legacy submission ID remained NULL. Versions and cycle started at 1. Invalid zero values and broken foreign keys failed. The active development database was outside the test runs.

### Batch 2 browser verification

The Browser plugin and cached Playwright package were unavailable. Local Chrome used DevTools Protocol with isolated profiles and a temporary HTTPS Vite proxy at `https://127.0.0.1:5147/`. Windows blocked the standard certificate and key store. The temporary test host used ephemeral data protection and a loopback HTTP hop marked HTTPS behind the local TLS proxy. Production TLS configuration remains outside this browser check. Chrome required an unrestricted launch after its GPU subprocess failed in the sandbox.

At 360 × 720 and 1280 × 800, checked page title, navigation, rendered content, screenshots, page width, console and overlay state. Both widths passed with no page-level overflow or unexpected application errors. Cancel retained the edited name and email. A conflicting facility edit disabled Save until a GET displayed the newer values and the administrator explicitly adopted that version. The draft survived. Equipment Details opened the edit form. A competing supervisor decision refreshed the saved approval and removed terminal controls.

History loaded without equipment calls and reached page 2. A simulated equipment failure recovered through Retry. A lost response after a real commit reused the UUID and produced one matching row. Blocked and malformed storage left history accessible. A separate mobile run delayed the first response across navigation, dropped the second response and released the first. The second UUID survived and its retry returned the existing row. The first picker retry had blanked the page by passing a click event as the page number. The corrected callback passed both widths.

### Batch 2 NFR-04

**Passed.** The isolated workload used 50 equipment records, 200 pending requests, four supervisors and one technician in five independent browser contexts. The administrator seeded accounts and equipment and left the workload. The technician submitted all requests. Each user made 20 GETs per endpoint. After an initial overlap assertion failed, the harness synchronized start times and used each browser context’s time origin. All five calls overlapped in each of 40 batches. Timings include fetch and JSON parsing. Percentiles use nearest rank.

| Endpoint | Samples | Within 3 s | p50 | p95 | Maximum |
|---|---:|---:|---:|---:|---:|
| /api/equipment | 100 | 100% | 10.5 ms | 19.7 ms | 22.3 ms |
| /api/requests | 100 | 100% | 8.3 ms | 14.2 ms | 42.6 ms |
| Combined | 200 | 100% | 8.8 ms | 19.7 ms | 42.6 ms |

Every response returned 200 and 50 unique records. A separate four-page traversal returned all 200 distinct request IDs. The threshold is 95% within three seconds. This measures local page latency. Other browsers, production deployment and student manual verification remain pending.

## Batch 3 profiles, accounts and asset tags

Run on 30 December 2026 on Windows, .NET 10, EF Core 10.0.16, SQLite, Node 24.19.0 and local Chrome. All runs used isolated synthetic databases. The active database and the earlier QA database kept their SHA-256 hashes.

| Check | Result |
|---|---|
| `dotnet build MMS.slnx --no-restore` | Passed, zero warnings and errors |
| `dotnet test MMS.slnx --no-build`, run as two parallel filtered halves | 101 passed (28 + 73), zero failed or skipped |
| `npm.cmd --prefix src/frontend run build` | TypeScript and Vite passed |
| `dotnet ef migrations has-pending-model-changes --project src/backend --no-build` | No pending changes |
| `git diff --check` | Passed |

The count before the four approved removals was 98, excluding a temporary browser host that needed its own environment variable. Removing EmployeeId deleted one concurrency test and replaced one normalization test with a profile round trip. A new theory adds four cases that prove each removed field is rejected. 98 − 1 + 4 = 101. The first run of the new upgrade assertion failed four cases because the test composed a raw SQL query incorrectly. A single scalar query fixed the test.

### Batch 3 migration

- A fresh database applied all six migrations.
- A populated v0.4.0 database with 40 users, 50 equipment and 200 requests upgraded with every row preserved. Foreign key and integrity checks passed. Unknown legacy dates stayed NULL and the schema matched a fresh install.
- Downgrade to AddReliabilityControls, upgrade and a repeated update passed.
- AddProfiles was corrected in place. It appeared in no commit, local ref or checked remote head, and the active database had not applied it. The earlier QA database holds the superseded version and must not be used with this build.
- SQLite rebuilds tables with foreign keys switched off outside a transaction. An interruption can leave a partial upgrade. Follow the [backup and restore steps](../README.md#back-up-before-upgrading).

### Batch 3 browser verification

A script drove headless Chrome over HTTPS against the real API and Vite server at 1280 × 800 and 360 × 720. All 102 checks passed, including the two NFR-04 checks. They cover:

- facility and user profile fields, validation messages and saved values
- absence of the four removed fields
- generated asset tags and the lost-response warning, with one saved record
- My account, role navigation, denied pages and 403 responses
- wrong, mismatched and successful password changes, and revocation of a second session
- deactivation, reactivation and rejection of old sessions
- page width on each visited screen and unexpected console errors

This is automated evidence in one browser. It does not replace student testing.

### Batch 3 NFR-04

**Passed.** 50 equipment, 200 requests, four supervisors and one technician. Each user made 20 GETs per endpoint. All five calls overlapped in all 40 batches. Every response returned 200 and 50 unique records. The threshold is 95% within three seconds.

| Endpoint | Samples | Within 3 s | p50 | p95 | Maximum |
|---|---:|---:|---:|---:|---:|
| /api/equipment | 100 | 100% | 19.6 ms | 30.7 ms | 35.6 ms |
| /api/requests | 100 | 100% | 16.5 ms | 41.7 ms | 47.7 ms |
| Combined | 200 | 100% | 18.2 ms | 37.2 ms | 47.7 ms |

### Batch 3 student manual testing

| Area | Student-reported result |
|---|---|
| Facility profile | Passed before the approved removals. Recheck the corrected form. |
| User profile | Creation completed. Remaining checks pending. |
| Equipment profile and asset tags | Passed |
| Deactivation and reactivation | Passed, 7/7 |

Remaining checks on the corrected build:

- [ ] MT-01 Facility shows name, location, description, contact email and phone only. Edit, save and reload.
- [ ] MT-02 Facility rejects a blank name and an invalid contact email.
- [ ] MT-03 Add and edit a user with phone and specialization. No employee ID or job title appears.
- [ ] MT-04 A duplicate email is rejected and the draft stays.
- [ ] MT-05 My account is read-only and correct for each role.
- [ ] MT-06 A technician and a supervisor cannot open Users or Facility.
- [ ] MT-07 A wrong current password and a mismatched confirmation show clear messages.
- [ ] MT-08 A valid password change returns to sign-in. The old password fails and the new one works.
- [ ] MT-09 A second browser signed in as the same user loses its session after the change.
- [ ] MT-10 Repeat MT-01, MT-03 and MT-05 at 360 px width without sideways scrolling.
- [ ] MT-11 Edit your own administrator account. No password field appears and the text points to My account. A profile change still saves.
- [ ] MT-12 Reset another user's password. That user is signed out and can sign in with the new password only.

## Final design corrections

Run on 30 December 2026 in the Batch 3 environment with isolated synthetic databases. The active and earlier QA databases kept their SHA-256 hashes.

| Check | Result |
|---|---|
| New tests before the fix | 1 failed, 6 passed. The own-account reset returned 204 instead of 400 |
| `dotnet build MMS.slnx --no-restore` | Passed, zero warnings and errors |
| `dotnet test MMS.slnx --no-build`, run as two parallel filtered halves | 103 passed (28 + 75), zero failed or skipped |
| `npm.cmd --prefix src/frontend run build` | TypeScript and Vite passed |
| `dotnet ef migrations has-pending-model-changes --project src/backend --no-build` | No pending changes |
| Targeted browser check at 1280 and 360 px | 30 of 30 passed |

The two new tests raise the count from 101 to 103. They cover rejection with a new and the current password, rejection when combined with a role change, a stale version, an unchanged account and session, a normal own-profile edit, the My account change, and a reset by another administrator with revoked sessions.

The browser check covers the hidden field, the direct API rejection, a reset of another user, the ended session, the My account change and page width. Its first run reported five failures. The script expected the wrong landing page and exceeded the login limit of five attempts per minute. After correcting the script, the run passed without application changes.

The Batch 3 NFR-04 measurement was not repeated because the list endpoints did not change. D12, D13 and D14 are design decisions. Their migrations and the sensor command do not exist yet, so nothing was tested for them.

## Batch 4 activity log and reopening

Run on 30 December 2026 in the Batch 3 environment with isolated synthetic databases. The active and earlier QA databases kept their SHA-256 hashes.

| Check | Result |
|---|---|
| `dotnet build MMS.slnx --no-restore` | Passed, zero warnings and errors |
| `dotnet test MMS.slnx --no-build`, run as three parallel filtered parts | 129 passed (26 + 28 + 75), zero failed or skipped |
| `npm.cmd --prefix src/frontend run build` | TypeScript and Vite passed |
| `dotnet ef migrations has-pending-model-changes --project src/backend --no-build` | No pending changes |
| Batch 4 browser script at 1280 and 360 px, all three roles | 94 of 94 passed |
| Batch 3 browser regression with NFR-04 | 102 of 102 passed |
| `git diff --check` | Passed |

All 103 earlier test cases still run. Five needed changes because the old decision columns are gone or the reopen route now exists. They read the decision from ACTIVITY_LOG, expect 400 for an empty reopen body and no longer insert invalid values into removed columns. ACTIVITY_LOG has its own constraint tests. The 26 new cases cover:

- each event type, the actor and time, and absence of secrets
- no event after stale, unauthorized, duplicate, invalid or replayed operations
- rollback of nine kinds of change when the event cannot be saved
- role limits at the API and inside the services, filters and paging
- reopening rules, three review cycles, durations and competing supervisors
- database constraints and the refusal to change or delete an event

### Batch 4 migration

- A fresh database applied all seven migrations.
- A populated v0.4.0 database with 40 users, 50 equipment and 200 requests kept every row. 67 approvals and 67 rejections moved with the same reviewer, time and reason. Foreign key and integrity checks passed. The schema matched a fresh install.
- Ten kinds of damaged legacy data each stopped the upgrade and left the database unchanged.
- The process was killed after each of the 27 statements before the final commit. All 27 databases reopened unchanged and the 200 requests matched. In 23 cases an unfinished journal was on disk. A rerun of the upgrade then succeeded.
- Downgrade restored the original columns and values when only cycle 1 decisions existed. It refused to run when other history would be lost.

### Batch 4 browser verification

The new script covers approval, reopening and rejection with history, required and blank reasons, cancellation, a lost response, a failed action from the details and the list, a stale second supervisor, technician history, denied pages and 403 responses, and every filter and state of the activity log.

### Batch 4 NFR-04

**Passed.** Same workload as Batch 3, with 150 of the 200 requests decided and 50 of those reopened. All five calls overlapped in all 40 batches.

| Endpoint | Samples | Within 3 s | p50 | p95 | Maximum |
|---|---:|---:|---:|---:|---:|
| /api/equipment | 100 | 100% | 12.0 ms | 27.8 ms | 79.2 ms |
| /api/requests | 100 | 100% | 13.1 ms | 26.4 ms | 56.2 ms |
| Combined | 200 | 100% | 12.7 ms | 27.8 ms | 79.2 ms |

### Failures and corrections

- Two new tests first failed because the response time could not be rebuilt by the test client. The history now also returns the start time of the cycle.
- The first interruption script killed the upgrade only after it had committed, so it proved nothing. The statement-by-statement test above replaced it.
- The browser script found that a fast click after Cancel could close the next dialog. Fixed and rerun.

### Batch 4 student manual testing

Pending. Use a new isolated database, because the Batch 3 QA database has the earlier schema. MT-01 to MT-12 also remain pending.

- [ ] MT-13 As a supervisor, approve a request. Its history shows the decision, your name, the time and the response time.
- [ ] MT-14 Reopen that request. A blank reason is refused. A valid reason returns it to Pending in review cycle 2 and keeps the first decision.
- [ ] MT-15 Reject the reopened request. The history shows all three entries in order.
- [ ] MT-16 As the technician who submitted it, read the history. No Approve, Reject or Reopen button appears.
- [ ] MT-17 Open the same request as two supervisors. Decide in one window, then in the other. The second sees the latest state and saves nothing.
- [ ] MT-18 As an administrator, change a user, the facility and an equipment record. Each change appears in the Activity log with your name.
- [ ] MT-19 Filter the Activity log by type, person, target and date. Clear restores the full list.
- [ ] MT-20 As a supervisor and as a technician, open `#activity`. Access is denied.
- [ ] MT-21 Repeat MT-14 and MT-19 at 360 px width without sideways scrolling.

## Batch 4 unchanged updates

Run on 30 December 2026 in the same environment with isolated databases.

| Check | Result |
|---|---|
| New tests before the fix | 1 failed, 4 passed. The unchanged save attempted a write |
| `dotnet build MMS.slnx --no-restore` | Passed, zero warnings and errors |
| `dotnet test MMS.slnx --no-build`, run as three parallel filtered parts | 134 passed (31 + 28 + 75), zero failed or skipped |
| `npm.cmd --prefix src/frontend run build` | TypeScript and Vite passed |
| Pending model changes | None. No migration was needed |
| Batch 4 browser script, with six unchanged-save checks added | 100 of 100 passed |
| Batch 3 browser regression with NFR-04 | 102 of 102 passed |
| `git diff --check` | Passed |

The five new tests cover:

- identical data and data that differs only in spaces, email case or blank optional fields, with database triggers that reject any write
- role, sign-in, CSRF, validation, stale version, duplicate email and own-password checks on unchanged data
- each editable field of the three records, one version step and one event per change
- password resets and role changes with unchanged details, including a reset to the same password
- an unchanged save competing with a real edit

`EachCatalogedChangeRecordsItsEventsWithoutSecrets` expected an event for an unchanged save. It now expects none.

- [ ] MT-22 Save a user, the facility and an equipment record without changing anything. The save succeeds and the Activity log shows no new entry. Pending with the other manual checks.

## Batch 5 interface redesign

Run on 30 December 2026 in the same environment with isolated synthetic databases. The active and earlier QA databases kept their SHA-256 hashes.

| Check | Result |
|---|---|
| Baseline before the redesign | 134 passed, zero failed or skipped |
| `dotnet build MMS.slnx --no-restore` | Passed, zero warnings and errors |
| `dotnet test MMS.slnx --no-build`, run as two parallel filtered parts | 139 passed (36 + 103), zero failed or skipped |
| `npm.cmd --prefix src/frontend run build` | TypeScript and Vite passed |
| Pending model changes | None. No migration was needed |
| `npm.cmd audit` and `dotnet list package --vulnerable` | No known vulnerable packages. No package was added |
| Browser workflows at 360, 390, 768, 1280 and 1920 px | 514 of 514 passed |
| Accessibility scans with axe-core at 390, 768 and 1280 px | 102 scans, no violations |
| Keyboard, zoom and motion | 354 tab stops visible and on screen. No sideways scrolling at 200% and 400% zoom with wider text spacing. No motion when the system asks for less |
| Layout check of the main pages of each role at 360, 390, 768 and 1920 px | No overflow, clipped labels or console errors. An earlier run covered 1024 and 1280 px |
| `git diff --check` | Passed |

One earlier test changed. It now expects the location in each equipment row. The five new tests cover list totals, counts per role, access limits, literal search and the size limits of suggestions.

### Batch 5 browser verification

The script used all three roles and real API calls. It ran in Chrome.

| Area | Checks |
|---|---|
| Navigation | Menus, starting pages, denied pages with 403, collapsed sidebar after reload, phone drawer, profile menu, both Sign Out controls |
| Lists | Totals as filters, search, 10, 25 and 50 records, page numbers, Back and reload, empty results |
| Equipment and users | Required fields, new and saved categories, duplicate email, deactivation, reactivation, last administrator message |
| Saving | Unchanged saves, stale edits with both choices, unsaved changes on links, Back, sign-out and reload |
| Requests | Submission, lost responses, retry without a duplicate, blocked storage, approval, rejection, reopening, conflicts and uncertain results |
| Account | Wrong password, mismatch, change, ended session, new sign-in |
| Failures | Loading, server error, lost connection, missing record, expired session |

Some failures were simulated in the browser, such as lost responses, server errors, the last administrator refusal and an expired session. The server side of the refusals has its own automated tests.

### Batch 5 NFR-04

**Passed.** Four supervisors and one technician, 50 equipment and 200 requests, 150 of them decided and 50 reopened. Each user made 20 GETs per endpoint. All five calls overlapped in all 140 batches, and every response had the expected records and totals.

| Endpoint | Samples | Within 3 s | p50 | p95 | Maximum |
|---|---:|---:|---:|---:|---:|
| /api/equipment, 50 records | 100 | 100% | 5.2 ms | 15.1 ms | 36.3 ms |
| /api/requests, 50 records | 100 | 100% | 5.3 ms | 22.3 ms | 68.6 ms |
| /api/equipment, page 2 of 10 records | 100 | 100% | 6.8 ms | 17.1 ms | 19.8 ms |
| /api/requests, page 2 of 10 records | 100 | 100% | 5.4 ms | 17.8 ms | 18.3 ms |
| /api/equipment/summary | 100 | 100% | 5.8 ms | 20.8 ms | 28.1 ms |
| /api/requests/summary | 100 | 100% | 6.2 ms | 23.2 ms | 24.1 ms |
| /api/equipment/options | 100 | 100% | 10.5 ms | 31.6 ms | 42.4 ms |
| Combined | 700 | 100% | 6.1 ms | 22.1 ms | 68.6 ms |

### Batch 5 failures and corrections

- On the old build, an unchanged facility save followed by a real save gave a false conflict (204, then 409). Both now save.
- An error message that appeared while the user pressed Save moved the button and lost the click. Fixed.
- After a refused save, the focus was lost. Fixed.
- Tables were unreadable at 768 px. Rows now become cards when the list is narrow.
- The phone menu had two close buttons. Fixed.
- Independent review found 13 issues, five of them Medium. All are fixed. Eleven were checked in the browser. Two were corrected without reproducing them: the endless wait in the review script, and a competing edit in the moment of a status change. See the [refactoring log](refactoring_log.md#batch-5-interface-redesign).
- Some runs stopped at the limit of 20 sign-in and password attempts per minute. The limit worked as designed. The script now spreads these checks.

### Batch 5 limits

- Only Chrome was used. Other browsers, real phones and screen readers were not tested.
- Date fields follow the language of the browser, so their typing order can differ from the displayed dates.
- Search ignores the case of English letters only. Accented letters such as É and é still differ.

### Batch 5 final refinements

Run on 30 December 2026 on new isolated databases, after the last code change.

| Check | Result |
|---|---|
| New search test before the change | Failed as expected: "PUMP" found 0 of 2 records |
| `dotnet build MMS.slnx --no-restore` | Passed, zero warnings and errors |
| `dotnet test MMS.slnx --no-build`, run as two parallel filtered parts | 140 passed (68 + 72), zero failed or skipped |
| `npm.cmd --prefix src/frontend run build` | TypeScript and Vite passed |
| `start.ps1 -Test`: clean install, new database, browser tests at five widths | 333 passed, 4 intended skips, zero failed, in 2.2 minutes |
| Pending model changes | None |
| `npm.cmd audit` in both packages, `dotnet list package --vulnerable` | No known vulnerable packages |
| NFR-04 with three search calls added | Passed. 1,000 samples, all within 3 s, combined p95 21.0 ms |
| `git diff --check` | Passed |

- **Search.** The [API test](../tests/Mms.Api.Tests/ListSupportTests.cs) covers each searched field of the four lists in another letter case, Arabic, the literal characters `%` and `_`, `\` on equipment, filters, totals, a technician's own records and the 403 for the Activity log. The [browser test](../tests/browser/specs/search.spec.ts) repeats the letter-case check from each page.
- **Performance.** The p95 of the three search calls was 15.0, 16.7 and 19.3 ms, in line with the lists without a search.
- **Sign-in panel.** Inspected at 320, 360, 768, 1024, 1280 and 1920 px and in short windows of 740 × 360, 844 × 390 and 1280 × 560.
- **Skipped tests.** The facility test runs in one project and covers all five widths itself, because MMS has a single facility record. The other four projects skip it.

**Corrections.**

- The first desktop run had 18 failures. All came from the new tests, such as ambiguous selectors and a wrong expected status code. MMS was correct.
- That run also showed that the name of a search field included its clear button for screen readers. Fixed.
- Gauge lines ran behind the text on portrait tablets and in short windows. The gauge now follows both the width and the height.
- The sign-in fields touched the right edge between 720 and 767 px. Fixed.

**Independent review.** The same read-only reviewer read the current code and confirmed that all 13 earlier findings are fixed, without regressions. For the refinements it reported no High or Medium finding and six Low ones. All six are corrected. In a closing check the reviewer confirmed them and reported three wording issues, corrected afterward. The reviewer read code and documents only and did not run the tests.

| Finding | Correction |
|---|---|
| A browser test could fail when parallel tests wrote between its two reads | It repeats the comparison |
| The picker test passed without the fix it covers | It now holds the response. It fails when the fix is removed |
| The API search test missed the facility name and the name of the person | Both added |
| `start.ps1 -Test` could take a test file for the data folder | Test arguments are a separate parameter |
| The gauge rule for short windows started at 768 px instead of 720 px | Now 720 px |
| The browser tests used 19 of 20 sign-in attempts | The password test runs at two widths, 15 attempts in total |

### Browser check coverage

The browser tests replace the earlier script. Its 514 counted single checks. The 333 counts whole tests, each with several checks. Every earlier workflow, all 102 accessibility scans and the 15 keyboard routes remain, and search tests were added. These checks are narrower than before:

- The password change runs at 390 and 1280 px instead of five widths, because of the sign-in limit.
- Page overflow is checked at the end of each test and in selected dialogs, not after every list load.
- The separate layout check for clipped labels, listed above, was not stored in the repository.
- The refused sign-in is simulated. The API tests cover the real refusal.
- Three small checks were dropped: closing the phone menu from a link to the current page, the invalid address `requests/summary`, and a forced-colors screenshot.

### Batch 5 final corrections

Run on 30 December 2026 after the quality gate. No product code changed, so the backend tests, builds and full browser run were not repeated.

| Check | Result |
|---|---|
| `start.ps1 -Test keyboard.spec` on a new isolated database | 35 passed: 3 sign-ins, 15 keyboard routes, 15 zoom checks and 2 motion tests |
| `npm.cmd run check` in `tests/browser` | Passed |
| CD02 source and export | All 86 cells match in text, style, geometry and connections. PNG preview inspected |
| Local links and anchors in every Markdown file | No broken link, after the student removed the course PDF and its four references were corrected |
| `git diff --check` | Passed |

The motion test now covers the sign-in page, field errors, sidebar, confirmation dialog, details panel and phone menu. Each place must animate normally and stay still with reduced motion. The earlier version covered only the sign-in page. The full suite now holds one more test than the 333 above.

### Batch 5 screenshots

Synthetic data only. Taken again after the final refinements.

| Desktop | Phone |
|---|---|
| [Sign in](screenshots/batch-5/sign-in.png) | [Requests](screenshots/batch-5/phone-requests.png) |
| [Equipment list](screenshots/batch-5/equipment-list.png), [details](screenshots/batch-5/equipment-details.png), [form](screenshots/batch-5/equipment-form.png) | [Navigation](screenshots/batch-5/phone-navigation.png) |
| [Requests at 1920 px](screenshots/batch-5/requests-list-1920.png), [request details](screenshots/batch-5/request-details.png) | [Submit a request](screenshots/batch-5/phone-submit.png) |
| [Users](screenshots/batch-5/users-list.png), [activity details](screenshots/batch-5/activity-details.png), [account](screenshots/batch-5/account.png) | |

### Batch 5 student manual testing

Pending. Start with the [review script](../tests/README.md#review-the-interface). MT-01 to MT-22 also remain pending. Follow the new page layout where their wording differs.

- [ ] MT-23 Sign in as each role. The starting page and menu match the role. Sign out once from the sidebar and once from the profile menu.
- [ ] MT-24 On Equipment, click a total, search, change the page size and open page 2. Open a record and go back. The list is as you left it.
- [ ] MT-25 Register equipment with a saved category and a new location. The next form suggests the new location.
- [ ] MT-26 Edit a record, then click another menu item. MMS asks before discarding. Keep editing preserves your text.
- [ ] MT-27 Save the facility without changes. MMS says so. Change one field and save. It succeeds without a conflict message.
- [ ] MT-28 Open an activity entry with the keyboard only. Escape closes it and returns to the same row.
- [ ] MT-29 Repeat MT-23 and MT-24 at 390 px, and submit, approve and reject a request there.
- [ ] MT-30 Turn on reduced motion in Windows. Pages and dialogs appear without movement.
- [ ] MT-31 Check that Arabic names and mixed text read correctly in lists and details.
- [ ] MT-32 Search the same word in capital and small letters on Users, Equipment, Requests and Activity log. The results match.

## v0.5.0 work orders

Run on 30 December 2026 on Windows with Chrome and isolated synthetic databases. The active and earlier QA databases kept their SHA-256 hashes.

| Check | Result |
|---|---|
| Baseline before the increment | 140 passed, zero failed or skipped |
| `dotnet build MMS.slnx` | Passed, zero warnings and errors |
| `dotnet test MMS.slnx --no-build`, run as three parallel filtered parts | 169 passed, zero failed or skipped. The parts report 29 + 99 + 42, because one race test matches two filters |
| `npm.cmd --prefix src/frontend run build`, `npm.cmd run check` in `tests/browser` | Passed |
| `dotnet ef migrations has-pending-model-changes` | No pending changes |
| `start.ps1 -Test`: new database, browser tests at five widths | 409 passed, 4 intended skips, zero failed, in 4.3 minutes |
| `npm.cmd audit` in both packages, `dotnet list package --vulnerable` | No known vulnerable packages. No package was added |
| `git diff --check` | Passed |

| Type | New tests | Covers |
|---|---|---|
| Unit | 1 in [WorkOrderTests](../tests/Mms.Api.Tests/WorkOrderTests.cs) | Downtime and cost limits, creation from an approved request only |
| Component | 1 in WorkOrderTests | Role and assignment checks inside the services, without the controllers |
| Integration | 27 in WorkOrderTests and [WorkOrderMigrationTests](../tests/Mms.Api.Tests/WorkOrderMigrationTests.cs) | Lifecycle, every route by role, transitions, invalid input, zero downtime, reassignment, linked requests, lists, races, constraints, migration |
| System | 7 in [work-orders.spec](../tests/browser/specs/work-orders.spec.ts), at five widths | The complete workflow, errors and drafts, slow and lost answers, stale changes, reassignment, filters and totals |

### v0.5.0 mandatory gates and races

- **Creation against reopening.** Two supervisors act at once. Exactly one succeeds, and no order is linked to a pending request.
- **Reassignment (D07).** It races completion, start, another reassignment, deactivation and creation. One valid outcome remains, open work never belongs to an ineligible account, and each committed handoff has one event. A failed event undoes the reassignment.
- **Migration.** Upgrade and downgrade keep every event. A failed upgrade rolls back and can be repeated. A downgrade that would lose work orders is refused.
- **Populated copies.** A copy of the active database and a copy of the Batch 5 database (87 events, 34 requests, 50 equipment, 13 users) upgraded with identical rows and ID sequences. Integrity and foreign key checks passed. The copies were then deleted.

### v0.5.0 NFR-04

**Passed.** Five concurrent users, 85 equipment, 240 requests and 129 work orders. All 1,000 samples finished within 3 s, with a combined p95 of 6.4 ms and a maximum of 14.7 ms. The p95 of the work order calls was 7.7 ms for the list, 7.6 ms with a search, 6.6 ms with filters and 6.7 ms for the totals.

### v0.5.0 failures and corrections

Defects and their fixes are in the [refactoring log](refactoring_log.md#v050-work-orders).

- The first run after the schema change had 17 failures. Twelve migration tests expected one pending migration and one test expected no work order columns. The expectations were updated. The others found the activity log query that SQLite could not run.
- Three new tests failed because they moved the clock past the session limit. The tests now use shorter steps.
- The first full browser run had 403 passes, 4 intended skips and 1 failure, a badge that could not wrap at 400% zoom. Fixed.
- **Independent review.** A read-only reviewer reported one Medium and two Low findings and no backend defect. New browser tests failed on both interface findings at all five widths, then passed after the fix. The third concerned a test: the constraint rows did not prove that an order has one source. The test now checks the name of each broken rule, and it fails when that rule is weakened. The reviewer confirmed all corrections by reading.

### v0.5.0 limits

- Only Chrome was used. Real phones, screen readers and daylight saving changes were not tested.
- Races depend on timing. When the reviewer moved the reassignment checks out of the transaction, the deactivation race caught it in 2 of 4 runs.
- When a corrected shutdown start also resolves an error on the shutdown end, that message stays until the next check or save.
- An expired session still discards the text of other forms and dialogs, such as a new request or a reassignment reason. The completion form keeps it since the [closure](#v050-closure).
- D08 has no preventive orders or reports to test until v0.6.0 and v0.8.0.

### v0.5.0 closure

Run on 30 December 2026 on a new isolated database, for the affected parts only. The full suites above were not repeated.

| Check | Result |
|---|---|
| New expired session test before the fix, at 1280 px | Failed. After signing in again the form was empty |
| Work order browser tests after the fix, five widths | 43 passed, including 3 sign-ins |
| Account, sign-in, failure, recovery, request, equipment, user and facility browser tests | 155 passed, 4 intended skips, 1 failed in an unstable older test, corrected below |
| Accessibility, keyboard and zoom tests of the work order pages | 43 passed, including 3 sign-ins |
| Work order backend tests, `dotnet build MMS.slnx`, frontend build, `npm.cmd run check` | 29 backend tests and all builds passed, zero warnings |
| CD02 source, SVG and service operations | All 87 cells match. No change needed. Parts, schedules and reports in CD02 belong to later releases |

The test removes the session cookie, so the server refuses the save with a real 401. The return to a session is simulated to save sign-in attempts. It also checks that the draft is absent from the sign-in page and browser storage, and that another user who signs in never receives it.

The one failure was a race in the older test of a lost request submission. It sometimes reloaded the page before the request was sent, so its simulated loss hit the retry instead. MMS behaved correctly. In 190 repeats the old test failed 3 times. It now waits for the lost answer first and passed 120 of 120 repeats at three widths.

### v0.5.0 student manual testing

Pending. Start with the [review script](../tests/README.md#review-the-interface). MT-01 to MT-32 also remain pending.

- [ ] MT-33 As a supervisor, open an approved request and create a work order. The request links to it and can no longer be reopened.
- [ ] MT-34 As the assigned technician, start the work and complete it with a shutdown interval and a cost. The details show the correct downtime.
- [ ] MT-35 Complete another order without a shutdown. The downtime is None.
- [ ] MT-36 As a supervisor, mark a completed order as reviewed. No further action is offered.
- [ ] MT-37 Reassign an open order with a reason. The former technician can no longer open it. The new technician sees the same status and times.
- [ ] MT-38 As an administrator, deactivate a technician with open work. MMS refuses and explains why. The Activity log shows the reassignment from MT-37.
- [ ] MT-39 Repeat MT-33 and MT-34 at 390 px width.
- [ ] MT-40 Fill in a completion form and wait more than 30 minutes, then save. Sign in again as the same technician. Your entries are back and the order is still in progress.

## v0.6.0 preventive maintenance

This section records the state before the merge. The pending automated checks later passed on real SQLite as part of the [v0.7.0 regression](#v070-browser-regression). Manual testing is still pending.

**The real test suite has not been run yet.** The agent worked in an environment that blocks NuGet, so EF Core, SQLite and xUnit could not be installed. It ran the real API code on a temporary in-memory replacement of EF Core, kept outside the repository. These results show how the code and pages behave. They do not show that the queries run on SQLite.

| Check, 30 December 2026, Linux | Result |
|---|---|
| Frontend build, `npm run check` in `tests/browser` | Passed |
| Browser tests at five widths, on the replacement | 468 passed, 4 intended skips, zero failed |
| 16 new API tests in [ScheduleTests](../tests/Mms.Api.Tests/ScheduleTests.cs), on the replacement | 16 passed |
| [WorkOrderTests](../tests/Mms.Api.Tests/WorkOrderTests.cs), on the replacement | All passed except two that need real SQLite triggers and constraints |
| `dotnet test MMS.slnx` with EF Core and SQLite | **Pending, required before the merge** |
| `dotnet ef migrations has-pending-model-changes` | **Pending.** No migration is expected |
| Browser tests on a real review database | **Pending** |

| Type | New tests | Covers |
|---|---|---|
| Unit | 1 in ScheduleTests | Role, interval, next date and inactive rules in the domain |
| Component | 1 in ScheduleTests | Role checks inside the service, without the controller |
| Integration | 14 in ScheduleTests | Schedules, orders, both sources, lists, local day, invalid input, roles, rollback, races |
| System | 5 in [schedules.spec](../tests/browser/specs/schedules.spec.ts), with new cases in the navigation, search, accessibility and keyboard tests | The complete workflow, deactivation, conflicts, a lost answer and totals |

The two race tests passed in 6 of 6 repeats on the replacement.

### v0.6.0 failures and corrections

- The first full browser run ended when the replacement ran out of memory on the Activity log. It recompiled nested lookups for every row. The replacement was corrected, not MMS. The next complete run passed.

### v0.6.0 limits

- The three pending checks above are the main risk. EF Core must translate the new joins for SQLite.
- NFR-04 was not measured for the schedule list.
- CD02 has no operation for the schedule totals. The diagram needs `countPreventiveActivities()`, as v0.5.0 did for work orders.
- Reports for preventive downtime (D08) follow in v0.8.0.

### v0.6.0 student manual testing

Pending.

- [ ] MT-41 As a supervisor, add a schedule with a past due date. It appears first in the list as Overdue.
- [ ] MT-42 Create a work order from it. The dialog names the due date and the next one. Afterward the schedule shows the next date and links to the order.
- [ ] MT-43 As the assigned technician, open the order. It shows Preventive, the task and the due date. Start and complete it.
- [ ] MT-44 Edit the schedule and enter the due date that already has an order. MMS refuses and explains why.
- [ ] MT-45 Make the schedule inactive. MMS asks first. The Create work order button disappears and existing orders stay open.
- [ ] MT-46 Open the same schedule in two tabs, create an order in one, then try in the other. Only one order exists.
- [ ] MT-47 Sign in as an administrator and as a technician. Neither sees Preventive maintenance in the menu.
- [ ] MT-48 Repeat MT-41 and MT-42 at 390 px width.

## v0.7.0 spare parts and maintenance costs

The feature branch adds integration coverage in [WorkOrderTests](../tests/Mms.Api.Tests/WorkOrderTests.cs) and a browser workflow in [spare-parts.spec](../tests/browser/specs/spare-parts.spec.ts). After the student installed the .NET SDK and restored dependencies, `dotnet build MMS.slnx` passed. The first full test run exposed five failures; corrections are recorded below. The [browser regression](#v070-browser-regression) section holds the latest results.

| Baseline check before edits | Result |
|---|---|
| `dotnet build MMS.slnx` | Could not start: `dotnet` is not installed or available on PATH. |
| `npm.cmd --prefix src/frontend run build` | Could not compile: the local `tsc` executable is missing. |
| `npm.cmd --prefix tests/browser run check` | Could not compile: the local `tsc` executable is missing. |
| `npm.cmd --prefix src/frontend ci --offline` and browser `ci --offline` | Could not install dependencies: required packages were not present in the local npm cache (`vite@8.4.6` and `undici-types@7.24.6`). |
| `dotnet test MMS.slnx --no-build` and browser suite | Not run because the .NET and local npm dependencies are unavailable. |

| Test type | Coverage added | Result |
|---|---|---|
| Integration | D15 role access, stock visibility, invalid and insufficient usage rollback, historical price, total calculation, stale inventory update and competing completions | First run: 183 of 188 passed. After the corrections: 188 passed |
| System | Administrator inventory entry, supervisor read access, technician unpriced usage at completion and supervisor historical cost view | First run failed at all five widths. After the corrections: passed at all five |

### First integration run and corrections

The student ran `dotnet test MMS.slnx --no-build`: 188 tests total, 183 passed, 5 failed. Two migration downgrade cases incorrectly expected no pending migrations after intentionally downgrading to `AddActivityLog`; their expectation now names the still-pending v0.7 migration. Two reassignment cases compared the expanded response record including a deserialized collection; they now compare the reassignment fields. The spare-parts test had a duplicate pre-start denial assertion; investigation found the list service omitted the approved technician access rule, which is now applied for technicians assigned to an InProgress order. The rerun passed 188 of 188.

### v0.7.0 browser regression

The student's first browser run gave 480 passed, 5 failed and 4 skipped. All five failures were in [spare-parts.spec](../tests/browser/specs/spare-parts.spec.ts). There were three separate causes. The first two hid the third.

| Cause | Origin | Evidence | Correction |
|---|---|---|---|
| The test opened the completion page before the start was saved. At 360, 390 and 1920 px it stayed on "This work order cannot be completed now". | Test synchronization | A trace showed the new page's read overtaking the start request. The database held InProgress while the page showed Assigned. The heading check passed because it matched the loading title, which has no order number. | Wait for the start message, then for the heading with the order number. |
| The test never answered "Was the equipment shut down?". At 768 and 1280 px no confirmation dialog opened. | Test data. The validation is correct. | The screenshots show "Choose whether the equipment was shut down." | Answer No. |
| The supervisor's work order showed the line total but not the recorded unit price. | Application | With the first two corrected, all five widths failed on the existing `2.125 JOD` assertion. The API already returned the price. | [Show it](refactoring_log.md#v070-browser-regression) beside the quantity. |

No assertion, timeout or skip was relaxed.

| Check after the corrections, 31 December 2026, Windows | Result |
|---|---|
| `dotnet test MMS.slnx --no-build` | 188 passed |
| `dotnet ef migrations has-pending-model-changes` | No changes |
| Frontend build and `npm run check` in `tests/browser` | Passed |
| spare-parts.spec, three repeats at each of five widths | 15 of 15 passed |
| Full browser suite on a new isolated database | 485 passed, 4 intended skips, zero failed |
| Migration of a populated v0.5.0 review database copy, the same schema as v0.6.0 | Applied. All rows of the eight existing tables unchanged, integrity and foreign key checks clean |

Limits: Chrome only. The upgraded copy held no preventive schedules. A user who opens the completion address by hand while the start is still being saved can see the outdated status until the page is opened again. The server state stays correct. Student review and manual testing remain pending.

## v0.8.0 maintenance history, reports and dashboard

The [prompt](../prompts/v0.8.0-history-reporting.md) defines the scope. The student ran the build and the full test suite on SQLite at `bc0f54b`, and both passed. The agent's environment could not download the NuGet packages, so its own checks used a replacement for EF Core. The other SQLite checks ran later, on the merged code, in the [integration](#v080-and-v090-integration).

| Test type | Coverage added |
|---|---|
| Integration | 11 cases in [ReportingTests](../tests/Mms.Api.Tests/ReportingTests.cs): history of both sources, privacy, every route by role, response times across reopening, totals for each source, refused intervals, price at use, dashboard |
| System | 6 tests in [reporting.spec](../tests/browser/specs/reporting.spec.ts) at five widths, and the new pages in the navigation, accessibility and keyboard tests |

### v0.8.0 student run

| Check, 31 December 2026, Windows, branch commit `bc0f54b` | Result |
|---|---|
| `dotnet build MMS.slnx --no-restore` | Passed |
| `dotnet test MMS.slnx --no-build` | 199 passed, 0 failed, 0 skipped |

### v0.8.0 checks before handover

The agent compiled the backend and ran the API with a temporary in-memory replacement for EF Core, kept outside the repository. This checks the calculations, access rules, routes and pages. It does not check the SQL that EF Core generates, the database constraints or the migrations. The student run above covers these for the tested cases.

| Check, 31 December 2026, Linux | Result |
|---|---|
| Frontend build and `npm run check` in `tests/browser` | Passed |
| ReportingTests on the replacement | 11 passed |
| Full browser suite on the replacement | 517 passed, 4 skipped, 16 failed. All 16 are the first cause below |
| Equipment, reporting, navigation, accessibility and keyboard specs after the correction | 289 passed, 1 failed. See the second cause below |

| Failure | Cause and correction |
|---|---|
| Four equipment tests at up to five widths | They expected administrators to start on Equipment. The first page is now Dashboard (UX-023). The tests open Equipment first. |
| `technician work-orders shows every tab stop`, once | One link was not yet in view when it was checked. It passed in the full run and in five repeats. No cause was confirmed and nothing was changed. |
| First run of ReportingTests | The tests moved the clock past the 30-minute session. The waits are shorter now. |

### v0.8.0 checks open at handover

The [student run](#v080-student-run) closed the first two on the v0.8.0 code. The other three closed on the merged code in the [integration](#v080-and-v090-integration), which also repeated the first two.

- [x] `dotnet build MMS.slnx`
- [x] `dotnet test MMS.slnx` on SQLite
- [x] `dotnet ef migrations has-pending-model-changes`
- [x] Full browser suite with `start.ps1 -Test`
- [x] NFR-04 workload, repeated as the increment plan requires

### v0.8.0 student manual testing

Pending.

- [ ] MT-49 Sign in as an administrator and as a supervisor. Both start on Dashboard. A technician starts on My work orders and has no Dashboard or Reports in the menu.
- [ ] MT-50 As a supervisor, select Pending under Maintenance requests. The list opens with that filter.
- [ ] MT-51 As an administrator, open the dashboard. Requests, work orders and schedules have no links.
- [ ] MT-52 Complete a corrective order with a shutdown of two hours and a cost. The equipment shows it under Maintenance history with the same downtime and cost.
- [ ] MT-53 Open the same equipment as another technician. The work is listed without the technician name and cost.
- [ ] MT-54 Complete a preventive order without a shutdown. In Reports, only the preventive row changes and its downtime does not increase.
- [ ] MT-55 Reject a request, reopen it and approve it. In Reports, the first response count rises by one and the review cycles by two.
- [ ] MT-56 Repeat MT-50 and MT-52 at 390 px width.

## v0.9.0 simulated IoT monitoring and alerts

Run on 31 December 2026 on Windows with Chrome. Every database was isolated. Before the change, `dotnet test MMS.slnx` passed 188 of 188.

| Check | Result |
|---|---|
| `dotnet test MMS.slnx` | 227 passed, zero failed: 188 existing and 39 new. Rerun after the final refinements |
| `dotnet ef migrations has-pending-model-changes` | No changes |
| Frontend build and `npm run check` in `tests/browser` | Passed |
| Monitoring, navigation and search browser tests at five widths, before the review | 98 passed |
| Full browser suite on a new database, after the review corrections | 534 passed, zero failed, 4 skipped in 4.1 minutes. The skipped runs are the facility test, which checks every width in one run. This run came before the final refinements |
| Full browser suite on a new database, after the [final refinements](refactoring_log.md#v090-final-refinements) | 537 passed, **2 failed**, 4 skipped as before, in 10.1 minutes. Both failures are one equipment test with a [timing weakness](#v090-failures-and-corrections), at 360 and 768 px. Rerun unchanged, all equipment tests passed three times at every width (108 passed). The full suite was not repeated. It is deferred to the integration with v0.8.0 |
| Equipment and monitoring browser tests, after the test correction | 143 passed, zero failed. Each test ran twice at each of the five widths |
| Monitoring browser tests, after the last test correction | 73 passed, zero failed. Each test ran twice at each of the five widths |
| Trial merge with v0.8.0 (`371d273`) in a separate folder | Backend, frontend and browser test code build without warnings after the code conflicts are resolved. No tests ran on the merged code |
| `--setup-sensors` as a command | First run added 8 sensors. The second added none and found 8. A missing file and a missing database exit with code 1 |
| Migration of a populated v0.7.0 database copy | Applied. All rows of the ten existing tables unchanged, integrity and foreign key checks clean |
| `dotnet publish src/backend -c Release` | Passed. The output holds `sensors.json`, identical to the source. The published program added 8 sensors from its own folder, then found all 8 when started from another folder |
| Encoding | All changed files are valid UTF-8. The database stores `°C` as `C2B0 43`, the API sends UTF-8, and the monitoring page (390 and 1280 px) and the equipment page show it correctly, also beside Arabic names |
| Sample thresholds against the review database | Each asset tag is the machine that the [sample list](../config/README.md#sample-thresholds) names |
| CD02 and ERD exports | Text, geometry and connections match the sources. Both were inspected |
| Main queries on 1,000,000 readings, run directly in SQLite | List and alert pages under 1 ms, totals 21 ms, filtered counts up to 217 ms |

| Type | New tests | Covers |
|---|---|---|
| Unit | 7 cases in [MonitoringTests](../tests/Mms.Api.Tests/MonitoringTests.cs) | Threshold below, equal and above, invalid sensors and readings, range of generated values |
| Component | 3 cases in MonitoringTests | Role check inside the service, without the controller |
| Integration | 29 cases in MonitoringTests | Setup, worker, scheduler, database rules, API access, upgrade and downgrade |
| System | 7 in [monitoring.spec](../tests/browser/specs/monitoring.spec.ts) at five widths, with new cases in the navigation, search, accessibility and keyboard tests | Both roles, equipment page, technician limits, new readings from the running simulation, the time of the last load, failures |

### v0.9.0 NFR-04

**Passed.** The published build, reached through the HTTPS proxy, with exactly 50 equipment records and 200 requests. Four supervisors and one technician used five separate Chrome sessions. Each user made 20 calls per endpoint, and all five calls overlapped in every batch. Times include JSON parsing.

The database also held 345,600 readings, about 30 days, and the worker added readings every second instead of every minute. For the monitoring calls, which are not part of NFR-04, an administrator replaced the technician.

| GET, 50 records per page | Samples | Within 3 s | p50 | p95 | Maximum |
|---|---:|---:|---:|---:|---:|
| /api/equipment | 100 | 100% | 12.6 ms | 17.1 ms | 48.6 ms |
| /api/requests | 100 | 100% | 11.8 ms | 18.3 ms | 70.4 ms |
| **NFR-04 combined** | 200 | 100% | 11.9 ms | 18.3 ms | 70.4 ms |
| /api/monitoring | 100 | 100% | 45.8 ms | 60.9 ms | 74.5 ms |
| /api/monitoring, alerts only | 100 | 100% | 66.5 ms | 73.1 ms | 85.0 ms |
| /api/monitoring, with a search | 100 | 100% | 80.6 ms | 88.2 ms | 93.0 ms |
| /api/monitoring/summary | 100 | 100% | 32.9 ms | 39.0 ms | 42.0 ms |
| /api/monitoring/equipment/1 | 100 | 100% | 10.0 ms | 11.9 ms | 40.5 ms |

### v0.9.0 latest reading performance

Measured again after the [final refinements](refactoring_log.md#v090-final-refinements), with the published build, five users at once and 100 samples per row. The computer was under other load, so the unchanged equipment list serves as the comparison. It took 12.6 ms (p50) in the NFR-04 run above.

| GET | Readings stored | p50 | p95 | Maximum |
|---|---:|---:|---:|---:|
| /api/equipment, for comparison | 345,600 | 58.8 ms | 102.3 ms | 238.4 ms |
| /api/monitoring/equipment/1 | 345,600 | 66.5 ms | 126.5 ms | 270.1 ms |
| /api/equipment, for comparison | 1,000,000 | 63.6 ms | 77.5 ms | 137.9 ms |
| /api/monitoring/equipment/1 | 1,000,000 | 56.5 ms | 64.9 ms | 72.1 ms |
| /api/monitoring/equipment/10, a sensor without readings | 1,000,000 | 372.4 ms | 468.8 ms | 514.6 ms |

For a sensor that is still reporting, the time does not grow with the number of readings. NFR-04 itself was not repeated, because its two lists did not change.

### v0.9.0 failures and corrections

- A test for the review finding on shutdown failed first. Stopping MMS while the worker waited for a locked database ended the scheduler with an error. [Fixed](refactoring_log.md#v090-simulated-iot-monitoring).
- A test showed that a downgrade would have deleted the sensor data. The migration now refuses.
- Two tests of the pending migration list expected v0.7.0 as the last migration. They now include `AddMonitoring`.
- **Final independent review.** A second reviewer worked on a copy, injected faults and changed the code on purpose to see whether tests fail. No High or Medium finding. Reading and alert stayed together in every fault before, during and after the commit. The downgrade refused with sensors and worked without them.
- The review showed that the test of simultaneous setup runs usually passed without the lock it should prove, and that no test checked that a setup error names its entry. Two new tests cover this. Both fail when that code is removed. The first version of the second test failed because of wrong sample data in the test.
- The test for a clock that moves back failed before the correction and passes after it. The first correction gave the right reading but read the whole history of the sensor: 94.5 ms (p50) with 345,600 readings and 218.6 ms with 1,000,000. The final query stops at the newest one.
- **Test weakness, corrected.** `status totals filter the list` in [equipment.spec](../tests/browser/specs/equipment.spec.ts) read the total once, right after the click. If the totals were still loading, it read an empty text as 0 and then waited for the list to show 0. A delayed answer reproduced this, and the page then showed the correct 7. The computer was under other load during the run. The test is older than v0.9.0. It now waits until the total is a number. All original assertions remain, without added delays, retries, skips or longer timeouts.

### v0.9.0 limits

- One browser and one computer. The simulation was not left running for days.
- The review script adds a day of sample readings directly to its database, because no API accepts readings. The worker, alert and setup rules are proven by the API tests and by one browser test of the running simulation.
- A new sensor without any reading makes its equipment page slower until the next cycle, because the search for its latest reading finds nothing. With 1,000,000 readings and five users at once, the p95 was 469 ms. The student accepted this. A sensor that stopped reporting long ago would cost the same, but no page or command can deactivate one.
- A threshold of only a few thousandths may never cause a simulated alert, because values are rounded to three decimals. The sample list has none.
- Start the published program from its own folder. From another folder it does not read `appsettings.json`. The monitoring defaults still apply.
- An older limit, also from the review: with no sensors, a downgrade below v0.7.0 deletes spare parts and their usage without a warning.
- Monitoring times grow with the number of readings, because the counts read them all and nothing is deleted. The largest tested amount is 1,000,000 readings, about 87 days.
- The published build ran on the development computer with its development certificate. No server deployment was tested, and the frontend came from the Vite development server.

### v0.9.0 student manual testing

Pending. Start with the [review script](../tests/README.md#review-the-interface).

- [ ] MT-57 As a supervisor, open Sensor monitoring and select Alerts. Open one. It names the equipment, reading, threshold and time.
- [ ] MT-58 Wait 15 seconds and select Refresh. The total grows.
- [ ] MT-59 Open equipment EQP-000001. The Sensors panel shows both sensors, and View readings lists only that machine.
- [ ] MT-60 As an administrator, repeat MT-57.
- [ ] MT-61 As a technician, check that the menu has no Sensor monitoring and the equipment page has no Sensors panel.
- [ ] MT-62 Follow the README to set up sensors on a development database. Run the command twice. The second run adds nothing.
- [ ] MT-63 Repeat MT-57 and MT-59 at 390 px width.

## v0.8.0 and v0.9.0 integration

Run on 31 December 2026 on Windows with Chrome, on `feature/iot-monitoring` at `b813413` with `371d273` merged and not committed. Every database was isolated. The active development database was not opened.

| Check | Result |
|---|---|
| Backend and frontend builds, `npm run check` in `tests/browser` | Passed, no warnings |
| `dotnet test MMS.slnx` on SQLite | 239 passed, zero failed: 227 from v0.9.0, 11 from v0.8.0 and 1 new. Five cases were [added later](#integration-findings-and-corrections) |
| `dotnet ef migrations has-pending-model-changes` | No changes. v0.8.0 has no migration |
| Full browser suite at five widths, on a new database | 592 passed, zero failed, 4 skipped as before, in 12.3 minutes. Final run, after the corrections below |
| Upgrade of populated copies from v0.4.0 (activity log), v0.5.0 and v0.7.0 | Applied. No row of an existing table changed, integrity and foreign key checks clean |
| Reports, dashboard and history of the three upgraded copies | All 60 figures equal a separate calculation made directly from the database: response times, downtime, parts and other costs, totals and history rows |
| `dotnet publish src/backend -c Release` | Passed. `sensors.json` is identical to the source. The published program served the upgraded copies and the NFR-04 run |

**NFR-04 passed.** The published integrated build, with the same [workload](#v090-simulated-iot-monitoring-and-alerts) as v0.9.0: 50 equipment records, 200 requests, five users at once, 345,816 stored readings and readings added every second. No other test ran at the same time.

| GET | Samples | Within 3 s | p50 | p95 | Maximum |
|---|---:|---:|---:|---:|---:|
| /api/equipment | 100 | 100% | 61.8 ms | 75.7 ms | 165.5 ms |
| /api/requests | 100 | 100% | 70.0 ms | 178.0 ms | 252.2 ms |
| **NFR-04 combined** | 200 | 100% | 65.5 ms | 165.5 ms | 252.2 ms |
| /api/dashboard | 100 | 100% | 57.3 ms | 78.0 ms | 391.2 ms |
| /api/reports | 100 | 100% | 49.3 ms | 92.4 ms | 252.9 ms |
| /api/equipment/1/history | 100 | 100% | 49.1 ms | 91.8 ms | 136.4 ms |
| /api/monitoring, slowest of its three variants | 100 | 100% | 321.2 ms | 352.8 ms | 375.0 ms |

These times are higher than the 18.3 ms (combined p95) recorded for v0.9.0, because the computer was slower this time. Two alternating runs of the merged build and the unmerged v0.9.0 commit gave a combined p95 of 85.0 and 85.4 ms after the merge, and 88.0 and 97.1 ms before it. The monitoring calls showed no consistent difference either. This database held no completed work, so the times of reports and history show the fixed cost only. The independent review measured 10,000 completed orders without the proxy: about 250 ms for reports and 22 ms for the history.

### Integration findings and corrections

- FR-18, UC14 and SD07 require sensor alerts on the dashboard. v0.8.0 left them out until v0.9.0 created them. The dashboard now shows the five newest, with a link to the alert list. One API test and one browser test cover this.
- Both increments used MT-49 to MT-55. v0.8.0 keeps its numbers, because it was merged first. The v0.9.0 tests are now MT-57 to MT-63.
- The first full browser run had 590 passed, **2 failed** and 4 skipped. A link on the dashboard and one on the schedule list were not in view when the keyboard test checked them. Chrome scrolls smoothly to a focused link, which took 73 to 79 ms in six measurements, but the test checked once after 70 ms. The test now waits until the link is in view, for at most one second. The keyboard tests then passed with three repeats (171 passed), and a link kept out of view on purpose still failed. The unexplained failure in the [v0.8.0 record](#v080-checks-before-handover) has the same symptom.
- An independent review found no defect in the product code. One sentence in [security](security.md) was incomplete and is corrected: administrators also see the task text of due schedules. The new alert test did not notice alerts ordered by time instead of reading. It now does, and it fails with that change.
- The review found gaps in the v0.8.0 tests. The code was correct. At the student's request, three tests with five cases now close them. After this change only ReportingTests was run again (17 passed, zero failed), because no product code changed. The full suite was not repeated. Each fault below, added on purpose in a copy, failed only its own test:
  - `TheServiceChecksTheRoleItself`: the role check inside ReportingService was removed.
  - `CompletedWorkIsOrderedByCompletionTime`: the history was ordered by number, and recent work on the dashboard oldest first.
  - `TheDashboardFollowsTheLocalDayOfTheFacility`: the dashboard used the UTC day.

### Integration student manual testing

Pending.

- [ ] MT-64 As an administrator and as a supervisor, open Dashboard. Latest sensor alerts shows up to five alerts. View alerts opens the monitoring list with only alerts.
- [ ] MT-65 As a supervisor, open equipment EQP-000001. Sensors and Maintenance history are both on the page. As a technician, only Maintenance history is.
- [ ] MT-66 As a supervisor, create a work order from a schedule, then change the task of the schedule. The order, its search and the page of the technician keep the first task. The next order has the new one.
- [ ] MT-67 As a technician, open Complete work. The hint under Maintenance details asks for technical details only, without personal or confidential information.

### Scheduled task and summary wording

Run on 31 December 2026 on Windows with Chrome, after the integration checks above, with isolated databases. The active development database was not opened. The rules are in [D20](enhancement_checklist.md#v060-approved-defaults) and the [data model](data_model.md#v090-scheduled-task-migration).

| Check | Result |
|---|---|
| Backend and frontend builds, `npm run check` | Passed, no warnings |
| Full backend suite on SQLite, run in two halves | 251 passed, zero failed. 7 are new, in [ScheduledTaskTests](../tests/Mms.Api.Tests/ScheduledTaskTests.cs) |
| `dotnet ef migrations has-pending-model-changes` | No changes |
| Full browser suite at five widths, on a new database | 602 passed, zero failed, 4 skipped as before, in 7.1 minutes. Final code |
| Upgrade of four populated copies: v0.4.0 (activity log), v0.5.0, v0.7.0 and the integration | Applied. No earlier value changed, integrity and foreign key checks clean. All 80 report, dashboard and history figures equal the separate calculation |
| Saved tasks in the two copies with preventive orders | 11 of 16 proved and saved, 5 left empty in each, as a separate check of every order expected |
| `dotnet publish src/backend -c Release` | Passed. `sensors.json` is identical to the source |

**The version proof.** Only three operations write a schedule. Creation starts at version 1, a real edit adds 1, and creating an order adds 1 in the same transaction as the order. An unchanged save, a refused write and a failed save add nothing. No code deletes a schedule or an order. The first committed version of the schedule code already counted in this way, and v0.5.0 could not write schedules. One test runs every path.

**NFR-04 passed.** Five users at once, 50 equipment records, 200 requests and 5,000 completed preventive orders, half of them without a saved task. The build before this change and the new build ran in turn, twice each, 100 samples per call. All finished within 3 s.

| GET | p95 before | p95 after |
|---|---:|---:|
| **NFR-04 combined** | 22.5 and 27.5 ms | 23.4 and 23.3 ms |
| /api/work-orders | 17.8 and 27.9 ms | 21.2 and 22.8 ms |
| /api/work-orders, with a search | 18.9 and 22.2 ms | 19.4 and 17.0 ms |
| /api/work-orders/77 | 16.8 and 22.2 ms | 18.6 and 20.6 ms |
| /api/dashboard | 22.3 and 22.1 ms | 26.2 and 20.7 ms |
| /api/reports | 31.5 and 31.3 ms | 31.5 and 44.0 ms |

The code of the reports did not change. The other calls show no consistent difference.

**Independent review.** It found one Medium defect. The edit form of a schedule still said that existing orders show the new text. The sentence is [corrected](refactoring_log.md#v090-scheduled-task), and a browser test checks it. The reviewer found no way to break the proof, no defect in the migration, the label or the access rules, and all 15 faults added on purpose were caught.

**First run of the new browser tests.** The label test failed at all five widths, because the list was already loaded before the simulated answer was in place. The test now reloads the page. The product was correct.

**Limits.**

- A later correction of a schedule does not reach its open orders. MMS cannot cancel an order.
- An older order whose original task is unknown shows the current text, with a label. A search can find it by that text.
- The browser test of the label changes the answer of the server. An API test covers a real order without a saved task.
- MMS cannot detect personal information in the maintenance details.

## Final quality review

Run on 31 December 2026 on Windows with Chrome, on `fix/final-quality-review` at `1f37b4d` with the [corrections](refactoring_log.md#final-quality-review-after-v090), before PR #15 merged them. All checks ran in a copy with identical source and test files. Every database was new and isolated. The active development database was not opened.

| Check | Before the corrections | After |
|---|---|---|
| `dotnet build MMS.slnx -warnaserror` | Passed | Passed, no warnings |
| Full backend suite on SQLite | 251 passed | 256 passed, zero failed, run in two halves. Final run, after the fix for empty part entries |
| New and extended API tests | **4 failed** as expected: L1, L2, the date limit and an empty part entry | Passed |
| `dotnet ef migrations has-pending-model-changes` | Not run | No changes |
| Frontend build and `npm run check` in `tests/browser` | Passed | Passed |
| Nine new browser tests | **9 failed** as expected, at 1280 px | Passed at five widths |
| Full browser suite at five widths | Not run. The last run had [602 passed](#scheduled-task-and-summary-wording) | 647 passed, zero failed, 4 skipped as before, in 4.9 minutes. An earlier full run, before the last two fixes and the independent review, had 632 passed |
| `dotnet publish src/backend -c Release` | Not run | Passed. `sensors.json` is identical to the source |

| Finding | Type | Test |
|---|---|---|
| H1 | System | [spare-parts.spec](../tests/browser/specs/spare-parts.spec.ts): a quantity above the stock is not sent, changed stock keeps all entries and sends nothing again, the server refuses when the form shows too much stock, a failed load can be repeated |
| M1 | System | spare-parts.spec: a competing edit is compared, an unedited quantity follows the saved one, an unchanged save says so, a slow save does not move the user |
| L1 | Integration | [WorkOrderTests](../tests/Mms.Api.Tests/WorkOrderTests.cs): a used part with an unknown field is refused |
| L2 | Component | WorkOrderTests, `TheServiceKeepsSinglePartsAndTheirPriceFromTechnicians`: the service without the controller, for three roles |
| Quantity | System | spare-parts.spec: unfinished and invalid entries are refused and kept as typed, an entered part that is missing from the list is not left out. [work-orders.spec](../tests/browser/specs/work-orders.spec.ts): a quantity survives an expired session |
| Quantity | Integration | WorkOrderTests: the API refuses missing, text, decimal, zero and negative quantities. It already did so before |
| Empty part entry | Integration | WorkOrderTests, `ANullPartIsRefusedWithoutAChange`: alone, before and after a valid part. Stock, order and records stay unchanged |
| Date limit | Unit and integration | [ScheduleTests](../tests/Mms.Api.Tests/ScheduleTests.cs): the stored date may stay, a new one past the limit is refused, also in the domain model |
| Date limit | System | [schedules.spec](../tests/browser/specs/schedules.spec.ts): edit and deactivate with the stored date, a new date is refused |

**NFR-04 passed.** The published build, before the fix for empty part entries, through the HTTPS proxy, with 50 equipment records, 200 requests and five users in separate Chrome sessions. All 40 batches of five calls overlapped, and no other test ran at the same time. The database held almost no sensor readings, unlike the v0.9.0 runs.

| GET, 50 records per page | Samples | Within 3 s | p50 | p95 | Maximum |
|---|---:|---:|---:|---:|---:|
| /api/equipment | 100 | 100% | 12.3 ms | 15.2 ms | 17.3 ms |
| /api/requests | 100 | 100% | 13.0 ms | 14.4 ms | 19.7 ms |
| **NFR-04 combined** | 200 | 100% | 12.8 ms | 15.2 ms | 19.7 ms |

**Independent review.** It found no Critical, High or Medium defect. Its six Low findings are [corrected](refactoring_log.md#final-quality-review-after-v090). Of 12 faults added on purpose to the backend, 10 were caught and one was harmless. The remaining one, the order of the version and date checks, is caught since the correction.

**Correction during the work.** In the first version of the H1 fix the reason was above the visible part of the page, at 390 and 1280 px. A new assertion failed at both widths and passes since the form returns to the top.

### Final quality review limits

- One browser and one computer.
- The independent reviewer did not run browser tests. The corrections after the review were not reviewed again.
- The browser suite, publish and NFR-04 ran before the fix for empty part entries. They were not repeated, because that fix adds one check to the server and the interface never sends such an entry.

### Final quality review student manual testing

Pending.

- [ ] MT-68 As a technician, open Complete work and enter more than the available quantity of a part. The part shows how many are available and nothing is saved.
- [ ] MT-69 Open Complete work and enter a quantity. As an administrator, change the stock of that part. Complete the work. The form gives the reason, shows the new stock and keeps every entry. Complete it again.
- [ ] MT-70 As an administrator, open the same spare part in two tabs and save the first. Save a new description in the second. Compare the values and keep the draft. The saved quantity stays.
- [ ] MT-71 As a technician, open Complete work, type `2-` as a quantity and select Complete work. The part shows an error, the entry stays and nothing is saved.
- [ ] MT-72 As a supervisor, add a schedule due on 31 December 2100 and create its work order. Edit the schedule without changing its date. It is saved. Enter a later date. It is refused.

## Interface polish for v1.0.0

Run on 31 December 2026 on Windows with Chrome, on `dev` at `f0d078c`, tagged `v0.9.0`, with the [interface polish](refactoring_log.md#interface-polish-for-v100) not yet committed. PR #16 later merged it at `f27aa9e`, tagged `v0.9.1`. All checks ran in a copy with identical source and test files. Every database was new and isolated. The active development database was not opened.

| Check | Result |
|---|---|
| `dotnet build MMS.slnx -warnaserror` | Passed, no warnings |
| Full backend suite on SQLite | 256 passed, zero failed, run in two halves. No backend file changed |
| Frontend build and `npm run check` in `tests/browser` | Passed |
| Two new browser tests on the version that was reviewed | **2 failed** as expected |
| Full browser suite at five widths, final code | 653 passed, zero failed, 8 skipped, in 5.2 minutes. Two tests cover every width themselves and run once, so each is skipped at four widths. An earlier full run, before the review corrections and the new tests, had 647 passed |
| Visual check | Every page of the three roles at 390, 768, 1280 and 1920 px, before and after. Also dialogs, loading, empty and error states, very small and very large totals, print and forced colors |

The new tests are system tests in [reporting.spec](../tests/browser/specs/reporting.spec.ts). One shows a single machine and a share of 1 in 1,000 in the charts. The other checks every label of the board at 53 widths from 360 to 1,920 px. No existing test changed.

**NFR-04 passed.** The published build through the HTTPS proxy, with the same workload as the [final quality review](#final-quality-review). All 40 batches of five calls overlapped, and no other test ran at the same time.

| GET, 50 records per page | Samples | Within 3 s | p50 | p95 | Maximum |
|---|---:|---:|---:|---:|---:|
| /api/equipment | 100 | 100% | 12.5 ms | 16.8 ms | 18.5 ms |
| /api/requests | 100 | 100% | 13.6 ms | 15.6 ms | 20.0 ms |
| **NFR-04 combined** | 200 | 100% | 13.2 ms | 16.8 ms | 20.0 ms |

**Frontend performance.** Production builds of `v0.9.0` and of the polish against the same API and data, in alternating order, with the processor slowed four times. Medians of 8 loads of the dashboard and 5 of each list.

| Measure | v0.9.0 | Polish |
|---|---:|---:|
| CSS, compressed | 11.34 kB | 13.20 kB |
| JavaScript, compressed | 105.57 kB | 107.27 kB |
| Dashboard, largest paint | 528 ms | 624 ms |
| Maintenance requests, largest paint | 568 ms | 568 ms |
| Sensor monitoring, largest paint | 528 ms | 552 ms |
| Layout shift on these pages, highest | 0.0007 | 0.0008 |
| Frames later than 34 ms after loading | 0 | 0 |

The dashboard needs about 80 to 100 ms longer on the slowed processor, which is about 20 to 25 ms at normal speed. Tests without single parts show that this is the drawing of the board and its opening motion. The additional `reports` request does not delay it.

**Independent review.** It found no High, five Medium and six Low issues, all [corrected](refactoring_log.md#interface-polish-for-v100). It measured at least 4.79:1 for text on the board and 3.10:1 for its status marks.

### Student visual corrections

The student reviewed the result on 31 December 2026, approved the dashboard and the visual direction and requested [two corrections](refactoring_log.md#student-visual-corrections). These checks ran on the corrected code. Two copies used other ports, because a review instance of the student was open.

| Check | Result |
|---|---|
| Two new browser tests before the corrections | **2 failed** as expected. The sensor test found uneven parts at all 53 widths |
| Full browser suite at five widths, in two parallel halves | 659 passed, zero failed, 12 skipped by design: three tests cover every width themselves and run once. The second half first had [one failure](#student-visual-corrections-failure) and passed completely when repeated |
| `dotnet build MMS.slnx -warnaserror` and full backend suite | Passed, no warnings. 256 passed, zero failed. No backend file changed |
| Frontend build and `npm run check` in `tests/browser` | Passed. CSS 13.25 kB and JavaScript 107.30 kB, compressed |
| Visual check | Sensors with short, long, exceeded and missing values at 360, 390, 768, 1024, 1280 and 1920 px. The empty inventory at 1280 px |

Both tests are system tests. [monitoring.spec](../tests/browser/specs/monitoring.spec.ts) compares the position of status, bar, threshold and time between four simulated sensors, from 360 to 1,920 px. [spare-parts.spec](../tests/browser/specs/spare-parts.spec.ts) checks that an empty inventory has one link to register a part for administrators and none for supervisors. NFR-04 and the loading times were not measured again, because no list, request or API changed.

#### Student visual corrections failure

`Refresh shows the time of the last successful load only` failed once at 1920 px. The page showed a time one second later than expected after a filter. It shows the older load time of the list and the totals. If the totals arrive in a later second than the list, a filter moves the time to that of the totals. With delayed totals, the same failure appears on the unchanged page of `v0.9.0`. So it is an older timing weakness of the test, not an effect of the corrections. The [release check](#release-readiness-check) corrected it.

Before that, the second half did not start, because the test copy lacked files of Vite. The copy was repaired.

### Usability corrections

After the [manual acceptance](#student-manual-acceptance) the student requested [three corrections](refactoring_log.md#usability-corrections): UI-03 back navigation, UI-04 quick actions and UI-05 review status. The checks ran on 31 December 2026 in two copies with the final code and new databases.

| Check | Result |
|---|---|
| Nine new browser tests before the corrections, at 1280 px | **9 failed** as expected |
| Full browser suite at five widths, in two parallel halves | 712 passed, **1 failed**, 16 skipped by design: four tests cover every width themselves and run once. The sign-in steps ran in both halves |
| Repeat of the file with the failure | 39 passed, 4 skipped by design |
| `dotnet build MMS.slnx -warnaserror` and full backend suite | Passed, no warnings. 256 passed, zero failed. No backend file changed |
| Frontend build and `npm run check` in `tests/browser` | Passed. CSS 13.27 kB and JavaScript 107.67 kB, compressed |
| Visual check | Work orders, schedules and the dashboard between 360 and 1920 px, also at 1160 and 1200 px. Examples of detail and form pages |

The failure is `Refresh shows the time of the last successful load only`, at 390 px. It is the [known timing weakness](#student-visual-corrections-failure): the page showed one second more than expected. The [release check](#release-readiness-check) corrected it.

All 11 new tests are system tests. No existing test changed.

| ID | Evidence |
|---|---|
| UI-03 | [navigation.spec](../tests/browser/specs/navigation.spec.ts): one link back on 21 detail and nested pages of the three roles, used with the keyboard. It keeps the filters and page size of a list and asks before unsaved changes are lost. Missing records and the loading facility page show no needless link |
| UI-04 | [work-orders.spec](../tests/browser/specs/work-orders.spec.ts): start from the list with cancel, a lost request, success, an order started elsewhere and an order that was reassigned. Supervisors have no start action. Actions and asset tags fit at 52 widths. [schedules.spec](../tests/browser/specs/schedules.spec.ts): work order from the list, not for an inactive schedule |
| UI-05 | work-orders.spec: completed and reviewed orders in the list, filter, totals and details of both roles, and on the dashboard |

Two faults in the new tests and two layout faults were found and corrected before the full run. The layout faults were a squeezed Equipment column at about 1180 px and actions wider than their column. NFR-04 was not measured again, because no API or list request changed. After a quick action, the list and its totals load once more.

### Interface polish limits

- One browser and one computer. No screen reader, Firefox, Safari or real touch device was used.
- The corrections after the review, including UI-01 to UI-05, were tested, and reviewed independently only in the [release check](#release-readiness-check).
- A link back opens the list or record above the page, not always the page visited before. Back in the browser does that.
- The maintenance history of equipment and the recently completed work on the dashboard do not show whether a work order was reviewed. The API does not return it there.
- Every visit of the dashboard now also reads `/api/reports`, which calculates its totals from all completed orders and decisions. This is fast for one facility, but its time grows with the history.
- For administrators, the lists below the downtime ranking can still move once by up to 126 px while it loads. They are below the visible part at 1280 by 800 px.
- Under the pointer, the green and red marks in a window of the board fall to 2.96:1 and 2.45:1. The label beside them names the status.

### Interface polish student manual testing

MT-73 to MT-77 are pending, with [partial coverage](#mapping-to-the-numbered-manual-tests) of three. MT-78 to MT-81 [passed](#acceptance-of-the-usability-corrections).

- [ ] MT-73 As an administrator, open the dashboard on a desktop and on a phone. The totals match the lists. Only the equipment totals open a list.
- [ ] MT-74 As a supervisor, point at a total on the board. Its part of the chart stands out. Select Pending. The filtered requests open.
- [ ] MT-75 Use the main pages of each role with the keyboard only. The focus is always visible. Turn on reduced motion in the system. The charts appear without motion.
- [ ] MT-76 Compare the bars in Reports and Sensor monitoring with their figures. The threshold line and the status agree.
- [ ] MT-77 Look at the main pages of the three roles on a desktop, a tablet and a phone, and accept or refuse the design.
- [x] MT-78 Open a filtered list, then a record, then its edit form. Change a field and select the link back. MMS asks first. Go back twice. The list has its filter.
- [x] MT-79 As a technician, start an assigned work order from the list, then select Complete in its row. The form opens.
- [x] MT-80 As a supervisor, create a work order for a schedule from the list.
- [x] MT-81 As a supervisor, compare a completed and a reviewed work order in the list and in their details. The difference is clear.

## Student manual acceptance

Abdallah Abujamous completed 30 grouped manual checks on 31 December 2026 in the isolated QA environment, before UI-03, UI-04 and UI-05 were corrected. The student reported all 30 as passed. The exact build, the screen widths and screenshots were not reported.

| No. | Role | Reported check, passed |
|---:|---|---|
| 1 | Administrator | Sign in, role and authorized pages |
| 2 | Administrator | Users: required fields, create a technician, edit, deactivate and reactivate |
| 3 | Administrator | Equipment: register QA Water Pump, automatic asset tag, details, edit and search |
| 4 | Administrator | Spare parts: register QA Bearing with quantity 10 at 15 JOD, edit its description, negative quantity rejected |
| 5 | Administrator | Facility: view, edit, save and reload |
| 6 | Administrator | Activity log shows the performed operations |
| 7 | Administrator | Temperature and Vibration sensors line up, also on other screen sizes (UI-01) |
| 8 | Technician | Authorized navigation, equipment is read-only |
| 9 | Technician | Request: required fields, submit for QA Water Pump |
| 10 | Technician | Request details: equipment, description, date, Pending, no decision actions |
| 11 | Supervisor | Pages of the role, administrator-only restrictions |
| 12 | Supervisor | Approve the QA Water Pump request |
| 13 | Supervisor | Create and assign its work order, links and Assigned status |
| 14 | Supervisor | Reject another request, reason required, then reopen it with a reason |
| 15 | Technician | Find the assigned work order |
| 16 | Technician | Start it, In progress and start time |
| 17 | Technician | Completion: required fields, quantity 11 rejected with 10 available |
| 18 | Technician | Complete it with two QA Bearing parts, details, cost and downtime |
| 19 | Technician | Completed details, no second completion and no improper edit |
| 20 | Supervisor | Inspect work, parts, cost and timing, then mark as reviewed |
| 21 | Supervisor | Schedule for QA Water Pump every 30 days |
| 22 | Supervisor | Preventive order created and assigned, next due date moves on |
| 23 | Supervisor | Schedule description edited, the existing order keeps its task |
| 24 | Not reported | QA Bearing stock went from 10 to 8, price still 15 JOD |
| 25 | Not reported | Corrective work in the maintenance history of QA Water Pump |
| 26 | Not reported | Reports: repair cost, downtime, response time, 30 JOD for the two parts |
| 27 | Not reported | Sensor values, units, thresholds, times and states |
| 28 | Not reported | Alerts agree with the thresholds |
| 29 | Not reported | Dashboard counts and charts agree with the data |
| 30 | Not reported | Key pages, navigation and responsive presentation |

### Mapping to the numbered manual tests

A numbered test counts as passed only if the report covers all of its steps and results. None of MT-01 to MT-77 meets this rule yet, so their boxes stay open. An open box does not mean that a test failed.

| Result | Count | Tests |
|---|---:|---|
| Passed in full | 0 | None |
| Partly covered | 25 | In the table below |
| Not covered by the report | 52 | All others from MT-01 to MT-77 |
| Not part of this report | 4 | MT-78 to MT-81, [passed later](#acceptance-of-the-usability-corrections) |

| Test | Checks | Still to confirm |
|---|---|---|
| MT-01 | 5 | Exactly the five listed fields appear |
| MT-03 | 2 | Phone and specialization are saved. No employee ID or job title |
| MT-06 | 8, 11 | Users and Facility are refused for the technician and for the supervisor |
| MT-13 | 12 | History with decision, name, time and response time |
| MT-14 | 14 | Reopen an approved request. Blank reopening reason refused, review cycle 2, first decision kept |
| MT-16 | 10 | Read the history after the decisions. No actions there |
| MT-18 | 2, 3, 5, 6 | All three changes appear with your name |
| MT-20 | 11 | `#activity` is refused for the supervisor and for the technician |
| MT-23 | 1, 8, 11 | Starting page of each role. Sign out from the sidebar and from the profile menu |
| MT-33 | 13 | The request can no longer be reopened |
| MT-34 | 16, 18, 19 | The displayed downtime equals the entered interval |
| MT-36 | 20 | No further action after the review |
| MT-42 | 22 | The dialog names both dates. The schedule links to the order |
| MT-47 | 1, 8 | Preventive maintenance is missing from both menus |
| MT-49 | 1, 8, 11 | Starting pages. No Dashboard or Reports for the technician |
| MT-52 | 18, 25 | A shutdown of two hours. The history shows the same downtime and cost |
| MT-57, MT-60 | 27, 28 | Open one alert, once as a supervisor and once as an administrator |
| MT-59 | 7 | Equipment EQP-000001. View readings lists only that machine |
| MT-61 | 8 | No Sensor monitoring in the menu and no Sensors panel |
| MT-66 | 23 | Search and technician page keep the first task. The next order has the new one |
| MT-68 | 17, 18, 24 | The message names the available quantity |
| MT-73 | 29 | Desktop and phone. Only the equipment totals open a list for an administrator |
| MT-76 | 27, 28 | Bars in Reports and Sensor monitoring agree with their figures |
| MT-77 | 30 | Main pages of all three roles on a desktop, a tablet and a phone |

Checks 4, 9, 15, 21 and 26 match no result of a numbered test. They remain valid evidence of the workflow.

### Acceptance of the usability corrections

Abdallah Abujamous checked UI-03, UI-04 and UI-05 on 31 December 2026 in Chrome with an isolated QA database. The window width was not reported.

| Test | Correction | Result |
|---|---|---|
| MT-78 | UI-03 back navigation | Passed |
| MT-79 | UI-04 start and complete from the list | Passed |
| MT-80 | UI-04 work order from the schedule list | Passed |
| MT-81 | UI-05 awaiting review and reviewed | Passed |

The student reported no further issue and approved the final interface changes. MT-77 stays open, because the desktop, tablet and phone views were not reported.

## Release readiness check

Run on 31 December 2026 on one Windows computer with Chrome. The code is v0.9.1 at `f27aa9e` from fresh clones, with one corrected browser test. Every database was new and isolated. The active development database was not opened.

| Check | Result |
|---|---|
| [First-time setup](../README.md#first-time-setup) without the certificate steps | Passed in a fresh clone. The existing certificate was used |
| `dotnet build MMS.slnx -warnaserror`, frontend build and `npm run check` in `tests/browser` | Passed, no warnings |
| Full backend suite on SQLite, in two parallel halves | 256 passed, zero failed |
| Full browser suite at five widths, in two parallel halves | 713 passed, zero failed, 16 skipped by design: four tests cover every width themselves and run once. The sign-in steps ran in both halves |
| [Quick Start](../README.md#quick-start) on the default ports | Page and health check returned 200. All three roles signed in. Users refused the supervisor and technician, and the dashboard refused the technician, each with 403 |
| EF model against the last migration | No pending change |
| Known vulnerabilities, NuGet and both npm lockfiles | None reported |
| Diagrams | All 20 exports match their sources in text. Three were [corrected](refactoring_log.md#release-readiness-corrections) and exported again. All 13 tables and their columns match the ERD |
| Matrix | Every FR, NFR, BR and main use case has an entry |
| Repository | No credential, database, key, log or build output in the tracked files. No such file name in the Git history |
| Trial merge of `main` and `dev` in a separate clone | One conflict, `README.md`. With the version of `dev`, the result equals `dev` |

**NFR-04 passed**, with the workload of the [final quality review](#final-quality-review) and no other test at the same time. All 40 batches of five calls overlapped.

| GET, 50 records per page | Samples | Within 3 s | p50 | p95 | Maximum |
|---|---:|---:|---:|---:|---:|
| /api/equipment | 100 | 100% | 17.2 ms | 24.8 ms | 26.3 ms |
| /api/requests | 100 | 100% | 17.4 ms | 22.2 ms | 22.9 ms |
| **NFR-04 combined** | 200 | 100% | 17.3 ms | 22.5 ms | 26.3 ms |

**Intermittent refresh time test.** The fault was in the test, not in MMS. The test now sets the browser clock and keeps every assertion.

| Version of the test, four runs at each of five widths | Result |
|---|---|
| Before, with totals delayed by 1.2 seconds | **20 of 20 failed** |
| Corrected, with the same delay | 20 of 20 passed |
| Corrected, without a delay | 20 of 20 passed |
| Corrected, on a page changed on purpose to show the newer time, one run at each width | **5 of 5 failed** as expected |

### Open points for v1.0.0

The independent AI review of the interface changes from v0.9.0 to v0.9.1 only read the code. It found no weakened test and nothing that blocks the release. The findings do not affect saved data. They are not corrected, because this check changes no application behavior.

| Severity | Finding |
|---|---|
| Medium | If the connection fails during an action in a list, the message and Retry refresh appear at the top of the page. A user who scrolled down may not see them |
| Low | After an action in a list, the list can take the focus while the user already types in the search field |
| Low | The edit address of a missing equipment, spare part or user offers a link back to its details, which are also missing |
| Low | Just above 860 px, the title column of the technician's work order list is narrow. Calculated from the CSS, not checked in the browser |

- Student code review is not recorded for v0.6.0 to v0.9.1.
- The team has not confirmed who used the [Git author](../README.md#6-contributions) `ASUS`.
- 77 of the 81 [numbered manual tests](#mapping-to-the-numbered-manual-tests) are open. 25 of them are partly covered.
- Not tested: Firefox, Safari, screen readers, real touch devices and a clean computer.

## Developer setup check

Run on 30 December 2026 on one Windows computer with the certificate folder set up as in the [README](../README.md#first-time-setup).

- The access lists of the certificate folder, `localhost.pem` and `localhost.key` name only the current Windows account.
- The review script started MMS over HTTPS with that certificate. The health check returned 200 with certificate validation on.
- All three review accounts signed in with the password read from the printed path.

Not covered: a clean computer, and administrators, who can override access lists.
