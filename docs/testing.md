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

## v0.2.0 final correction and prompt compliance

The [student-approved correction](../prompts/v0.2.0-authentication-review.md) extends BR-02. The same Windows environment produced 27 baseline passes. Both new protection cases initially returned 204 instead of 409. After the correction, `dotnet test MMS.slnx --no-build` passed **33 of 33** with zero skipped. The seven new cases replace one permissive case. `dotnet build MMS.slnx --no-restore` passed with zero warnings and errors. `npm.cmd --prefix src/frontend run build` passed. `dotnet ef migrations has-pending-model-changes --project src/backend --no-build` reported no changes.

The [account tests](../tests/Mms.Api.Tests/AccountTests.cs) check rejected and permitted deactivation and demotion, including an inactive former administrator. The three competing request pairs cover two deactivations, two demotions and one of each. Each returned one 204 and one 409. A fresh list showed exactly one active Administrator. The losing session remained usable. The injected failure test now adds a second administrator to reach the database trigger.

Playwright and local Chrome rechecked the affected flows over HTTPS at 360 × 850 and 1280 × 850. Keyboard actions triggered both conflicts and the specific alert. Cancel returned to the list, the duplicate-email alert remained distinct, and sign-out worked. No horizontal overflow or unexpected console errors appeared. The first script tried to activate Add user while the list was reloading. Waiting for the enabled button resolved the timeout. The earlier full role and health checks remain applicable.

### Original prompt compliance matrix

Each row covers the named items from the [original task](../prompts/v0.2.0-authentication-user-management.md). PASS denotes implementation or documented evidence. PARTIAL identifies a limit on verification. The earlier independent review covers the original increment. This correction received a focused diff and regression review.

| Prompt item | Result | Evidence |
|---|---|---|
| Branch, released foundation and design baseline | PASS | feature/authentication-user-management at e12993e, design 66baca2 with approved BR-02 amendment |
| Preparation, AGENTS, requirements, ERD, class diagrams, SD01, existing code | PASS | [AI record](ai_development_log.md) and [matrix](traceability_matrix.md) |
| FR-01, FR-02, NFR-01–03, BR-02 and applicable cross-cutting checks | PASS | UC01, UC02, UC05, transaction, usability, validation, maintenance and setup evidence |
| Skill discovery, four requested skills, systematic debugging | PASS | Initial skill record and test-host, validation and browser failure corrections |
| Baseline before edits, focused review | PASS | 11 initial and 27 correction baseline passes. Reused prior evidence |
| User persistence, EF migration, approved schema | PASS | AddUsers, six columns, unique index, checks and repeat upgrade. No Identity or session tables |
| Administrator bootstrap and local configuration | PASS | [Setup](../README.md), first creation and repeat rejection with generated credentials |
| Login, logout, current user | PASS | AuthController, AuthService and HTTP tests |
| Administrator creation, update, assignment and deactivation | PASS | UsersController and AdministrationService, UC05 success and conflict tests |
| Three roles and normalized unique emails | PASS | AllowedValues, normalized unique index and competing creates |
| Password hashing | PASS | PasswordHasher, salt and stored hash verification |
| Cookie authentication, server-side validation, expiration, revocation and replay | PASS | Live session and active account checks, 30-minute clock, replay after logout and deactivation |
| Immediate role and account enforcement | PASS | Role, password and active-state tests, write-time actor recheck |
| Authorization, validation, safe errors, CSRF and throttling | PASS | 401, 403, 400, 409, 429 and sanitized failure tests, both limits and capacity |
| React, TypeScript, Bootstrap 5, responsive UI | PASS | Production build and two Chrome widths |
| Login, authenticated layout, sidebar and role navigation | PASS | App and Auth, all three roles and denied navigation |
| Administrator page, forms, deactivation and logout | PASS | Users and App, live create, edit, deactivate and sign-out scenarios |
| Loading, success, validation, unauthorized and error states | PASS | Auth, Users and Notice, browser validation, conflict, denied access and retry paths |
| Reusable components, client and authentication state | PASS | Shared, api and AuthProvider |
| Scope and placeholder exclusion | PASS | Only account, navigation and Foundation health views |
| Three tiers, SOLID, DRY, KISS, DI, separation and dependencies | PASS | Scoped services, typed DTOs, shared client and one development-only Node type dependency |
| Backend enforcement and sensitive data protection | PASS | Protected routes, safe projections, generic failure tests and file inspection |
| Foundation preservation and design approvals | PASS | All 11 original tests, health at /status, explicit BR-02 approval |
| Automated login success and failure, logout, revocation, inactive and stale sessions | PASS | AccountTests and FoundationTests |
| Automated hashing, duplicates, administrator management, unauthorized and forbidden operations, role changes | PASS | AccountTests, including both staff roles and competing administrator changes |
| Automated CSRF, constraints, migration and Foundation regression | PASS | Real middleware, SQLite and 33 passing cases |
| Browser widths, keyboard, roles, validation and connectivity | PASS | Earlier full Chrome runs and targeted conflict reruns |
| Independent code and security review, fixes and refactoring | PASS | [Review log](refactoring_log.md), five corrected findings and regression checks |
| Independent review of the final amendment | NOT VERIFIED | Reused the earlier review. The final guard was checked through tests and a focused diff |
| README, AGENTS where necessary, security, testing, traceability, AI, plan and refactoring | PASS | Updated records. Existing AGENTS guidance applies |
| CONTRIBUTING, setup, branching, modules, migrations, testing, AI, documentation, PRs, releases and shared conventions | PASS | [Team guide](../CONTRIBUTING.md) |
| Task preservation | PASS | Both prompts saved |
| Final results, skills, requirements, design, limits, findings, tests, documentation, blockers and proposed commit | PASS | Student handoff and linked records |
| Efficiency, correctness and maintainability | PASS | Focused changes and reuse of reviewed evidence |
| Git and release restrictions, student approval | PASS | Working tree only. Student approval pending |

