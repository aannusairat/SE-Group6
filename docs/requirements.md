# Maintenance Management System (MMS) — Requirements

## 1. Purpose and Scope

MMS is a database-driven web application for managing corrective and preventive maintenance within a single facility. The system supports equipment registration, maintenance requests, work orders, spare parts, maintenance history, operational reports, and internal simulated IoT monitoring.

### Scope and assumptions

- One registered facility, initialized with sample data; no multi-facility administration.
- Three user roles: Administrator, Supervisor, and Technician. Accounts are created by the administrator; no public registration.
- Corrective work orders originate from approved maintenance requests; preventive work orders originate from schedules managed by supervisors.
- Preventive work orders are created manually by supervisors. The system calculates the next due date and shows upcoming and overdue activities.
- An internal simulation module generates equipment sensor readings. Physical devices, external IoT protocols and machine learning are not required.
- Spare parts are managed through a simple stock inventory. Reports and alerts are displayed in the application.

Out of scope: multi-facility management, self-service account registration/password recovery, email/SMS notifications, physical IoT integration, predictive ML, procurement and billing, native mobile apps, and report export.

## 2. User Roles

| Role | Responsibilities |
|---|---|
| Administrator | Manage users, facility information, equipment and spare parts; view history, dashboard, reports and sensor alerts. |
| Supervisor | Review maintenance requests, create and assign work orders, manage preventive schedules, monitor and review work, and view history, dashboard, reports and sensor alerts. |
| Technician | Submit and track own requests, execute assigned work orders, record maintenance details, downtime, parts and other costs, and view equipment and completed maintenance history. |

## 3. Functional Requirements

All 20 requirements below are essential for the agreed semester scope. Related steps, validations and data constraints are specified in the business rules and use case descriptions rather than counted as separate capabilities.

### 3.1 Authentication and User Management

| ID | Requirement |
|---|---|
| FR-01 | The system shall allow active registered users to log in and log out. |
| FR-02 | The system shall allow administrators to create, update, deactivate and assign roles to user accounts. |

### 3.2 Facility and Equipment Management

| ID | Requirement |
|---|---|
| FR-03 | The system shall allow administrators to update registered facility information. |
| FR-04 | The system shall allow administrators to register and update equipment, including its operational status. |
| FR-05 | The system shall allow authenticated users to view equipment details and current status. |

### 3.3 Maintenance Request Management

| ID | Requirement |
|---|---|
| FR-06 | The system shall allow technicians to submit maintenance requests for registered equipment and track their own requests. |
| FR-07 | The system shall allow supervisors to view submitted requests and approve or reject pending requests. |

### 3.4 Work Order Management

| ID | Requirement |
|---|---|
| FR-08 | The system shall allow supervisors to create, prioritize and assign work orders from approved maintenance requests or active preventive maintenance schedules. |
| FR-09 | The system shall allow technicians to view, start and complete their assigned work orders while recording maintenance details and any downtime or additional repair costs. |
| FR-10 | The system shall allow supervisors to monitor work order progress and review completed work orders. |

### 3.5 Preventive Maintenance

| ID | Requirement |
|---|---|
| FR-11 | The system shall allow supervisors to create, update and deactivate preventive maintenance schedules for registered equipment by specifying the maintenance task, frequency and next due date. |
| FR-12 | The system shall allow supervisors to view upcoming and overdue preventive maintenance activities. |

### 3.6 Spare Parts and Maintenance Costs

| ID | Requirement |
|---|---|
| FR-13 | The system shall allow administrators to manage spare part information, unit prices and stock quantities. |
| FR-14 | The system shall allow technicians to record spare parts used in assigned work orders and deduct the corresponding quantities from stock. |
| FR-15 | The system shall calculate total maintenance cost from the cost of used spare parts and additional repair costs. |

### 3.7 Maintenance History and Reporting

| ID | Requirement |
|---|---|
| FR-16 | The system shall maintain equipment maintenance history and allow authenticated users to view completed maintenance summaries. |
| FR-17 | The system shall record and report maintenance request response time, equipment downtime and repair costs. |
| FR-18 | The system shall provide administrators and supervisors with a maintenance dashboard and operational reports showing equipment status, pending requests, work order status, upcoming maintenance and sensor alerts. |

### 3.8 Internal IoT Monitoring

| ID | Requirement |
|---|---|
| FR-19 | The system shall periodically generate and store simulated readings for registered equipment using an internal module, evaluate configured thresholds and generate alerts when thresholds are exceeded. |
| FR-20 | The system shall allow administrators and supervisors to view sensor readings and generated alerts with the associated equipment and reading. |

## 4. Non-Functional Requirements

