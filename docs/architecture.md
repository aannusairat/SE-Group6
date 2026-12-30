# System Architecture – Maintenance Management System (MMS)

## 1. Architecture Overview

MMS is a database-driven web application for one facility. It follows a three-tier architecture:

- **Presentation Layer:** Browser-based, role-specific web screens and dashboards.
- **Application Layer:** Backend API, application services, business rules and the internal sensor simulation worker.
- **Data Layer:** Relational data access and one centralized MMS database.

The IoT simulator is entirely internal to the backend. An internal scheduler periodically triggers the sensor worker, which generates and stores readings for active equipment sensors and creates a linked alert only when a configured threshold is exceeded. No external IoT system, physical device, MQTT broker or separate simulator process is required.

## 2. Architecture Views

The [native export checklist](../uml/rendered/README.md) records the current diagram review status. Use editable sources during Batch 1 review.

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
| WorkOrderService | Controlled reassignment, assigned work execution and review, downtime, part usage, costs and atomic completion. |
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

Use xUnit for automated tests. The first request path is browser → GET /api/health → health service → EF Core → SQLite. It checks database readiness without returning facility data. Future FR-19 uses an in-process BackgroundService for the internal scheduler and scoped sensor worker. No scheduler runs at this stage.

## 9. Historical baseline review

Reviewed all documentation, course instructions, 18 Draw.io sources and their SVG exports at v0.4.0-design. The C4 views, CD01, CD02, ERD and core workflows agree on the three tiers, transient sessions, manual preventive orders and internal simulation. No conflicting requirement blocks this increment.

- The plan used superseded IDs and treated v0.4.0-design as request-only. The [plan](incremental_development_plan.md) now records actual tags and current mappings.
- The README described one company. The approved boundary is one facility. CD01 marks asset tags read-only, so FR-04 updates apply to other equipment details and status.
- BR-10 refers to corrective downtime. UC18, SD04 and the ERD allow optional downtime on a work order without a source restriction. The historical question is resolved by D08 in section 11.
- The course limits README sections and also requires reproducible execution. Keep setup under repository structure and link detailed evidence from the README. Student review, pull request and release tagging are separate steps.

## 10. Approved Batch 1 design

Keep the existing three tiers. Controllers validate explicit DTOs and expected versions. AuthService owns credential changes. AdministrationService owns profiles, activation and tag allocation. MaintenanceService owns request cycles and order creation. WorkOrderService owns reassignment and execution. Each service appends its own events through the same scoped EF context and transaction. General audit queries belong to AdministrationService. MaintenanceService projects owner-scoped decision history. ReportingService derives first and cycle durations. See [data model](data_model.md), [security](security.md) and [delivery order](enhancement_checklist.md).

The approved design supersedes the baseline table count and review rules. The released application still uses four tables. The in-process sensor worker and transient sessions retain their existing boundaries.

## 11. Final design decisions

D07 serializes reassignment with account eligibility checks and progress writes. D08 derives separate downtime measures from maintenance records and their source. D09 selects only available authorized landing screens. D10 aligns profile validation across all three tiers. These decisions resolve the historical questions in section 9. See [acceptance checks](enhancement_checklist.md#approved-engineering-decisions).

## 12. Batch 2 implementation

The [HTTP contracts](../src/backend/Dtos/Pagination.cs) accept `page` and `pageSize` with defaults of 1 and 50. Maximum page size is 100. The page bound prevents integer overflow in the offset. Responses contain `items`, `page`, `pageSize` and `hasNext`. The query fetches one extra row to determine whether a next page exists. Requests apply ownership before filtering and paging. The UI loads one page at a time and fetches equipment details on demand.

| List | Search | Filters | Order |
|---|---|---|---|
| Users | Full name or email | `role`, `isActive` | Full name, user ID |
| Equipment | Name or tag | `status` | Asset tag, equipment ID |
| Requests | Description, equipment name or tag, technician name | `status` | Request ID descending |

Search uses a trimmed literal substring of up to 200 UTF-16 units. SQLite handles matching. Offset pages reflect the current data at each read. Concurrent inserts or edits can move records between pages. Existing asset-tag and owner/request indexes support equipment and technician queries. Supervisor ordering uses the request primary key. The current user workload uses a database sort with a bounded result.

The [administration service](../src/backend/Services/AdministrationService.cs) and [maintenance service](../src/backend/Services/MaintenanceService.cs) use scoped EF queries. The [browser](../src/frontend/src/Pages.tsx) cancels obsolete reads and offers a separate retry on each list. Supervisor cards retain the description and decision details required by the existing quick review. The technician picker loads equipment independently of history.
