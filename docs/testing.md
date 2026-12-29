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
