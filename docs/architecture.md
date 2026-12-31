# System Architecture – Maintenance Management System (MMS)

## 1. Architecture Overview

MMS is a database-driven web application for one facility. It follows a three-tier architecture:

- **Presentation Layer:** Browser-based, role-specific web screens and dashboards.
- **Application Layer:** Backend API, application services, business rules and the internal sensor simulation worker.
- **Data Layer:** Relational data access and one centralized MMS database.

The IoT simulator is entirely internal to the backend. An internal scheduler periodically triggers the sensor worker, which generates and stores readings for active equipment sensors and creates a linked alert only when a configured threshold is exceeded. No external IoT system, physical device, MQTT broker or separate simulator process is required.

## 2. Architecture Views

The [native export checklist](../uml/rendered/README.md) records the current diagram review status. The diagrams show the final design. Section 13 states what is implemented.

| View | Diagram |
|---|---|
| C4 Level 1 – System Context | [Editable](../uml/Context%20Diagram/C4L1_context.drawio) · [SVG](../uml/rendered/C4L1_context.svg) |
| C4 Level 2 – Container | [Editable](../uml/Container%20Diagram/C4L2_container.drawio) · [SVG](../uml/rendered/C4L2_container.svg) |
| C4 Level 3 – Backend Components | [Editable](../uml/Component%20Diagram/C4L3_component.drawio) · [SVG](../uml/rendered/C4L3_component.svg) |

The context contains the three user roles. The container view contains the web application, backend API and database. The component view expands the backend while retaining the presentation and data layers for context.

## 3. Application Components

The application API dispatches requests to the following service components, defined in the [application service class diagram](../uml/Class%20Diagram/CD02_application_services.drawio).

| Component | Responsibility |
|---|---|
| AuthService | Login, logout, self-service password change, active sessions and authorization. |
| AdministrationService | User accounts, roles, facility, equipment and spare part inventory. Account writes check BR-02 inside the SQLite transaction before deactivation or demotion. |
| MaintenanceService | Idempotent submission, review and reopening, preventive schedules, and manual corrective/preventive work order creation and assignment. |
| WorkOrderService | Active technician lookup, controlled reassignment, assigned work execution and review, downtime, part usage, costs and atomic completion. |
| ReportingService | Equipment maintenance history, dashboard and operational reports. |
| MonitoringService | Presents sensor readings and alerts to authorized users. |
| InternalScheduler | Periodically invokes the internal sensor worker, independently of user requests. |
| SensorWorker | Generates readings, evaluates thresholds and stores readings and any associated alert. |

The API coordinates user-facing operations; the scheduler invokes the worker internally. Services coordinate domain behavior and persistence, rather than communicating through external network calls between modules. All persistent reads/writes pass through the backend data access layer.

## 4. System Users

- **Administrator:** Manages accounts, facility, equipment and inventory; views administrative activity, history, reports and monitoring.
- **Supervisor:** Reviews and reopens requests, manages preventive schedules, creates, assigns and reassigns orders, monitors work, reviews completed orders and views reports and monitoring.
- **Technician:** Submits and tracks own requests, executes assigned work, records details, parts and costs, and views equipment and completed maintenance summaries.

The [requirements](requirements.md) and [use cases](use_case_descriptions.md) define the exact access rules.

## 5. Data Management and Workflows

The [domain class diagram](../uml/Class%20Diagram/CD01_domain_model.drawio), [ERD](../uml/ERD/erd_diagram.drawio) and [data model](data_model.md) define 13 persistent domain tables: users, facility, equipment, maintenance requests, preventive schedules, work orders, spare parts, work order spare parts, maintenance records, sensors, sensor readings, alerts and ActivityLog. Session state is transient and is not a separate domain table.

