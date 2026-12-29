# MMS — Traceability Matrix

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
