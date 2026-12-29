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

Use case IDs refer to the [use case descriptions](use_case_descriptions.md). SD and AD IDs refer to the [sequence](../uml/Sequence%20Diagram/) and [activity](../uml/Activity%20Diagram/) diagrams. The behavioral diagrams focus on core workflows; simple CRUD and reporting remain covered by the use cases. Implementation, tests and tags are pending. Domain and service classes are in the [class diagrams](../uml/Class%20Diagram/); persistent entities map to the [ERD](../uml/ERD/erd_diagram.drawio).

| Requirement | Design (UC / SD / AD) | Class model | Version | Implementation | Test evidence | Status |
|---|---|---|---|---|---|---|
| FR-01 | UC01, UC02; SD01 | AuthService, User | Pending design tag | Pending | Pending | Mapped |
| FR-02 | UC05 | User | Pending design tag | Pending | Pending | Mapped |
| FR-03 | UC06 | Facility | Pending design tag | Pending | Pending | Mapped |
| FR-04 | UC07 | Equipment | Pending design tag | Pending | Pending | Mapped |
| FR-05 | UC03 | Equipment | Pending design tag | Pending | Pending | Mapped |
| FR-06 | UC16; SD02 / AD01 | MaintenanceRequest | Pending design tag | Pending | Pending | Mapped |
| FR-07 | UC09; SD02 / AD01 | MaintenanceRequest | Pending design tag | Pending | Pending | Mapped |
| FR-08 | UC12; SD02–03 / AD01–02 | WorkOrder, MaintenanceRequest, PreventiveMaintenanceSchedule, User | Pending design tag | Pending | Pending | Mapped |
| FR-09 | UC17, UC18; SD04 / AD03 | WorkOrder, MaintenanceRecord | Pending design tag | Pending | Pending | Mapped |
| FR-10 | UC13; SD04 / AD03 | WorkOrder | Pending design tag | Pending | Pending | Mapped |
| FR-11 | UC10; SD03 / AD02 | PreventiveMaintenanceSchedule | Pending design tag | Pending | Pending | Mapped |
| FR-12 | UC11; SD03 / AD02 | PreventiveMaintenanceSchedule | Pending design tag | Pending | Pending | Mapped |
| FR-13 | UC08 | SparePart | Pending design tag | Pending | Pending | Mapped |
| FR-14 | UC18; SD04 / AD03 | WorkOrderSparePart, SparePart | Pending design tag | Pending | Pending | Mapped |
| FR-15 | UC18; SD04 / AD03 | WorkOrder, WorkOrderSparePart | Pending design tag | Pending | Pending | Mapped |
| FR-16 | UC04, UC18; SD04 / AD03 (history creation) | WorkOrder, MaintenanceRecord | Pending design tag | Pending | Pending | Mapped |
| FR-17 | UC09, UC14, UC18; SD02, SD04 / AD01, AD03 | MaintenanceRequest, MaintenanceRecord, WorkOrder | Pending design tag | Pending | Pending | Mapped |
| FR-18 | UC14 | ReportingService | Pending design tag | Pending | Pending | Mapped |
| FR-19 | UC19; SD05 / AD04 | Sensor, SensorReading, Alert, SensorWorker | Pending design tag | Pending | Pending | Mapped |
| FR-20 | UC15; SD05 | MonitoringService, SensorReading, Alert | Pending design tag | Pending | Pending | Mapped |

## Non-functional requirements

| Requirement | Planned verification | Status |
|---|---|---|
| NFR-01 | Authentication tests | Pending |
| NFR-02 | Positive/negative role and resource authorization tests | Pending |
| NFR-03 | Password hashing code and database review | Pending |
| NFR-04 | Defined local API workload and measured latency | Pending |
| NFR-05 | Transaction and concurrency integration tests | Pending |
| NFR-06 | Responsive browser and role-navigation checks | Pending |
| NFR-07 | Validation and feedback scenario tests | Pending |
| NFR-08 | Architecture review and automated business rule tests | Pending |
| NFR-09 | Reproducible clean setup and test run | Pending |

Coverage: 20/20 FRs mapped to 19/19 overall use cases. Implementation and test evidence are pending.