- Corrective work orders originate from an approved request and are assigned by a supervisor.
- Preventive work orders are created manually by a supervisor, with the schedule's next due date advanced in the same transaction. The internal scheduler does not create work orders.
- The assigned technician starts and completes work. Completion records usage, costs and downtime consistently; the supervisor reviews completed orders.
- The maintenance history is derived from completed/reviewed orders. Costs, downtime and response time are calculated without redundant storage.
- Internal monitoring processes active sensors independently of maintenance requests. No automatic request is created from an alert.

See the [sequence diagrams](../uml/Sequence%20Diagram/) and [activity diagrams](../uml/Activity%20Diagram/) for the main workflows.

## 6. Security and Reliability

Use salted adaptive password hashing, server-side authentication and role/resource authorization, backend input validation and atomic transactions for related writes. Enforce the business rules and unique source/occurrence constraints in the application and database. Test the agreed NFRs, including response time and concurrent data integrity.

## 7. Communication and Deployment

The browser communicates with the backend through application API calls using HTTP and JSON (HTTPS for deployed use). Only the backend accesses the database. The internal sensor worker runs within the backend and needs no external IoT protocol.

The design assumes one backend deployment with an internal simulation task and a centralized relational database.

## 8. Foundation decisions

| Tier | Technology | Responsibility |
|---|---|---|
| Presentation | React 19, TypeScript, Vite and Bootstrap 5 | Render service status and retry a failed request. Use a relative API path. |
| Application | ASP.NET Core Web API on .NET 10, DI, OpenAPI, cookie authentication and Identity password hashing | Controllers handle HTTP and DTOs. Services coordinate business rules and domain classes. See [security](security.md). |
| Data | EF Core 10, SQLite, local dotnet-ef | One backend-owned database. Apply migrations explicitly. Start with FACILITY and one sample row. |