The following are acceptance targets, not claims of completed tests. Performance is assessed under the small, local test workload defined below rather than a production-scale SLA.

| ID | Category | Requirement | Verification |
|---|---|---|---|
| NFR-01 | Authentication | Protected backend operations shall reject unauthenticated or inactive users. | Authentication tests |
| NFR-02 | Authorization | Backend operations shall enforce the role and resource restrictions in Section 2 and the business rules, regardless of UI visibility. | Positive and negative authorization tests |
| NFR-03 | Security | Passwords shall be stored using a salted adaptive password hash, never as plaintext. | Code review and database inspection |
| NFR-04 | Performance | At least 95% of standard equipment and request list calls shall complete within 3 seconds in a local test with 5 concurrent users, 50 equipment records and 200 requests. Record the environment and result. | API performance test |
| NFR-05 | Reliability and Integrity | Related writes shall be atomic; concurrent updates shall preserve valid statuses, unique corrective order per request, unique preventive order per due occurrence, and nonnegative stock. | Database and concurrency integration tests |
| NFR-06 | Usability | The core web screens shall remain usable at 360 px and 1280 px viewport widths, with role-appropriate navigation and no page-level horizontal overflow. | Responsive and role-based UI checks |
| NFR-07 | Validation | Invalid input shall be rejected by the backend, and important operations shall display clear success or error feedback. | Validation and scenario tests |
| NFR-08 | Maintainability | Presentation, business logic and data access shall have distinct responsibilities, and automated tests shall cover the principal business rules. | Architecture review and test execution |
| NFR-09 | Reproducibility | The repository shall document installation, database initialization, application startup and test commands sufficient to reproduce a local demonstration. | Clean setup verification |

## 5. Business Rules

| ID | Rule |
|---|---|
| BR-01 | Every equipment item belongs to the single registered facility and has a unique asset tag. Equipment status is Operational, UnderMaintenance or OutOfService. |
| BR-02 | Each account has one of the three roles and a unique email. Inactive accounts cannot access protected operations. Historical references must not be lost when an account is deactivated. After initialization, at least one active Administrator must remain. Reject deactivation or demotion of the last active Administrator, including concurrent changes. |
| BR-03 | A request starts as Pending. Only a supervisor can respond once, changing it to Approved or Rejected. Rejection requires a reason. Record submission and response timestamps; technicians can access only their own requests. |
| BR-04 | Each work order originates from exactly one source: an approved request or an active preventive schedule, never both. The equipment must match its source. An approved request may generate at most one order. |
| BR-05 | A supervisor creates a work order with priority Low, Medium or High and assigns it to an active technician. Only the assigned technician may start it or complete it and record its maintenance details, parts and costs. |
| BR-06 | Work orders follow Assigned → InProgress → Completed → Reviewed. Start and completion times are recorded by the system. Only the supervisor can review a completed order; completed/reviewed orders cannot be edited by technicians. |
| BR-07 | Preventive schedules use a positive interval in days and a next due date. A supervisor may generate one preventive work order for the current scheduled due occurrence (including upcoming or overdue maintenance); successful creation advances the next due date by the interval in the same transaction. No automatic work order creation. |
| BR-08 | Used part quantities must be positive and cannot exceed available stock. Record the unit price at usage; inventory deductions and usage records must be consistent and not repeated for the same operation. |
| BR-09 | Completion requires maintenance details; additional repair cost and unit prices are nonnegative. Total cost equals the sum of historical unit price × quantity for used parts, plus additional repair cost. |
| BR-10 | Completed work orders contribute to equipment maintenance history. Recorded corrective downtime is the difference between actual downtime end and start (both required when downtime occurred, with end not before start); no downtime is treated as zero. Request response time is response timestamp minus submission timestamp; pending requests have no response time. |
| BR-11 | Each simulated reading belongs to a registered equipment sensor, has a value and timestamp, and is compared to that sensor's threshold. Exceeding the threshold generates an alert associated with that reading. The initial sensor configuration can be seeded; no external integration or automatic maintenance request is required. |
| BR-12 | Technicians may view completed equipment maintenance summaries independently of ownership, but may not access other technicians' private requests or assigned-work details. Administrators and supervisors may view operational reports and sensor alerts; only supervisors make maintenance approval and assignment decisions. |

## 6. Design and Change Control

The requirements guide the use case descriptions, interaction and behavior diagrams, domain class diagram, normalized database design, architecture, implementation and tests.

This revision consolidates the original 39 FRs and 13 NFRs into 20 FRs and 9 NFRs. The previous IDs remain available in Git history. The design and implementation traceability, documentation and incremental plan must be reconciled with the revised IDs before the final design checkpoint is merged. See the associated agent task record for the ID migration map.
