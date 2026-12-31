# Tests

The automated tests use xUnit. Integration tests send real HTTP requests to the API and use isolated temporary SQLite databases, so they never touch the development database.

## Test files

| File | What it verifies | Main requirements |
|---|---|---|
| [FoundationTests](Mms.Api.Tests/FoundationTests.cs) | Health check, migration, HTTPS, default security settings | NFR-01, NFR-03, NFR-05 |
| [AccountTests](Mms.Api.Tests/AccountTests.cs) | Login, sessions, roles, user management, last administrator rule | FR-01, FR-02, BR-02 |
| [FacilityEquipmentTests](Mms.Api.Tests/FacilityEquipmentTests.cs) | Facility updates, equipment registration and editing, unique asset tags | FR-03, FR-04, FR-05, BR-01 |
| [MaintenanceRequestTests](Mms.Api.Tests/MaintenanceRequestTests.cs) | Request submission, ownership, approval, rejection, safe retries | FR-06, FR-07, BR-03, BR-14 |
| [ReliabilityTests](Mms.Api.Tests/ReliabilityTests.cs) | Text validation, login limits, competing edits, paging | NFR-05, NFR-07, BR-15 |
| [ProfileTests](Mms.Api.Tests/ProfileTests.cs) | Facility, user and equipment profile fields, upgrade of older records | FR-02, FR-03, FR-04 |
| [AccountSecurityTests](Mms.Api.Tests/AccountSecurityTests.cs) | Reactivation, own password change, administrator password resets | FR-01, FR-02, BR-02 |
| [ActivityLogTests](Mms.Api.Tests/ActivityLogTests.cs) | Recorded events, rollback, administrator-only access, append-only rules | FR-21, BR-13 |
| [ActivityMigrationTests](Mms.Api.Tests/ActivityMigrationTests.cs) | Move of earlier decisions into the activity log, damaged data, downgrade | FR-21, NFR-05 |
| [ReopeningTests](Mms.Api.Tests/ReopeningTests.cs) | Reopening, review cycles, decision history, response times | FR-07, BR-03, BR-15 |
| [UnchangedUpdateTests](Mms.Api.Tests/UnchangedUpdateTests.cs) | Saving without changes writes nothing and still passes every check | FR-02, FR-03, FR-04, FR-21 |
| [ListSupportTests](Mms.Api.Tests/ListSupportTests.cs) | List totals, search in any letter case, status counts and suggestions, with role limits | FR-02, FR-05, FR-06, UX-028 |
| [WorkOrderTests](Mms.Api.Tests/WorkOrderTests.cs) | Work order creation, access, execution, reassignment, review, spare part stock and pricing, and competing changes | FR-08–FR-10, FR-13–FR-15, BR-04–BR-06, BR-08–BR-10 |
| [ScheduleTests](Mms.Api.Tests/ScheduleTests.cs) | Preventive schedules, overdue rules, one order per due date, both work order sources and competing changes | FR-08, FR-11, FR-12, BR-04, BR-07 |
| [ReportingTests](Mms.Api.Tests/ReportingTests.cs) | Maintenance history, dashboard, response times, and downtime and cost for each source, with role limits | FR-16–FR-18, BR-09, BR-10, BR-12 |
| [ScheduledTaskTests](Mms.Api.Tests/ScheduledTaskTests.cs) | Saved task of preventive orders, proof for older orders, upgrade, downgrade and rollback | BR-07, NFR-05 |
| [MonitoringTests](Mms.Api.Tests/MonitoringTests.cs) | Sensor setup, simulated readings, thresholds, alerts, scheduler failures and shutdown, access, upgrade and downgrade | FR-19, FR-20, BR-11, BR-12, NFR-05 |
| [WorkOrderMigrationTests](Mms.Api.Tests/WorkOrderMigrationTests.cs) | Extension of a populated activity log, rollback, downgrade | FR-21, NFR-05 |

[MmsApiTest](Mms.Api.Tests/MmsApiTest.cs) is the shared setup for the API tests. It contains no test cases.

## Test types

