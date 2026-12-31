# MMS — Traceability Matrix

## Functional requirements × use cases

The historical matrix covers the original 19 main use cases and nine detailed use cases. The approved extension mapping below includes UC20 and UC21. A check mark indicates that the use case realizes or supports the requirement. Detailed IDs are listed separately to keep the diagrams readable.

### Main use cases

| FR | UC01 | UC02 | UC03 | UC04 | UC05 | UC06 | UC07 | UC08 | UC09 | UC10 | UC11 | UC12 | UC13 | UC14 | UC15 | UC16 | UC17 | UC18 | UC19 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| FR-01 | ✓ | ✓ |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |
| FR-02 |  |  |  |  | ✓ |  |  |  |  |  |  |  |  |  |  |  |  |  |  |
| FR-03 |  |  |  |  |  | ✓ |  |  |  |  |  |  |  |  |  |  |  |  |  |
| FR-04 |  |  |  |  |  |  | ✓ |  |  |  |  |  |  |  |  |  |  |  |  |
| FR-05 |  |  | ✓ |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |
| FR-06 |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | ✓ |  |  |  |
| FR-07 |  |  |  |  |  |  |  |  | ✓ |  |  |  |  |  |  |  |  |  |  |
| FR-08 |  |  |  |  |  |  |  |  |  |  |  | ✓ |  |  |  |  |  |  |  |
| FR-09 |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | ✓ | ✓ |  |
| FR-10 |  |  |  |  |  |  |  |  |  |  |  |  | ✓ |  |  |  |  |  |  |
| FR-11 |  |  |  |  |  |  |  |  |  | ✓ |  |  |  |  |  |  |  |  |  |
| FR-12 |  |  |  |  |  |  |  |  |  |  | ✓ |  |  |  |  |  |  |  |  |
| FR-13 |  |  |  |  |  |  |  | ✓ |  |  |  |  |  |  |  |  |  |  |  |
| FR-14 |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | ✓ |  |
| FR-15 |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | ✓ |  |
| FR-16 |  |  |  | ✓ |  |  |  |  |  |  |  |  |  |  |  |  |  | ✓ |  |
| FR-17 |  |  |  |  |  |  |  |  | ✓ |  |  |  |  | ✓ |  |  |  | ✓ |  |
| FR-18 |  |  |  |  |  |  |  |  |  |  |  |  |  | ✓ |  |  |  |  |  |
| FR-19 |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | ✓ |
| FR-20 |  |  |  |  |  |  |  |  |  |  |  |  |  |  | ✓ |  |  |  |  |

### Detailed use cases

| FR | D01 | D02 | D03 | D04 | D05 | D06 | D07 | D08 | D09 |
|---|---|---|---|---|---|---|---|---|---|
| FR-01 |  |  |  |  |  |  |  |  |  |
| FR-02 |  |  |  |  |  |  |  |  |  |
| FR-03 |  |  |  |  |  |  |  |  |  |
| FR-04 |  |  |  |  |  |  |  |  |  |
| FR-05 |  |  |  |  |  |  |  |  |  |
| FR-06 |  |  |  |  |  |  |  |  |  |
| FR-07 |  |  |  |  |  |  |  |  | ✓ |
| FR-08 | ✓ | ✓ |  |  |  |  |  |  |  |
| FR-09 |  |  | ✓ |  |  | ✓ |  |  |  |
| FR-10 |  |  |  |  |  |  |  |  |  |
| FR-11 |  |  |  |  |  |  |  |  |  |
| FR-12 |  |  |  |  |  |  |  |  |  |
| FR-13 |  |  |  |  |  |  |  |  |  |
| FR-14 |  |  |  |  | ✓ |  |  |  |  |
| FR-15 |  |  |  | ✓ |  |  |  |  |  |
| FR-16 |  |  |  |  |  |  |  |  |  |
| FR-17 |  |  |  |  |  | ✓ |  |  |  |
| FR-18 |  |  |  |  |  |  |  |  |  |
| FR-19 |  |  |  |  |  |  | ✓ | ✓ |  |
| FR-20 |  |  |  |  |  |  |  |  |  |

Historical v0.4.0-design coverage check (both tables combined): 20/20 requirements and 28/28 use cases have at least one mapping. No empty combined row or column. This is design coverage, not implementation or test evidence.

**Use case key:** UC01 — Log In; UC02 — Log Out; UC03 — View Equipment; UC04 — View Maintenance History; UC05 — Manage User Accounts; UC06 — Update Facility Information; UC07 — Manage Equipment; UC08 — Manage Spare Parts; UC09 — Review Maintenance Requests; UC10 — Manage Preventive Schedules; UC11 — View Preventive Activities; UC12 — Create & Assign Work Order; UC13 — Monitor & Review Work Orders; UC14 — View Dashboard & Reports; UC15 — View Sensor Readings & Alerts; UC16 — Submit & Track Own Requests; UC17 — View & Start Assigned Work Orders; UC18 — Complete Work Order; UC19 — Process Simulated Sensor Readings.

**Detailed use case key:** D01 — Validate work order source and assignment; D02 — Advance next due date; D03 — Record maintenance details; D04 — Calculate total cost; D05 — Record used spare parts; D06 — Record downtime; D07 — Evaluate sensor threshold; D08 — Generate sensor alert; D09 — Record rejection reason.

## Overall traceability

Use case IDs refer to the [use case descriptions](use_case_descriptions.md). SD and AD IDs refer to the [sequence](../uml/Sequence%20Diagram/) and [activity](../uml/Activity%20Diagram/) diagrams. The behavioral diagrams focus on core workflows; simple CRUD and reporting remain covered by the use cases. The design baseline is `v0.4.0-design` at `66baca2`. Versions below are working targets. The v0.1.0 foundation has no completed FRs. Domain and service classes are in the [class diagrams](../uml/Class%20Diagram/); persistent entities map to the [ERD](../uml/ERD/erd_diagram.drawio).

