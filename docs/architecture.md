# System Architecture – Maintenance Management System (MMS)

## 1. Architecture Overview

MMS is a database-driven web application for one facility. It follows a three-tier architecture:

- **Presentation Layer:** Browser-based, role-specific web screens and dashboards.
- **Application Layer:** Backend API, application services, business rules and the internal sensor simulation worker.
- **Data Layer:** Relational data access and one centralized MMS database.

The IoT simulator is entirely internal to the backend. An internal scheduler periodically triggers the sensor worker, which generates and stores readings for active equipment sensors and creates a linked alert only when a configured threshold is exceeded. No external IoT system, physical device, MQTT broker or separate simulator process is required.

## 2. Architecture Views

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
| AuthService | Login, logout, active sessions and authorization. |
| AdministrationService | User accounts, roles, facility, equipment and spare part inventory. |
| MaintenanceService | Request submission and review, preventive schedules, and manual corrective/preventive work order creation and assignment. |
| WorkOrderService | Assigned work execution and review, downtime, part usage, costs and atomic completion. |
| ReportingService | Equipment maintenance history, dashboard and operational reports. |
| MonitoringService | Presents sensor readings and alerts to authorized users. |
| InternalScheduler | Periodically invokes the internal sensor worker, independently of user requests. |
| SensorWorker | Generates readings, evaluates thresholds and stores readings and any associated alert. |

The API coordinates user-facing operations; the scheduler invokes the worker internally. Services coordinate domain behavior and persistence, rather than communicating through external network calls between modules. All persistent reads/writes pass through the backend data access layer.

## 4. System Users

- **Administrator:** Manages accounts, facility, equipment and inventory; views history, reports and monitoring.
- **Supervisor:** Reviews requests, manages preventive schedules, creates and assigns orders, monitors work, reviews completed orders and views reports and monitoring.
- **Technician:** Submits and tracks own requests, executes assigned work, records details, parts and costs, and views equipment and completed maintenance summaries.

The [requirements](requirements.md) and [use cases](use_case_descriptions.md) define the exact access rules.

## 5. Data Management and Workflows

The [domain class diagram](../uml/Class%20Diagram/CD01_domain_model.drawio), [ERD](../uml/ERD/erd_diagram.drawio) and [data model](data_model.md) define 12 persistent domain tables: users, facility, equipment, maintenance requests, preventive schedules, work orders, spare parts, work order spare parts, maintenance records, sensors, sensor readings and alerts. Session state is transient and is not a separate domain table.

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

The technology stack and deployment configuration will be finalized for implementation. The design assumes one backend deployment with an internal simulation task and a centralized relational database.