- **Unit and component tests** check one part without sending HTTP requests, such as password hashing, cookie settings and the login limiter.
- **Integration tests** check the API, services and SQLite database together. Most tests are in this group.
- **Browser tests** use Playwright and Chrome to run each role's workflows in the real interface. They are in [browser](browser/specs/). Results are in the [testing document](../docs/testing.md).
- **Visual review** uses the [start script](visual-review/start.ps1) to open MMS with synthetic records.

## Run the tests

From the repository root, after the [first-time setup](../README.md#first-time-setup):

```powershell
dotnet build MMS.slnx --no-restore
dotnet test MMS.slnx --no-build
```

## Run the browser tests

After the [first-time setup](../README.md#first-time-setup), install Google Chrome, stop any running MMS and run:

```powershell
powershell -ExecutionPolicy Bypass -File tests/visual-review/start.ps1 -Test
```

The script builds MMS, fills a new isolated database with synthetic records, installs the pinned test packages, runs every test and stops. It takes about three to five minutes. Arguments after `-Test` go to Playwright, for example `--project=desktop-1280` or `search.spec`.

| Tests | What they verify |
|---|---|
| [sign-in](browser/specs/sign-in.spec.ts), [account](browser/specs/account.spec.ts), [navigation](browser/specs/navigation.spec.ts) | Sign-in, password change, menus and denied pages for each role |
| [equipment](browser/specs/equipment.spec.ts), [facility](browser/specs/facility.spec.ts), [users](browser/specs/users.spec.ts) | Forms, lists, unchanged saves, conflicts and the unsaved changes guard |
| [requests](browser/specs/requests.spec.ts), [activity](browser/specs/activity.spec.ts) | Submission, lost responses, decisions, reopening, log filters and details |
| [work-orders](browser/specs/work-orders.spec.ts) | Creation, work, completion, review, reassignment, lost responses and conflicts |
| [spare-parts](browser/specs/spare-parts.spec.ts) | Inventory access, technician stock use, refused and unfinished quantities, changed stock, competing edits, role privacy and historical costs |
| [schedules](browser/specs/schedules.spec.ts) | Schedules, preventive orders, deactivation, the due date limit, conflicts and lost responses |
| [reporting](browser/specs/reporting.spec.ts) | Equipment history by role, dashboard links, reports and retry |
| [monitoring](browser/specs/monitoring.spec.ts) | Readings, alerts, equipment sensors, role limits and the running simulation |
| [search](browser/specs/search.spec.ts) | Search in any letter case on every list |
| [states](browser/specs/states.spec.ts), [recovery](browser/specs/recovery.spec.ts) | Loading, errors and defects found by the Batch 5 review |
| [accessibility](browser/specs/accessibility.spec.ts), [keyboard](browser/specs/keyboard.spec.ts) | axe scans, tab order, zoom and reduced motion |

- Most tests run at 360, 390, 768, 1280 and 1920 px. The [configuration](browser/playwright.config.ts) lists the exceptions.
- The tests create records. Run them only against a review database, never your own.
- To test a review copy that is already open, set `MMS_QA_PASSWORD` to its password and `NODE_EXTRA_CA_CERTS` to the exported certificate. Then run `npm.cmd ci` and `npm.cmd test` in `tests/browser`.
- MMS allows 20 sign-in and password attempts per minute. Wait a minute before repeating the full run on the same copy.
- Sessions, results and installed packages stay on your computer. Git ignores them.

## Review the interface

The [Quick Start](../README.md#quick-start) covers starting MMS, signing in and stopping.

Each start creates a folder such as `%LOCALAPPDATA%\MMS\QA\Batch5-20261230-182848`, named after the start time. It holds the database, the password file and the server logs. A new folder also gets the simulated sensors and a day of sample readings, and the simulation runs every 15 seconds. To open the same data again, pass its folder:

```powershell
powershell -ExecutionPolicy Bypass -File tests/visual-review/start.ps1 -Directory "$env:LOCALAPPDATA\MMS\QA\<folder>"
```

The script applies missing migrations to that database and keeps its password. Use only folders that the script created. Delete a folder when you no longer need it.
