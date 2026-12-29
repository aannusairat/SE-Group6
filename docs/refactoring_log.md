# MMS refactoring log

## v0.1.0 — Application Foundation review

The review used `v0.4.0-design` at `66baca2` on `feature/application-foundation`. An independent reviewer inspected seven tracked modifications and 28 untracked files. The main review reproduced both reported defects before applying fixes. See the [task](../prompts/v0.1.0-foundation-review.md) and [test evidence](testing.md).

| Severity and module | Problem | Technique and justification | Before → after |
|---|---|---|---|
| Medium · [API startup](../src/backend/Program.cs) and [tests](../tests/Mms.Api.Tests/FoundationTests.cs) | Resolving the database context created a directory on an anonymous GET. SQLite's default open mode could create a missing file. | Restrict directory creation and ReadWriteCreate to EF design-time tooling. Use ReadWrite at runtime. Provision test databases explicitly. This preserves the readiness contract without creating missing paths. | The new missing-path test failed because the directory existed. It now passes for both a missing directory and a missing file. A fresh CLI migration succeeded twice with one seed row. |
| Medium · [status page](../src/frontend/src/main.tsx) and [CSS](../src/frontend/src/status.css) | Native disabling removed keyboard focus during a slow request. | Use `aria-disabled` and guard activation while checking. Preserve the existing visible focus and loading contrast. Restrict the JSON status field to an unknown value until compared. | At 360 px focus moved to BODY and the keyboard retry timed out. At 360 and 1280 px focus stayed on the button through loading, error and live recovery. A second Enter sent no duplicate request. |
| Low · [controller](../src/backend/Controllers/HealthController.cs) and [service](../src/backend/Services/HealthService.cs) | The HTTP controller knew the SQLite exception type. | Move provider-specific handling to the service. The controller maps readiness to HTTP and the service logs the numeric SQLite error code. | The original suite passed. Five targeted checks passed after the move, including safe 503 responses and 429 throttling. |
| Low · [plan](incremental_development_plan.md) | The Foundation row cited NFR-02 without role or resource evidence. The order and preventive checkpoints omitted parts of approved acceptance criteria. | Align the plan with FR-09, FR-12, BR-07 and the partial evidence in the matrix. | The plan now identifies partial checks and includes downtime, additional cost, overdue activities and atomic schedule advancement. |

### Review outcome

No critical or high-severity findings were identified. The browser → controller → scoped service → scoped DbContext path follows C4. The only mapped domain table is FACILITY, with a single sample row and the approved key and attributes. The account class and role values match CD01. Session storage remains transient in the design. The reviewed changes preserve the requirements, ERD, UML and C4 sources.

UC01–UC19, D01–D09, SD01–SD05 and AD01–AD04 describe the business workflows for later increments. The Foundation has no completed functional requirement. BR-10 names corrective downtime while UC18, SD04 and the ERD permit optional downtime on work orders generally. Ask the team to clarify preventive downtime reporting before FR-17.

The Foundation is ready for student review as the first working candidate, `v0.1.0`. Review, pull request and merge remain pending. The existing `v0.4.0-design` tag identifies the system design baseline.