Use xUnit for automated tests. The first request path is browser → GET /api/health → health service → EF Core → SQLite. It checks database readiness without returning facility data. Future FR-19 uses an in-process BackgroundService for the internal scheduler and scoped sensor worker. No scheduler ran at that stage. It arrived with [v0.9.0](#20-v090-implementation).

## 9. Historical baseline review

Reviewed all documentation, course instructions, 18 Draw.io sources and their SVG exports at v0.4.0-design. The C4 views, CD01, CD02, ERD and core workflows agree on the three tiers, transient sessions, manual preventive orders and internal simulation. No conflicting requirement blocks this increment.

- The plan used superseded IDs and treated v0.4.0-design as request-only. The [plan](incremental_development_plan.md) now records actual tags and current mappings.
- The README described one company. The approved boundary is one facility. CD01 marks asset tags read-only, so FR-04 updates apply to other equipment details and status.
- BR-10 refers to corrective downtime. UC18, SD04 and the ERD allow optional downtime on a work order without a source restriction. The historical question is resolved by D08 in section 11.
- The course limits README sections and also requires reproducible execution. Keep setup under repository structure and link detailed evidence from the README. Student review, pull request and release tagging are separate steps.

## 10. Approved Batch 1 design

Keep the existing three tiers. Controllers validate explicit DTOs and expected versions. AuthService owns credential changes. AdministrationService owns profiles, activation and tag allocation. MaintenanceService owns request cycles and order creation. WorkOrderService owns reassignment and execution. Each service appends its own events through the same scoped EF context and transaction. General audit queries belong to AdministrationService. MaintenanceService projects owner-scoped decision history. ReportingService derives first and cycle durations. See [data model](data_model.md), [security](security.md) and [delivery order](enhancement_checklist.md).

The approved design supersedes the baseline table count and review rules. The released v0.4.0 application uses four tables. Batch 4 adds ACTIVITY_LOG and v0.5.0 adds three more. The in-process sensor worker and transient sessions retain their existing boundaries.

## 11. Final design decisions

D07 serializes reassignment with account eligibility checks and progress writes. D08 derives separate downtime measures from maintenance records and their source. D09 selects only available authorized landing screens. D10 aligns profile validation across all three tiers. These decisions resolve the historical questions in section 9. See [acceptance checks](enhancement_checklist.md#approved-engineering-decisions).

## 12. Batch 2 implementation

The [HTTP contracts](../src/backend/Dtos/Pagination.cs) accept `page` and `pageSize` with defaults of 1 and 50. Maximum page size is 100. The page bound prevents integer overflow in the offset. Responses contain `items`, `page`, `pageSize`, `hasNext` and, since Batch 5, `totalCount`. The query fetches one extra row to determine whether a next page exists. Requests apply ownership before filtering and paging. The UI loads one page at a time and fetches equipment details on demand.

| List | Search | Filters | Order |
|---|---|---|---|
| Users | Full name or email | `role`, `isActive` | Full name, user ID |
| Equipment | Name or tag | `status` | Asset tag, equipment ID |
| Requests | Description, equipment name or tag, technician name | `status` | Request ID descending |

Search uses a trimmed literal substring of up to 200 UTF-16 units and ignores the case of English letters. SQLite handles matching. Offset pages reflect the current data at each read. Concurrent inserts or edits can move records between pages. Existing asset-tag and owner/request indexes support equipment and technician queries. Supervisor ordering uses the request primary key. The current user workload uses a database sort with a bounded result.

The [administration service](../src/backend/Services/AdministrationService.cs) and [maintenance service](../src/backend/Services/MaintenanceService.cs) use scoped EF queries. The [browser](../src/frontend/src/Pages.tsx) cancels obsolete reads and offers a separate retry on each list. Supervisor cards retain the description and decision details required by the existing quick review. The technician picker loads equipment independently of history.

## 13. Final design corrections

The student approved D11 to D14 on 30 December 2026. The [decision record](enhancement_checklist.md#final-design-corrections) lists them. The three tiers, 13 entities and service boundaries stay the same.

| Topic | Implemented now | Final design |
|---|---|---|
| Tables | All 13 since v0.9.0 | 13, added in [stages](data_model.md#staged-schema-delivery) |
| Own password | Blocked in user management and changed under My account | Same. ActivityLog records both |
| Services | Auth, Administration, Maintenance, WorkOrder, Monitoring, scheduler and sensor worker | Adds Reporting |

AuthService and AdministrationService both use the transient session store. AdministrationService revokes a user's sessions after a password reset, role change or deactivation.

Two lookups have fixed contracts. The first is implemented.

| Operation | Release | Access and result |
|---|---|---|
| `listActiveTechnicians()` in WorkOrderService | v0.5.0 | Supervisors only. Returns the ID and full name of active technicians for assignment and reassignment. Excludes email, phone and other profile fields. The write transaction rechecks eligibility. Order creation and reassignment use one shared check. |
| `listSpareParts(page)` in AdministrationService | v0.7.0 | Administrators read the full inventory. A technician with an InProgress order assigned to them reads part ID, name, description and available quantity to record usage, without prices. Supervisors read parts, quantities and prices (D15). Everyone else receives 403. |

Lists of preventive activities, work orders, equipment history, readings and alerts take a page argument and follow the bounds in section 12.

## 14. Batch 4 implementation

[ActivityLog](../src/backend/Domain/ActivityLog.cs) is an append-only entity in the existing context. No new service, repository or package was added.

- [AdministrationService](../src/backend/Services/AdministrationService.cs) saves the change, appends its events and commits both together. It also serves the administrator list.
- `User`, `Facility` and `Equipment` normalize an update, compare it with the current values and report whether anything changed. The service saves and records an event only for a real change.
- [MaintenanceService](../src/backend/Services/MaintenanceService.cs) uses one transition method for approval, rejection and reopening. It checks the supervisor, version, cycle and status under the SQLite writer.
- [MaintenanceRequest](../src/backend/Domain/MaintenanceRequest.cs) keeps only the current status, version and cycle. Reviewer, response time and reason come from the decision event of the current cycle.

| Route | Access | Behavior |
|---|---|---|
| GET /api/activity | Administrator | General events, newest first. Filters: `eventType`, `actor`, `search` for the target, `from` and exclusive `before` |
| GET /api/requests/{id}/history | Supervisor, owning technician | Decisions and reopenings, oldest first, with the response time of each decided cycle |
| POST /api/requests/{id}/reopen | Supervisor | Send `expectedVersion`, `expectedCycle`, `reason` and `confirmed: true` |

Both lists use the page bounds in section 12. CD02 and SD02 now show the page argument on `decisionHistory`.

First response is the cycle 1 decision minus the submission time. Later cycles start at their reopening. A pending cycle has no duration.

## 15. Batch 5 implementation

Batch 5 replaces the presentation layer and keeps the tiers, services, entities and schema. The [design system](design_system.md) describes the components and patterns. No package was added.

The browser uses these additions, which leave every existing route and field unchanged:

| Route | Access | Result |
|---|---|---|
| Every paged list | Same as before | Adds `totalCount` for the current filters |
| GET /api/equipment | Signed in | Adds `location` to each row |
| GET /api/equipment/summary | Signed in | Counts by status |
| GET /api/equipment/options | Signed in | Paged names and tags for the equipment picker |
| GET /api/equipment/suggestions | Administrator | Up to 20 saved categories or locations |
| GET /api/users/summary | Administrator | Counts of all, active and inactive accounts |
| GET /api/requests/summary | Supervisor, Technician | Counts by status. Technicians count only their own requests |

- CD02 shows the counts, equipment options and suggestions in their services.
- The total needs a second query only when more pages exist. The last page already shows it.
- The API default stays at 50 records per page. The interface always sends 10, 25 or 50.
- Every search ignores the case of English letters. [SearchPattern](../src/backend/Services/SearchPattern.cs) builds one escaped `LIKE` pattern for lists, options and suggestions. SQLite still distinguishes the case of accented letters, such as É and é. Arabic has no letter case.
- Totals and rows are separate reads, so a change between them can show for a moment.

## 16. v0.5.0 implementation

Corrective work orders use the existing tiers and packages. [MaintenanceService](../src/backend/Services/MaintenanceService.cs) creates an order from its request. [WorkOrderService](../src/backend/Services/WorkOrderService.cs) runs every later step. [WorkOrder](../src/backend/Domain/WorkOrder.cs) enforces the transitions.

| Route | Access | Behavior |
|---|---|---|
| POST /api/requests/{id}/work-order | Supervisor | Creates one order from an approved request. Checks the request version and cycle |
| GET /api/work-orders, /summary, /{id} | Supervisor, assigned technician | Page with search, `status` and `priority`, counts by status, and one order |
| GET /api/work-orders/technicians | Supervisor | ID and name of active technicians |
| POST /api/work-orders/{id}/start, /complete | Assigned technician | Starts the work, then records details, additional cost and any shutdown |
| POST /api/work-orders/{id}/reassign, /review | Supervisor | Moves an open order with a reason, and closes a completed one |

- Every write checks the user, the current assignee, version and status after it holds the SQLite writer. Reopening, account changes and progress therefore run one after the other.
- `CanReceiveWork` in [User](../src/backend/Domain/User.cs) is the one eligibility rule for the technician list, creation and reassignment.
- An order does not change the version of its request or the status of the equipment.
- The browser uses one hook, [useCommands](../src/frontend/src/Commands.tsx), for request decisions and work order commands. It reads the record back after every write.
- CD02 shows the counts by status. The single list route serves both list operations.

## 17. v0.6.0 implementation

Schedules use the existing table, tiers and packages. [MaintenanceService](../src/backend/Services/MaintenanceService.Schedules.cs) manages them and creates preventive orders. From there [WorkOrderService](../src/backend/Services/WorkOrderService.cs) runs the same steps as for corrective orders. The [schedule API](../CONTRIBUTING.md#schedule-api) lists the routes.

- Creating an order checks the schedule version, the due date the supervisor saw, the active state and the technician after it holds the SQLite writer. The order and the next due date are saved in one transaction.
- `WorkOrderService` and the Activity log join the request and the schedule as optional sources and take the equipment from the one that exists.
- Overdue is calculated when a list is read. Nothing stores it, so it cannot become outdated.
- Since v0.9.0 the order saves the task of its schedule (D20). `originalTaskMissing` marks an older order that shows the current text instead.
- The request and schedule pages share one order dialog and one equipment picker.

## 18. v0.7.0 implementation

`SparePartsController` exposes the paged inventory boundary. `AdministrationService` checks D15 for each list request and owns inventory updates, while `WorkOrderService` completes the order with any submitted part quantities. `SparePart` validates inventory and stock changes; `WorkOrderSparePart` stores the usage-time price. `MmsDbContext` maps both staged tables. Completion writes part usage, stock changes, the maintenance record and the completed work order in one SQLite transaction. The browser shows administrators the inventory editor, supervisors read-only inventory and technicians only unpriced available quantities while an assigned order is InProgress.

## 19. v0.8.0 implementation

[ReportingService](../src/backend/Services/ReportingService.cs) has the three read operations of CD02. The [reporting API](../CONTRIBUTING.md#reporting-api) lists the routes. No table, migration or package was added.

- History, downtime, costs and durations are calculated from the work orders, maintenance records, part usage and activity events when they are read.
- A work order takes its equipment from its request or schedule, as in the work order list.
- SQLite stores decimals as text. The service therefore reads the cost of each completed order and adds the exact values itself. The report reads all completed orders and decisions, which suits a single facility.
- The dashboard counts equipment through AdministrationService. It counts requests, orders and schedules itself, because administrators may see these totals but not the lists behind them.
- The separate reads are not one snapshot. A change between them can show for a moment, as in the lists.

## 20. v0.9.0 implementation

| Part | Role |
|---|---|
| [InternalScheduler](../src/backend/Services/InternalScheduler.cs) | Hosted service. Starts one cycle per interval. Cycles never overlap, and a failed cycle is logged without stopping the API or the next cycle. |
| [SensorWorker](../src/backend/Services/SensorWorker.cs) | Loads the active sensors, generates one value each and saves the reading with any alert in one transaction. It tries a failed save once more with the same value and sample time, then logs it and continues with the next sensor. |
| [SensorSetup](../src/backend/Services/SensorSetup.cs) | The `--setup-sensors` command (D14, D16). Reads [config/sensors.json](../config/sensors.json) and adds missing sensors in one transaction. |
| [MonitoringService](../src/backend/Services/MonitoringService.cs) | Read-only lists for administrators and supervisors. |

| Route | Result |
|---|---|
| `GET /api/monitoring` | Readings, newest first, each with its equipment, threshold and alert. Accepts the [paging bounds](#12-batch-2-implementation), `search` for equipment or sensor type, and `status` as `Exceeded` or `WithinThreshold` |
| `GET /api/monitoring/summary` | Totals of readings, alerts and readings within the threshold |
| `GET /api/monitoring/equipment/{id}` | Sensors of one equipment record with their latest reading |

`Monitoring:IntervalSeconds` sets the interval. The default is 60, zero turns the simulation off, and a value above 86,400 stops the start. Generated values stay between 60% and 95% of the threshold, and about 3% exceed it by 2% to 20%. The equipment page loads its sensors separately, so a failure there leaves the rest of the record usable.

In CD02, `getReadingsAndAlerts`, `countReadings` and `listEquipmentSensors` are the three routes, and `SensorSetup` is the setup command. The [export record](../uml/rendered/README.md) covers the updated CD02 and ERD.