| Requirement | Design (UC / SD / AD) | Class model | Version | Implementation | Test evidence | Status |
|---|---|---|---|---|---|---|
| FR-01 | UC01, UC02; SD01 | AuthService, User | v0.2.0 | [AuthService](../src/backend/Services/AuthService.cs), [session store](../src/backend/Services/SessionStore.cs), [sign-in](../src/frontend/src/App.tsx) | [AccountTests](../tests/Mms.Api.Tests/AccountTests.cs) login, replay, expiry, CSRF and rate limits | Released |
| FR-02 | UC05 | User, AdministrationService | v0.2.0 | [UsersController](../src/backend/Controllers/UsersController.cs), [AdministrationService](../src/backend/Services/AdministrationService.cs), [Users](../src/frontend/src/Users.tsx) | [AccountTests](../tests/Mms.Api.Tests/AccountTests.cs) create, edit, deactivate and role checks | Released |
| FR-03 | UC06 | Facility | v0.3.0 | [Facility API](../src/backend/Controllers/FacilityController.cs), [page](../src/frontend/src/Facility.tsx) | [FacilityEquipmentTests](../tests/Mms.Api.Tests/FacilityEquipmentTests.cs) update and creation denial | Released |
| FR-04 | UC07 | Equipment | v0.3.0 | [AdministrationService](../src/backend/Services/AdministrationService.Equipment.cs), [forms](../src/frontend/src/Equipment.tsx) | Registration, edits, immutable tags and status checks | Released |
| FR-05 | UC03 | Equipment | v0.3.0 | [Equipment API](../src/backend/Controllers/EquipmentController.cs), [list and details](../src/frontend/src/Equipment.tsx) | All roles, empty list and missing ID | Released |
| FR-06 | UC16; SD02 / AD01 | MaintenanceRequest | v0.4.0 | [Service](../src/backend/Services/MaintenanceService.cs), [Requests](../src/frontend/src/Requests.tsx) | [Submission, ownership and tracking](../tests/Mms.Api.Tests/MaintenanceRequestTests.cs) | Released |
| FR-07 | UC09, D09; SD02 / AD01 | MaintenanceRequest | v0.4.0 | [API](../src/backend/Controllers/MaintenanceRequestsController.cs), [domain](../src/backend/Domain/MaintenanceRequest.cs), [Requests](../src/frontend/src/Requests.tsx) | [Decisions, conflicts and validation](testing.md#v040-maintenance-requests) | Released |
| FR-08 | UC12; SD02–04 / AD01–03 | WorkOrder, MaintenanceRequest, PreventiveMaintenanceSchedule, User | v0.5.0 and v0.6.0 | [Corrective](#v050-implementation), [preventive](#v060-implementation) | [WorkOrderTests](../tests/Mms.Api.Tests/WorkOrderTests.cs), [ScheduleTests](../tests/Mms.Api.Tests/ScheduleTests.cs) | Released |
| FR-09 | UC17, UC18; SD04 / AD03 | WorkOrder, MaintenanceRecord | v0.5.0 | [v0.5.0](#v050-implementation) | [WorkOrderTests](../tests/Mms.Api.Tests/WorkOrderTests.cs) | Released |
| FR-10 | UC13; SD04 / AD03 | WorkOrder | v0.5.0 | [v0.5.0](#v050-implementation) | [WorkOrderTests](../tests/Mms.Api.Tests/WorkOrderTests.cs) | Released |
| FR-11 | UC10; SD03 / AD02 | PreventiveMaintenanceSchedule | v0.6.0 | [v0.6.0](#v060-implementation) | [ScheduleTests](../tests/Mms.Api.Tests/ScheduleTests.cs) | Released |
| FR-12 | UC11; SD03 / AD02 | PreventiveMaintenanceSchedule | v0.6.0 | [v0.6.0](#v060-implementation) | [ScheduleTests](../tests/Mms.Api.Tests/ScheduleTests.cs) | Released |
| FR-13 | UC08 | SparePart | v0.7.0 | [v0.7.0](#v070-implementation) | [WorkOrderTests](../tests/Mms.Api.Tests/WorkOrderTests.cs), [spare-parts.spec](../tests/browser/specs/spare-parts.spec.ts) | Released |
| FR-14 | UC18; SD04 / AD03 | WorkOrderSparePart, SparePart | v0.7.0 | [v0.7.0](#v070-implementation) | [WorkOrderTests](../tests/Mms.Api.Tests/WorkOrderTests.cs), [spare-parts.spec](../tests/browser/specs/spare-parts.spec.ts) | Released |
| FR-15 | UC18; SD04 / AD03 | WorkOrder, WorkOrderSparePart | v0.7.0 | [v0.7.0](#v070-implementation) | [WorkOrderTests](../tests/Mms.Api.Tests/WorkOrderTests.cs), [spare-parts.spec](../tests/browser/specs/spare-parts.spec.ts) | Released |
| FR-16 | UC04, UC18; SD04 / AD03 (history creation) | WorkOrder, MaintenanceRecord | v0.8.0 | [v0.8.0](#v080-implementation) | [ReportingTests](../tests/Mms.Api.Tests/ReportingTests.cs), [reporting.spec](../tests/browser/specs/reporting.spec.ts) | Released |
| FR-17 | UC09, UC14, UC18; SD02, SD04 / AD01, AD03 | MaintenanceRequest, MaintenanceRecord, WorkOrder | v0.8.0 | [v0.8.0](#v080-implementation) | [ReportingTests](../tests/Mms.Api.Tests/ReportingTests.cs), [reporting.spec](../tests/browser/specs/reporting.spec.ts) | Released |
| FR-18 | UC14 | ReportingService | v0.8.0 | [v0.8.0](#v080-implementation), with sensor alerts since the [integration](testing.md#v080-and-v090-integration) | [ReportingTests](../tests/Mms.Api.Tests/ReportingTests.cs), [reporting.spec](../tests/browser/specs/reporting.spec.ts) | Released |
| FR-19 | UC19; SD05 / AD04 | Sensor, SensorReading, Alert, SensorWorker | v0.9.0 | [v0.9.0](#v090-implementation) | [MonitoringTests](../tests/Mms.Api.Tests/MonitoringTests.cs) | Released |
| FR-20 | UC15; SD05 | MonitoringService, SensorReading, Alert | v0.9.0 | [v0.9.0](#v090-implementation) | [MonitoringTests](../tests/Mms.Api.Tests/MonitoringTests.cs), [monitoring.spec](../tests/browser/specs/monitoring.spec.ts) | Released |
| FR-21 | UC21; SD01, SD02, SD06 | ActivityLog | v0.4.1 and v0.5.0 | [Batch 4](#batch-4-implementation) | [ActivityLogTests](../tests/Mms.Api.Tests/ActivityLogTests.cs), [activity.spec](../tests/browser/specs/activity.spec.ts) | Released |

## Non-functional requirements

"Verified" means that automated tests, measurements or a review of the final code cover the requirement. Results are in the [release check](testing.md#release-readiness-check). Limits stay named here.

| Requirement | Planned verification | Status |
|---|---|---|
| NFR-01 | Authentication tests | Verified: AccountTests, AccountSecurityTests |
| NFR-02 | Positive/negative role and resource authorization tests | Verified: every route by role, with ownership checks |
| NFR-03 | Password hashing code and database review | Verified: AccountTests inspect the stored hash |
| NFR-04 | Defined local API workload and measured latency | [PASS, v0.4.0](testing.md#nfr-04-local-workload), repeated in [v0.9.0](testing.md#v090-nfr-04), after the [interface polish](testing.md#interface-polish-for-v100) and in the [release check](testing.md#release-readiness-check) |
| NFR-05 | Transaction and concurrency integration tests | Verified on SQLite: races, rollback, stale versions and upgrades |
| NFR-06 | Responsive browser and role-navigation checks | Verified in Chrome at five widths. Other browsers, real touch devices and screen readers not tested |
| NFR-07 | Validation and feedback scenario tests | Verified: integration and browser tests |
| NFR-08 | Architecture review and automated business rule tests | Verified: [final quality review](refactoring_log.md#final-quality-review-after-v090) and the backend suite. Student code review pending |
| NFR-09 | Reproducible clean setup and test run | Verified from a [fresh clone](testing.md#release-readiness-check). A clean computer not tested |

## Foundation evidence

The [Foundation tests](testing.md) established partial evidence for the first working release.

| Requirement | Foundation evidence | Remaining verification |
|---|---|---|
| NFR-01 | Protected test controller rejects anonymous and signed test tickets with 401 | Active and inactive accounts, session revocation |
| NFR-03 | Identity hasher salts and verifies | Account storage and database inspection |
| NFR-05 | SQLite foreign keys enabled, second facility rejected, health creates no missing database | Atomic business writes and concurrency |
| NFR-06 | Status screen, keyboard focus, retry and contrast checked at 360 and 1280 px | Core screens and role navigation |
| NFR-07 | Missing antiforgery token rejected, failure and retry shown | Business validation and feedback |
| NFR-08 | Controller, service, database and UI responsibilities separated | Principal business rule coverage |
| NFR-09 | Setup commands and repeat migration on a fresh path verified locally | Independent clean setup |

The [Foundation review](refactoring_log.md) and [test results](testing.md) document these checks. The tables above hold the current status.

The original 20 FRs map to the 19 main use cases. The nine detailed use cases have mappings as well.

## v0.2.0 account evidence

The [test results](testing.md) cover the account increment. The table above tracks acceptance across the full project.

| Requirement | Design and implementation | Verification |
|---|---|---|
| BR-02 | UC05, CD01, [ERD](../uml/ERD/erd_diagram.drawio), [User](../src/backend/Domain/User.cs), [mapping](../src/backend/Data/MmsDbContext.cs) | Normalized duplicates, inactive denial, retained ID and [transactional protection](../src/backend/Services/AdministrationService.cs) of the last active Administrator. [AccountTests](../tests/Mms.Api.Tests/AccountTests.cs) covers both operations and three races. |
| NFR-01 | SD01, CD02, [cookie pipeline](../src/backend/Program.cs) | Anonymous, inactive, expired, revoked and stale tickets rejected |
| NFR-02 | UC05, C4 components, [UsersController](../src/backend/Controllers/UsersController.cs) | Administrator allowed, Supervisor and Technician denied reads and writes |
| NFR-03 | CD01, [AuthService](../src/backend/Services/AuthService.cs) and [AdministrationService](../src/backend/Services/AdministrationService.cs) | Salted hashes, stored value inspection and verification |
| NFR-05 | CD02, [account transactions](../src/backend/Services/AdministrationService.cs) | Competing creates, password reset during login and rollback |
| NFR-06, NFR-07 | UC01, UC02, UC05, [forms](../src/frontend/src/Users.tsx), [DTOs](../src/backend/Dtos/AccountRequests.cs) | Browser widths, Tab and Enter, role navigation, malformed input and duplicate feedback |
| NFR-08, NFR-09 | [Architecture](architecture.md), [setup](../README.md), [conventions](../CONTRIBUTING.md) | Independent review, builds, CLI migration, bootstrap and integration suite |

## v0.3.0 facility and equipment evidence

| Requirement | Design and implementation | Verification |
|---|---|---|
| BR-01 | CD01, CD02, [ERD](../uml/ERD/erd_diagram.drawio), [mapping](../src/backend/Data/MmsDbContext.cs), [migration](../src/backend/Data/Migrations/20261229152243_AddEquipment.cs) | Facility ID 1, restricted foreign key, unique tag, three statuses and competing inserts |
| NFR-01, NFR-02 | [Controllers](../src/backend/Controllers/), [service](../src/backend/Services/AdministrationService.Equipment.cs) | Live account and role checks, CSRF and inactive denial |
| NFR-04 | UC03, equipment list | [Partial measurement](testing.md#v030-facility-and-equipment) for equipment only |
| NFR-05, NFR-07 | [DTOs](../src/backend/Dtos/FacilityEquipment.cs), [domain](../src/backend/Domain/Equipment.cs) | Invalid and extra fields, database constraints and duplicate feedback |
| NFR-06, NFR-08, NFR-09 | [UI](../src/frontend/src/Equipment.tsx), [setup](../README.md), [tests](../tests/Mms.Api.Tests/FacilityEquipmentTests.cs) | Two browser widths, three roles, builds and repeat upgrade |

## v0.4.0 maintenance requests evidence

| Requirement | Design and implementation | Verification |
|---|---|---|
| BR-03, BR-10 request timestamps | CD01, [ERD](../uml/ERD/erd_diagram.drawio), [domain](../src/backend/Domain/MaintenanceRequest.cs), [migration](../src/backend/Data/Migrations/20261229155937_AddMaintenanceRequests.cs) | Pending, terminal outcomes, UTC persistence, derived duration and restricted links |
| BR-12, NFR-01, NFR-02 | UC16, UC09, [API](../src/backend/Controllers/MaintenanceRequestsController.cs), [service](../src/backend/Services/MaintenanceService.cs) | [Integration tests](../tests/Mms.Api.Tests/MaintenanceRequestTests.cs) cover active sessions, role denial, direct IDs and CSRF |
| NFR-04 | UC03, UC16, UC09 list calls | [Five concurrent users](testing.md#nfr-04-local-workload), 50 equipment, 200 requests |
| NFR-05 | SD02, AD01, [mapping](../src/backend/Data/MmsDbContext.cs), [service](../src/backend/Services/MaintenanceService.cs) | Three competing decision pairs, each with one winner. Later order and stock rules remain pending. |
| NFR-06, NFR-07 | [Requests](../src/frontend/src/Requests.tsx), [DTOs](../src/backend/Dtos/MaintenanceRequests.cs) | [Role and keyboard checks](testing.md#v040-maintenance-requests), 360 and 1280 px, invalid input and conflict recovery |
| NFR-08, NFR-09 | CD02, [setup](../README.md), [tests](../tests/Mms.Api.Tests/MaintenanceRequestTests.cs) | Builds, isolated migration, upgrade and regression. Clean dependency restore pending. |

[Independent review corrections](testing.md#v040-independent-review-corrections) link FR-06, FR-07, BR-03 and NFR-07 to [trimmed UTF-16 validation](../src/backend/Domain/MaintenanceRequest.cs), [boundary cases](../tests/Mms.Api.Tests/MaintenanceRequestTests.cs) and [review recovery](../src/frontend/src/Requests.tsx). UC09 and NFR-06 keyboard checks covered failed refresh and retry at both widths.

## Approved enhancement traceability

| Extension | Use cases | Design | Target |
|---|---|---|---|
| FR-01 | UC20 | AuthService, SD01 | B3/B5 |
| FR-02–05 | UC03, UC05–07 | CD01/CD02, SD06, ERD | B3/B5 |
| FR-06/07/17 | UC09, UC14, UC16 | AD01, SD02, SD07, ActivityLog | B2/B4/B5, reporting v0.8.0 |
| FR-08/09 | UC05, UC12, UC17 | AD03, SD04, WorkOrderService | v0.5.0 |
| FR-21 | UC05, UC09, UC16, UC20, UC21 | ActivityLog, CD01/CD02, SD01, SD02, SD06, ERD | B4 |


The released rows describe v0.4.0 and earlier behavior. The [consolidated checklist](enhancement_checklist.md) maps each approved ID and finding to requirements, acceptance checks and delivery batches. See the Batch 2 evidence below for the implemented subset.

| Decision | Design and verification |
|---|---|
| D01 | FR-21, BR-13, UC21, CD01/CD02, SD06 and ERD. Verify append-only events, backfill and scoped reads. |
| D02 | FR-02/08/09, BR-05/06, UC05/12/17, SD04 and AD03. Verify assignment races in v0.5.0. |
| D03 | NFR-05, BR-15, CD01 and ERD. Verify stale write rejection and recovery. |
| D04 | FR-06, BR-14, UC16 and SD02. Verify UUID replay and changed-payload conflict. |
| D05 | FR-17, BR-10, UC09/14, AD01, SD02 and SD07. Verify first and cycle durations. |
| D06 | All nine findings have dispositions in the checklist. Record actual results in [testing](testing.md). |

### Final closure decisions

These engineering decision IDs are independent of the detailed use case IDs in the historical matrix.

| Decision | Requirement and design | Planned evidence |
|---|---|---|
| D07 | FR-02/08/09, BR-05/06/13/15, UC05/12/17/18, AD03, SD04, SD06, CD01/CD02, ERD | v0.5.0 handoff, audit, access and account races |
| D08 | FR-09/17, BR-10, UC14/18, AD03, SD04, SD07, ERD | v0.5.0 and v0.6.0 intervals, v0.8.0 source totals |
| D09 | NFR-02/06, UX-023, UCD01, SD01 | B5 and future landing transitions |
| D10 | FR-02–04, NFR-07, UC05–07, CD01, SD06, ERD | B2/B3 boundaries, multilingual inputs and upgrade |

### Corrected model coverage

The [behavior index](use_case_descriptions.md#behavioral-diagrams) links all seven sequence views. UCD01 includes the original 19 use cases plus UC20 and UC21. UCD02 shows decision history, reopening and reassignment within UC09, UC16 and UC12. UCD03 retains the execution and sensor subcases. The 13-table ERD and CD01 show persistent fields and relationships. CD02 places operations in their owning services. The original implementation evidence remains scoped to v0.4.0.

### Focused Batch 1 consistency check

| Scope | Design evidence | Verification |
|---|---|---|
| FR-19/20, BR-11 | UC19, SD05, CD01, ERD | A threshold breach produces a reading-linked alert without severity or automatic request creation. |
| FR-06/07, BR-03/14/15 | UC09/16, SD02, CD01, ERD | Required technician FK, owner-scoped retries, one decision per cycle and versioned reopening. |
| BR-04/05, BR-15 | UC12, SD02/03, CD01, ERD | One eligible source fixes equipment identity. Restrict deletion, prevent retargeting and block reopening after order creation. |
| FR-21, BR-13, D07 | ActivityLog in the data model, CD01, ERD, SD02/04/06 | Mandatory actor, one typed target, conditional fields, filtered cycle uniqueness and lifetime append-only history. |
| FR-02, BR-02/05/15 | UC05, SD06 | Same-ID reactivation requires fresh login. Check version, last administrator and open assignments before committing. |
| UX-015, FR-02/05/06/07 | UC05/07/09/16, CD02, SD02 | B2 API verified. Batch 5 adds totals and numbered pages. |

## Batch 2 implementation

The [test record](testing.md#batch-2-reliability-and-security) covers the local candidate. The student approved it at checkpoint `85fcce2`.

| Requirement and finding | Design | Implementation | Evidence |
|---|---|---|---|
| FR-02–04, FR-06/07, NFR-07, D10, A03 | UC05–07/09/16, SD02/06 | [VisibleText](../src/backend/Domain/VisibleText.cs), [DTOs](../src/backend/Dtos/) | [Label limits and multilingual HTTP cases](../tests/Mms.Api.Tests/ReliabilityTests.cs), [request text](../tests/Mms.Api.Tests/MaintenanceRequestTests.cs) |
| FR-01, NFR-01, A04 | UC01, SD01 | [LoginAttempts](../src/backend/Services/LoginAttempts.cs) | [Capacity and recovery](../tests/Mms.Api.Tests/ReliabilityTests.cs), [IP and session tests](../tests/Mms.Api.Tests/AccountTests.cs) |
| FR-02–04/07, BR-02/03/15, NFR-05, D03, A06 | CD01/02, ERD, SD02/06 | [Mapping](../src/backend/Data/MmsDbContext.cs), [administration](../src/backend/Services/AdministrationService.cs), [conflict UI](../src/frontend/src/Conflict.tsx) | [Concurrent edits](../tests/Mms.Api.Tests/ReliabilityTests.cs), [competing decisions](../tests/Mms.Api.Tests/MaintenanceRequestTests.cs) |
| FR-06, BR-14, D04, A05 | UC16, SD02, ERD | [Migration](../src/backend/Data/Migrations/20261230085424_AddReliabilityControls.cs), [service](../src/backend/Services/MaintenanceService.cs), [retry form](../src/frontend/src/Requests.tsx) | [Upgrade, owner isolation and replay](../tests/Mms.Api.Tests/MaintenanceRequestTests.cs), browser response loss |
| FR-02/05/06/07, BR-12, NFR-02/04, UX-007/015 | UC03/05/07/09/16, CD02 | [Paging](../src/backend/Dtos/Pagination.cs), [browser pages](../src/frontend/src/Pages.tsx) | [SQL projection and paging](../tests/Mms.Api.Tests/ReliabilityTests.cs), [workload](testing.md#batch-2-nfr-04) |
| FR-02/06, NFR-06/07, UX-004/026, A07, A08 | UC05/16, SD02/06 | [Users](../src/frontend/src/Users.tsx), [Requests](../src/frontend/src/Requests.tsx) | [Desktop and mobile checks](testing.md#batch-2-browser-verification) |

## Batch 3 implementation

The [test record](testing.md#batch-3-profiles-accounts-and-asset-tags) covers the local candidate. The student gave technical approval. Manual acceptance is pending.

| Requirement | Design | Implementation | Evidence |
|---|---|---|---|
| FR-03, UX-016, B3-C03/C04 | UC06, CD01, SD06, ERD | [Facility](../src/backend/Domain/Facility.cs), [page](../src/frontend/src/Facility.tsx) | [ProfileTests](../tests/Mms.Api.Tests/ProfileTests.cs), browser checks |
| FR-02, UX-017, D10, B3-C01/C02 | UC05, CD01, SD06, ERD | [User](../src/backend/Domain/User.cs), [DTOs](../src/backend/Dtos/AccountRequests.cs), [page](../src/frontend/src/Users.tsx) | Round trip, rejected removed fields, limits |
| FR-02, BR-02/15, BUG-001 reactivation | UC05, SD06 | [AdministrationService](../src/backend/Services/AdministrationService.cs) | [AccountSecurityTests](../tests/Mms.Api.Tests/AccountSecurityTests.cs), browser checks |
| FR-01 password change | UC20, SD01 | [AuthService](../src/backend/Services/AuthService.cs), [Account](../src/frontend/src/Account.tsx) | AccountSecurityTests, two-session browser check |
| FR-04/05, UX-019 | UC07, SD06, ERD | [Equipment service](../src/backend/Services/AdministrationService.Equipment.cs), [page](../src/frontend/src/Equipment.tsx) | [FacilityEquipmentTests](../tests/Mms.Api.Tests/FacilityEquipmentTests.cs), lost-response check |
| FR-04, BR-01, FE-001 generated tags | UC07, CD02, SD06 | [Equipment service](../src/backend/Services/AdministrationService.Equipment.cs) | FacilityEquipmentTests: concurrent registrations, rejected client tags, preserved legacy tags |
| NFR-04 | UC03, UC09 | List endpoints | [Workload](testing.md#batch-3-nfr-04) |
| NFR-05, data preservation | ERD | [AddProfiles](../src/backend/Data/Migrations/20261230092850_AddProfiles.cs) | [Fresh and upgrade runs](testing.md#batch-3-migration) |

## Final design corrections

The student approved the corrections and the design baseline. Manual acceptance is pending.

| Decision | Requirement and design | Implementation | Evidence |
|---|---|---|---|
| D11 | FR-01/02, BR-02/15, UC05, UC20, CD02, SD01, SD06 | [AdministrationService](../src/backend/Services/AdministrationService.cs), [UsersController](../src/backend/Controllers/UsersController.cs), [Users](../src/frontend/src/Users.tsx) | [AccountSecurityTests](../tests/Mms.Api.Tests/AccountSecurityTests.cs), [browser check](testing.md#final-design-corrections) |
| D12 | FR-21, BR-13, CD01, ERD, [stages](data_model.md#staged-schema-delivery) | [Batch 4](#batch-4-implementation) and [v0.5.0](#v050-implementation) | [Batch 4 upgrade](testing.md#batch-4-migration), [v0.5.0 upgrade](testing.md#v050-work-orders) |
| D13 | FR-21, BR-13, UC21 | Implemented in Batch 4 | [ActivityLogTests](../tests/Mms.Api.Tests/ActivityLogTests.cs) |
| D14 | FR-08/11/19, BR-04/11, UC10, UC12, UC19, ERD | Schedule table in [v0.5.0](#v050-implementation). Sensor setup in [v0.9.0](#v090-implementation) | [WorkOrderMigrationTests](../tests/Mms.Api.Tests/WorkOrderMigrationTests.cs), [MonitoringTests](../tests/Mms.Api.Tests/MonitoringTests.cs) |
| M2 lookups | FR-08/14, BR-05/08/12, UC08, UC12, UC18, CD02 | Technician lookup in [v0.5.0](#v050-implementation). Parts lookup in [v0.7.0](#v070-implementation) | [WorkOrderTests](../tests/Mms.Api.Tests/WorkOrderTests.cs) for technicians and parts |
| L7 | FR-17, UC14, SD07 | [v0.8.0](#v080-implementation) | ReportingTests: separate downtime and cost totals |

## Batch 4 implementation

The [test record](testing.md#batch-4-activity-log-and-reopening) covers the local candidate. The student gave technical approval. Manual acceptance is deferred.

| Requirement | Design | Implementation | Evidence |
|---|---|---|---|
| FR-21, BR-13, FE-003, D01, D12, D13 | UC21, CD01, ERD, SD06 | [ActivityLog](../src/backend/Domain/ActivityLog.cs), [mapping](../src/backend/Data/MmsDbContext.cs), [administration](../src/backend/Services/AdministrationService.cs), [password change](../src/backend/Services/AuthService.cs) | [ActivityLogTests](../tests/Mms.Api.Tests/ActivityLogTests.cs): coverage, rollback, refused changes, constraints |
| FR-21, BR-13 reading | UC21, CD02 | [Query](../src/backend/Services/AdministrationService.Activity.cs), [page](../src/frontend/src/Activity.tsx) | Role, filter and paging tests, browser checks |
| FR-07, BR-03/15, FE-002 | UC09, SD02, CD01/02 | [MaintenanceRequest](../src/backend/Domain/MaintenanceRequest.cs), [MaintenanceService](../src/backend/Services/MaintenanceService.cs), [Requests](../src/frontend/src/Requests.tsx) | [ReopeningTests](../tests/Mms.Api.Tests/ReopeningTests.cs), browser checks |
| FR-06/07, UX-009 history | UC09, UC16, SD02 | MaintenanceService, Requests | Owner, supervisor and denied reads |
| FR-17, D05 metrics | UC14, SD07 | Calculated in [request DTOs](../src/backend/Dtos/MaintenanceRequests.cs) | First response and cycle durations across three cycles |
| NFR-05, A01 | ERD, [migration](data_model.md#batch-4-physical-migration) | [AddActivityLog](../src/backend/Data/Migrations/20261230113211_AddActivityLog.cs) | [ActivityMigrationTests](../tests/Mms.Api.Tests/ActivityMigrationTests.cs), populated upgrade |
| FR-02/03/04, FR-21, BR-15 unchanged updates | UC05, UC06, UC07, SD06 | [User](../src/backend/Domain/User.cs), [Facility](../src/backend/Domain/Facility.cs), [Equipment](../src/backend/Domain/Equipment.cs) and AdministrationService | [UnchangedUpdateTests](../tests/Mms.Api.Tests/UnchangedUpdateTests.cs), browser checks |
| BR-05, FR-02/08/09, A02 stranded orders | UC05, UC12, SD04, SD06 | [v0.5.0](#v050-implementation) | Reassignment and account races |
| FR-16, BR-12, UX-020 equipment history | UC04, UC18, SD04 | [v0.8.0](#v080-implementation) | ReportingTests, reporting.spec |
| NFR-09, A09 contributions | [Plan](incremental_development_plan.md) | [Contributions](../README.md#6-contributions) | [Release check](testing.md#release-readiness-check) |
| BR-04 linked-order limit | UC12, SD02 | [v0.5.0](#v050-implementation) | [Mandatory gate](enhancement_checklist.md#mandatory-gates-for-v050) passed |
| D15, D16 | FR-13/14/19, UC08, UC18, UC19 | D15 in [v0.7.0](#v070-implementation). D16 in [v0.9.0](#v090-implementation) | Role tests in [WorkOrderTests](../tests/Mms.Api.Tests/WorkOrderTests.cs). Repeated setup in [MonitoringTests](../tests/Mms.Api.Tests/MonitoringTests.cs) |

## Batch 5 implementation

The [test record](testing.md#batch-5-interface-redesign) covers the local candidate. Student review and manual acceptance are pending.

| Requirement | Design | Implementation | Evidence |
|---|---|---|---|
| NFR-06, UX-010/011/013/022 | [Design system](design_system.md) | [Tokens and components](../src/frontend/src/ui/) | Layout checks at five widths, accessibility scans |
| NFR-02/06, UX-012/014/023 | Role map | [Shell](../src/frontend/src/Shell.tsx), [App](../src/frontend/src/App.tsx) | Navigation, denied pages and 403 for each role |
| FR-02/05/06/07/21, UX-007/015/028 | CD02, [Architecture](architecture.md#15-batch-5-implementation) | [PageResult](../src/backend/Dtos/Pagination.cs), [Pages](../src/frontend/src/Pages.tsx), [Pagination](../src/frontend/src/ui/Data.tsx) | [ListSupportTests](../tests/Mms.Api.Tests/ListSupportTests.cs), browser checks |
| FR-04/05, BR-01, UX-001/018/019/021 | UC03, UC07, CD02 | [Equipment](../src/frontend/src/Equipment.tsx), [service](../src/backend/Services/AdministrationService.Equipment.cs) | Suggestions test, browser checks |
| FR-02, BR-02, UX-002/017 | UC05 | [Users](../src/frontend/src/Users.tsx) | Account tests, browser checks |
| FR-03, UX-016 | UC06 | [Facility](../src/frontend/src/Facility.tsx) | Unchanged and real save in one browser check |
| FR-06/07, BR-03/14/15, UX-003/004/005/009 | UC09, UC16, SD02 | [Requests](../src/frontend/src/Requests.tsx) | Submission recovery, decisions, conflicts and uncertain results |
| FR-02/05/07/17, NFR-06, UX-006/008/027 | UC05, UC07, UC09, [formats](design_system.md#patterns) | [Format](../src/frontend/src/ui/Format.tsx): status badges, local times, dates, IDs and empty values | Accessibility scans, UTC time in the activity details test. No separate format test. Manual check MT-31 |
| FR-21, UX-029 | UC21 | [Activity](../src/frontend/src/Activity.tsx) | Filter, date and details checks |
| FR-02/05/06/21, UX-007 search | [Architecture](architecture.md#12-batch-2-implementation) | [SearchPattern](../src/backend/Services/SearchPattern.cs), both services | [ListSupportTests](../tests/Mms.Api.Tests/ListSupportTests.cs), [search.spec](../tests/browser/specs/search.spec.ts) |
| FR-01, UX-025 | UC20, SD01 | [Account](../src/frontend/src/Account.tsx), [Login](../src/frontend/src/Login.tsx) | Password change and session checks |
| NFR-05/07, UX-024/026 | [Patterns](design_system.md#patterns) | [Conflict](../src/frontend/src/Conflict.tsx), [router](../src/frontend/src/router.tsx), [Feedback](../src/frontend/src/ui/Feedback.tsx) | Error, retry, stale save and unsaved changes checks |
| NFR-04 | Section 12 bounds | List and summary routes | [Measurement](testing.md#batch-5-nfr-04), [with searches](testing.md#batch-5-final-refinements) |
| NFR-06, UX-010 branding | [Signature](design_system.md#wordmark-and-sign-in-panel) | [Wordmark](../src/frontend/src/ui/Icon.tsx), [Login](../src/frontend/src/Login.tsx) | [sign-in.spec](../tests/browser/specs/sign-in.spec.ts), [navigation.spec](../tests/browser/specs/navigation.spec.ts) |

The browser checks named above are the tests in [tests/browser](../tests/README.md#run-the-browser-tests).

## v0.5.0 implementation

The [test record](testing.md#v050-work-orders) covers the state before the merge. The [checklist](enhancement_checklist.md#v050-implementation) holds the review status. Preventive orders (FR-08) follow in [v0.6.0](#v060-implementation), and parts and total cost (BR-09) in v0.7.0.

| Requirement | Design | Implementation | Evidence |
|---|---|---|---|
| FR-08 corrective, BR-04, BR-15 | UC12, SD02, AD01, CD02, ERD | [MaintenanceService](../src/backend/Services/MaintenanceService.cs), [WorkOrder](../src/backend/Domain/WorkOrder.cs), [Requests](../src/frontend/src/Requests.tsx) | [WorkOrderTests](../tests/Mms.Api.Tests/WorkOrderTests.cs): eligible requests, one order, competing creations |
| BR-03 reopening gate | UC09, SD02 | MaintenanceService | WorkOrderTests: refusal, creation racing with reopening |
| FR-02/08, BR-05, D02, D07, A02 | UC05, UC12, SD04, SD06, AD03 | [WorkOrderService](../src/backend/Services/WorkOrderService.cs), [AdministrationService](../src/backend/Services/AdministrationService.cs) | WorkOrderTests: eligibility, handoff, former assignee, account races |
| FR-09, BR-06, BR-09 cost, BR-10, D08 | UC17, UC18, SD04, AD03 | WorkOrder, [MaintenanceRecord](../src/backend/Domain/MaintenanceRecord.cs), [WorkOrders](../src/frontend/src/WorkOrders.tsx) | WorkOrderTests: transitions, invalid input, zero and actual downtime |
| FR-10 | UC13, SD04 | WorkOrderService, WorkOrders | WorkOrderTests: totals, filters, review |
| BR-12, NFR-01, NFR-02 | [Security](security.md#v050-controls) | [WorkOrdersController](../src/backend/Controllers/WorkOrdersController.cs), WorkOrderService | WorkOrderTests: every route by role and owner, with and without the controller |
| FR-21, BR-13, D12, D14, NFR-05 | ERD, [migration](data_model.md#v050-physical-migration) | [AddWorkOrders](../src/backend/Data/Migrations/20261230143015_AddWorkOrders.cs), [ActivityLog](../src/backend/Domain/ActivityLog.cs) | [WorkOrderMigrationTests](../tests/Mms.Api.Tests/WorkOrderMigrationTests.cs), rollback of a failed event |
| NFR-06, NFR-07, D09, UX-023 | [Design system](design_system.md) | [Shell](../src/frontend/src/Shell.tsx), WorkOrders, [Commands](../src/frontend/src/Commands.tsx) | [work-orders.spec](../tests/browser/specs/work-orders.spec.ts), navigation, accessibility and keyboard tests |
| BR-09 currency, D17 | [Decisions](enhancement_checklist.md#approved-decisions-for-v050) | [Money](../src/frontend/src/ui/Format.tsx), WorkOrders | work-orders.spec: confirmation and details show JOD |
| FR-04/09/10, D18, D19 | Decisions, SD04 | WorkOrder, WorkOrderService | WorkOrderTests: transitions refuse further changes. Completion writes no equipment row |
| NFR-02, NFR-06 expired session | [Security](security.md#v050-controls) | [Auth](../src/frontend/src/Auth.tsx), WorkOrders | work-orders.spec: same user, other user, no browser storage |
| NFR-04 | Section 12 bounds | Work order list and totals | [Measurement](testing.md#v050-work-orders) |

## v0.6.0 implementation

The [test record](testing.md#v060-preventive-maintenance) states which checks are still open.

| Requirement | Design | Implementation | Evidence |
|---|---|---|---|
| FR-11 | UC10, SD03, AD02, CD02 | [MaintenanceService](../src/backend/Services/MaintenanceService.Schedules.cs), [schedule](../src/backend/Domain/PreventiveMaintenanceSchedule.cs), [Schedules](../src/frontend/src/Schedules.tsx) | [ScheduleTests](../tests/Mms.Api.Tests/ScheduleTests.cs): create, edit, deactivate, invalid input, stale edits, [a date past the limit](testing.md#final-quality-review) |
| FR-12 | UC11, SD03 | MaintenanceService, Schedules | ScheduleTests: overdue, due today, order, filters, search, totals, local day |
| FR-08 preventive, BR-04 | UC12, SD03, AD02 | [WorkOrder](../src/backend/Domain/WorkOrder.cs), [WorkOrderService](../src/backend/Services/WorkOrderService.cs) | ScheduleTests: both sources in lists and details, execution, reassignment |
| BR-07, D18, D20 saved task | UC12, SD03, CD01, ERD, [data model](data_model.md#v090-scheduled-task-migration) | WorkOrder, WorkOrderService, [AddScheduledTask](../src/backend/Data/Migrations/20261231140202_AddScheduledTask.cs), [WorkOrders](../src/frontend/src/WorkOrders.tsx) | [ScheduledTaskTests](../tests/Mms.Api.Tests/ScheduledTaskTests.cs): every status after an edit, search, no later change, the version proof, upgrade, downgrade and rollback. schedules.spec: edited schedule, label for an unknown original |
| BR-07, NFR-05 | SD03, AD02 | MaintenanceService | ScheduleTests: one order per due date, competing creations, edit against creation, rollback |
| BR-12, NFR-01, NFR-02 | [Security](security.md#v060-controls) | [SchedulesController](../src/backend/Controllers/SchedulesController.cs), MaintenanceService | ScheduleTests: every route by role, with and without the controller |
| NFR-06, NFR-07 | [Design system](design_system.md) | Schedules, [Shell](../src/frontend/src/Shell.tsx) | [schedules.spec](../tests/browser/specs/schedules.spec.ts), navigation, search, accessibility and keyboard tests |

## v0.7.0 implementation

The implementation is merged into `dev` at `bfd5177` and tagged. The regression fix is merged by PR #11 at `8f90ace` and tagged `v0.7.1`. With the fix, the automated tests pass; see [v0.7.0 testing](testing.md#v070-browser-regression). Student review is pending.

| Requirement | Design | Implementation | Evidence |
|---|---|---|---|
| FR-13, D15 | UC08, ERD, [security decisions](security.md#final-design-security-decisions) | [SparePartsController](../src/backend/Controllers/SparePartsController.cs), [inventory service](../src/backend/Services/AdministrationService.SpareParts.cs), [SpareParts](../src/frontend/src/SpareParts.tsx) | WorkOrderTests: supervisor prices, administrator mutations and stale inventory; `spare-parts.spec`: inventory workflow and [competing edits](testing.md#final-quality-review). Passed |
| FR-14, BR-08, D05, D15 | UC18, SD04, AD03, ERD | [WorkOrderService](../src/backend/Services/WorkOrderService.cs), [WorkOrderSparePart](../src/backend/Domain/WorkOrderSparePart.cs), [completion form](../src/frontend/src/WorkOrders.tsx) | WorkOrderTests: technician resource access, positive unique quantities, insufficient stock rollback, deduction and competing completions. `spare-parts.spec`: [refused and unfinished quantities, changed stock and a failed load](testing.md#final-quality-review). Passed |
| FR-15, BR-09, D04 | UC18, SD04, AD03, ERD | WorkOrderService computes usage-time parts and total cost; [migration](../src/backend/Data/Migrations/20261231000000_AddSparePartsCosts.cs) stores historical prices | WorkOrderTests: price-at-use and cost totals; `spare-parts.spec`: technician privacy and supervisor cost view. Passed |
| NFR-01/02/05/07 | D15, BR-08, BR-09, BR-15 | SparePartsController, AdministrationService, WorkOrderService, EF concurrency mapping | WorkOrderTests on SQLite, including role checks with and without the controller, and unknown fields. Passed |

## v0.8.0 implementation

The build and SQLite tests passed in the [student run](testing.md#v080-student-run), and the other checks left open at handover passed in the [integration](testing.md#v080-and-v090-integration). Student review is pending.

| Requirement | Design | Implementation | Evidence |
|---|---|---|---|
| FR-16, UX-020 | UC04, CD02 | [ReportingService](../src/backend/Services/ReportingService.cs), [Equipment](../src/frontend/src/Equipment.tsx) | [ReportingTests](../tests/Mms.Api.Tests/ReportingTests.cs): both sources, order, pages, open work left out. [reporting.spec](../tests/browser/specs/reporting.spec.ts): history by role, empty history |
| FR-17, D05 | UC14, SD07 | ReportingService, [Reports](../src/frontend/src/Reports.tsx) | ReportingTests: first response after reopening, cycle durations, unanswered cycle, empty report |
| FR-17, BR-10, D08, L7 | UC14, SD07 | ReportingService, Reports | ReportingTests: totals for each source, no shutdown, equal endpoints, refused intervals |
| FR-17, BR-09 | UC14, SD07 | ReportingService | ReportingTests: price at use after a price change |
| FR-18 | UC14, SD07 | ReportingService, [Dashboard](../src/frontend/src/Dashboard.tsx) | ReportingTests: totals, short lists and the newest sensor alerts. reporting.spec: links by role, sensor alerts, retry |
| BR-12, NFR-01, NFR-02 | [Security](security.md#v080-controls) | [ReportingController](../src/backend/Controllers/ReportingController.cs), ReportingService | ReportingTests: every route by role, without a session, without the controller |
| NFR-06, D09, UX-023 | [Design system](design_system.md) | [Shell](../src/frontend/src/Shell.tsx) | navigation.spec: first page by role. Accessibility and keyboard tests |

## v0.9.0 implementation

[Testing](testing.md#v090-simulated-iot-monitoring-and-alerts) holds the results. Student review is pending.

| Requirement | Design | Implementation | Evidence |
|---|---|---|---|
| FR-19, BR-11 | UC19, SD05, AD04, CD01, ERD | [Sensor](../src/backend/Domain/Sensor.cs), [InternalScheduler](../src/backend/Services/InternalScheduler.cs), [SensorWorker](../src/backend/Services/SensorWorker.cs) | MonitoringTests: threshold boundaries, value range, linked alerts, no automatic request, scheduler lifecycle |
| FR-20, BR-12 | UC15, SD05, CD02 | [MonitoringController](../src/backend/Controllers/MonitoringController.cs), [MonitoringService](../src/backend/Services/MonitoringService.cs), [Monitoring](../src/frontend/src/Monitoring.tsx) | MonitoringTests: linked equipment and reading, filters, paging. `monitoring.spec`: both roles and the equipment page |
| D14, D16 | [Data model](data_model.md#v090-physical-migration) | [SensorSetup](../src/backend/Services/SensorSetup.cs), [sensors.json](../config/sensors.json) | MonitoringTests: repeated, concurrent, partial and invalid setup |
| NFR-01, NFR-02 | [Security](security.md#v090-controls) | MonitoringController, MonitoringService | MonitoringTests: every route by role, with and without the controller, and no write routes |
| NFR-04 | List bounds | Equipment, request and monitoring lists | [Measurement](testing.md#v090-nfr-04) |
| NFR-05 | SD05, AD04, ERD | [AddMonitoring](../src/backend/Data/Migrations/20261231110240_AddMonitoring.cs), SensorWorker | MonitoringTests: rollback, retry, repeated sample, database rules, locked database, upgrade and refused downgrade |
| NFR-06, NFR-07 | [Design system](design_system.md) | Monitoring, [Shell](../src/frontend/src/Shell.tsx) | `monitoring.spec`, navigation, search, accessibility and keyboard tests |

## Interface polish for v1.0.0

Presentation only. [Testing](testing.md#interface-polish-for-v100) holds the results. The [student manual acceptance](testing.md#student-manual-acceptance) covers the core workflows, with a [mapping](testing.md#mapping-to-the-numbered-manual-tests) to the numbered tests. The student [accepted](testing.md#acceptance-of-the-usability-corrections) UI-03 to UI-05 and approved the final interface. PR #16 merged it at `f27aa9e`, tagged `v0.9.1`. An [independent AI review](testing.md#release-readiness-check) found no blocker. Student code review is pending.

| Requirement | Design | Implementation | Evidence |
|---|---|---|---|
| FR-18, BR-12 | UC14, [instrument board](design_system.md#instrument-board) | [Dashboard](../src/frontend/src/Dashboard.tsx), [Charts](../src/frontend/src/ui/Charts.tsx) | [reporting.spec](../tests/browser/specs/reporting.spec.ts): links by role, a single machine and a very small share, labels at 53 widths |
| FR-17, FR-20 | UC14, UC15 | [Reports](../src/frontend/src/Reports.tsx), [Monitoring](../src/frontend/src/Monitoring.tsx) | reporting.spec. monitoring.spec: sensor readings line up at 53 widths |
| FR-13 | UC08 | [Spare parts](../src/frontend/src/SpareParts.tsx) | [spare-parts.spec](../tests/browser/specs/spare-parts.spec.ts): an empty inventory offers one way to register a part |
| FR-09, FR-10, BR-06 | UC13, UC17 | [Work orders](../src/frontend/src/WorkOrders.tsx), [status](../src/frontend/src/ui/Format.tsx) | [work-orders.spec](../tests/browser/specs/work-orders.spec.ts): start from the list, awaiting review and reviewed |
| FR-08, BR-07 | UC12 | [Schedules](../src/frontend/src/Schedules.tsx) | [schedules.spec](../tests/browser/specs/schedules.spec.ts): work order from the list |
| NFR-04 | List bounds | No change to the lists of the API | [Measurement](testing.md#interface-polish-for-v100) |
| NFR-06, NFR-07 | [Design system](design_system.md) | [Components, tokens and styles](../src/frontend/src/ui/) | Accessibility, keyboard, states and navigation tests |
