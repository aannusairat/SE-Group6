# MMS — Traceability Matrix

## Functional requirements × use cases

The matrix covers the 19 main use cases and nine detailed use cases across the three diagrams. A check mark indicates that the use case realizes or supports the requirement. Detailed IDs are listed separately to keep the diagrams readable.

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

Coverage check (both tables combined): 20/20 requirements and 28/28 use cases have at least one mapping. No empty combined row or column. This is design coverage, not implementation or test evidence.

**Use case key:** UC01 — Log In; UC02 — Log Out; UC03 — View Equipment; UC04 — View Maintenance History; UC05 — Manage User Accounts; UC06 — Update Facility Information; UC07 — Manage Equipment; UC08 — Manage Spare Parts; UC09 — Review Maintenance Requests; UC10 — Manage Preventive Schedules; UC11 — View Preventive Activities; UC12 — Create & Assign Work Order; UC13 — Monitor & Review Work Orders; UC14 — View Dashboard & Reports; UC15 — View Sensor Readings & Alerts; UC16 — Submit & Track Own Requests; UC17 — View & Start Assigned Work Orders; UC18 — Complete Work Order; UC19 — Process Simulated Sensor Readings.

**Detailed use case key:** D01 — Validate work order source and assignment; D02 — Advance next due date; D03 — Record maintenance details; D04 — Calculate total cost; D05 — Record used spare parts; D06 — Record downtime; D07 — Evaluate sensor threshold; D08 — Generate sensor alert; D09 — Record rejection reason.

## Overall traceability

Use case IDs refer to the [use case descriptions](use_case_descriptions.md). SD and AD IDs refer to the [sequence](../uml/Sequence%20Diagram/) and [activity](../uml/Activity%20Diagram/) diagrams. The behavioral diagrams focus on core workflows; simple CRUD and reporting remain covered by the use cases. The design baseline is `v0.4.0-design` at `66baca2`. Versions below are working targets. The v0.1.0 foundation has no completed FRs. Domain and service classes are in the [class diagrams](../uml/Class%20Diagram/); persistent entities map to the [ERD](../uml/ERD/erd_diagram.drawio).

| Requirement | Design (UC / SD / AD) | Class model | Version | Implementation | Test evidence | Status |
|---|---|---|---|---|---|---|
| FR-01 | UC01, UC02; SD01 | AuthService, User | v0.2.0 | [AuthService](../src/backend/Services/AuthService.cs), [session store](../src/backend/Services/SessionStore.cs), [sign-in](../src/frontend/src/App.tsx) | [AccountTests](../tests/Mms.Api.Tests/AccountTests.cs) login, replay, expiry, CSRF and rate limits | Released |
| FR-02 | UC05 | User, AdministrationService | v0.2.0 | [UsersController](../src/backend/Controllers/UsersController.cs), [AdministrationService](../src/backend/Services/AdministrationService.cs), [Users](../src/frontend/src/Users.tsx) | [AccountTests](../tests/Mms.Api.Tests/AccountTests.cs) create, edit, deactivate and role checks | Released |
| FR-03 | UC06 | Facility | v0.3.0 | [Facility API](../src/backend/Controllers/FacilityController.cs), [page](../src/frontend/src/Facility.tsx) | [FacilityEquipmentTests](../tests/Mms.Api.Tests/FacilityEquipmentTests.cs) update and creation denial | Candidate |
| FR-04 | UC07 | Equipment | v0.3.0 | [AdministrationService](../src/backend/Services/AdministrationService.Equipment.cs), [forms](../src/frontend/src/Equipment.tsx) | Registration, edits, immutable tags and status checks | Candidate |
| FR-05 | UC03 | Equipment | v0.3.0 | [Equipment API](../src/backend/Controllers/EquipmentController.cs), [list and details](../src/frontend/src/Equipment.tsx) | All roles, empty list and missing ID | Candidate |
| FR-06 | UC16; SD02 / AD01 | MaintenanceRequest | v0.4.0 | [Service](../src/backend/Services/MaintenanceService.cs), [Requests](../src/frontend/src/Requests.tsx) | [Submission, ownership and tracking](../tests/Mms.Api.Tests/MaintenanceRequestTests.cs) | Candidate |
| FR-07 | UC09, D09; SD02 / AD01 | MaintenanceRequest | v0.4.0 | [API](../src/backend/Controllers/MaintenanceRequestsController.cs), [domain](../src/backend/Domain/MaintenanceRequest.cs), [Requests](../src/frontend/src/Requests.tsx) | [Decisions, conflicts and validation](testing.md#v040-maintenance-requests) | Candidate |
| FR-08 | UC12; SD02–03 / AD01–02 | WorkOrder, MaintenanceRequest, PreventiveMaintenanceSchedule, User | v0.5.0 and v0.6.0 | Pending | Pending | Mapped |
| FR-09 | UC17, UC18; SD04 / AD03 | WorkOrder, MaintenanceRecord | v0.5.0 | Pending | Pending | Mapped |
| FR-10 | UC13; SD04 / AD03 | WorkOrder | v0.5.0 | Pending | Pending | Mapped |
| FR-11 | UC10; SD03 / AD02 | PreventiveMaintenanceSchedule | v0.6.0 | Pending | Pending | Mapped |
| FR-12 | UC11; SD03 / AD02 | PreventiveMaintenanceSchedule | v0.6.0 | Pending | Pending | Mapped |
| FR-13 | UC08 | SparePart | v0.7.0 | Pending | Pending | Mapped |
| FR-14 | UC18; SD04 / AD03 | WorkOrderSparePart, SparePart | v0.7.0 | Pending | Pending | Mapped |
| FR-15 | UC18; SD04 / AD03 | WorkOrder, WorkOrderSparePart | v0.7.0 | Pending | Pending | Mapped |
| FR-16 | UC04, UC18; SD04 / AD03 (history creation) | WorkOrder, MaintenanceRecord | v0.8.0 | Pending | Pending | Mapped |
| FR-17 | UC09, UC14, UC18; SD02, SD04 / AD01, AD03 | MaintenanceRequest, MaintenanceRecord, WorkOrder | v0.8.0 | Pending | Pending | Mapped |
| FR-18 | UC14 | ReportingService | v0.8.0 | Pending | Pending | Mapped |
| FR-19 | UC19; SD05 / AD04 | Sensor, SensorReading, Alert, SensorWorker | v0.9.0 | Pending | Pending | Mapped |
| FR-20 | UC15; SD05 | MonitoringService, SensorReading, Alert | v0.9.0 | Pending | Pending | Mapped |

## Non-functional requirements

Status reflects full acceptance criteria. Partial evidence is recorded below.

| Requirement | Planned verification | Status |
|---|---|---|
| NFR-01 | Authentication tests | Pending |
| NFR-02 | Positive/negative role and resource authorization tests | Pending |
| NFR-03 | Password hashing code and database review | Pending |
| NFR-04 | Defined local API workload and measured latency | [PASS, v0.4.0](testing.md#nfr-04-local-workload) |
| NFR-05 | Transaction and concurrency integration tests | Pending |
| NFR-06 | Responsive browser and role-navigation checks | Pending |
| NFR-07 | Validation and feedback scenario tests | Pending |
| NFR-08 | Architecture review and automated business rule tests | Pending |
| NFR-09 | Reproducible clean setup and test run | Pending |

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

The [Foundation review](refactoring_log.md) and [test results](testing.md) document these checks. Full acceptance across every business workflow remains pending.

All 20 FRs map to the 19 main use cases. The nine detailed use cases have mappings as well.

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