The correction checks cover application-managed accounts. Direct SQLite changes bypass the service. Sessions and limits remain local to one API process. The concurrency tests exercise competing requests without forcing an exact interleaving.

The final inspection covered 42 changed and untracked files. The only password-literal match was the deliberately invalid short test input. Both CD02 files parsed as XML. The temporary browser script, database, certificate, private key and isolated dependencies were removed. The existing ignored localhost PEM contains only a public certificate. Git diff whitespace checks passed.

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

### Prompt compliance

| Scope | Result | Evidence |
|---|---|---|
| 1. Baseline and preparation | PASS | Branch, release, design, skills and 33 baseline tests |
| 2. FR-03–05 and BR-01 | PASS | UC03, UC06, UC07 and [traceability](traceability_matrix.md) |
| 3. Backend and migration | PASS | Six approved columns, single facility, unique tags, status checks and repeat upgrade |
| 4. Security | PASS | Existing protected pipeline, administrator writes, live account checks and rejected extra fields |
| 5. Shared UI | PASS | Responsive pages, role navigation, forms, status labels and feedback |
| 6. Engineering | PASS | Existing tiers, DI, transactions, shared fixture and unchanged dependency set |
| 7. Automated and browser acceptance | PASS | 43 cases and six role/viewport combinations |
| NFR-04 full workload | PARTIAL | Equipment measured. Request workload deferred |
| 8. Documentation | PASS | Prompt, setup, plan, matrix, security, testing and logs updated |
| 9. Handoff | PASS | Working tree for student review. No Git writes or publication |
| Student manual testing | PARTIAL | Four checks confirmed. Remaining scenarios deferred to v1.0.0. |
| Final student approval | NOT VERIFIED | Pending student confirmation |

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

## Batch 1 planned verification

PR #5 merged at `0bb1382`. The earlier 68 automated passes, seven student-reported manual passes and NFR-04 measurements remain release evidence. The [checklist](enhancement_checklist.md) defines future acceptance tests. Use isolated synthetic SQLite databases for fresh installs, upgrades, duplicate commands and concurrent writes. Verify event counts and rollback after injected failures. Exercise all roles, keyboard navigation, long multilingual labels, focus recovery and 360/1280 px layouts. Repeat NFR-04 after list changes. Batch 1 covers documentation checks only.

## Final closure acceptance scenarios

These are planned tests. D07 races reassignment against completion, deactivation, role changes and another supervisor. Assert one valid outcome, no stranded order, preserved work and exactly one event per committed handoff. Test cancellation, empty reasons, inactive targets and both terminal states. Verify immediate denial for the former assignee.

D08 tests both sources with no shutdown, equal endpoints, a positive interval, missing endpoints and reversed timestamps. Use an order duration different from downtime. Check separate report totals. D09 checks all three default routes before and after the future screens become available, including direct unauthorized navigation.

D10 tests each maximum and maximum plus one after trimming, multilingual names, invisible-only values and optional NULLs. The approved Batch 3 corrections removed the employee ID cases. Verify existing data survives the name limit expansion and compare browser, API and SQLite constraints.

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
