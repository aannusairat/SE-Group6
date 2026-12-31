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

All 21 requirements below are essential for the agreed semester scope. Related steps, validations and data constraints are specified in the business rules and use case descriptions rather than counted as separate capabilities.

### 3.1 Authentication and User Management

| ID | Requirement |
|---|---|
| FR-01 | The system shall allow active registered users to log in, log out and change their own password after verifying the current password. |
| FR-02 | The system shall allow administrators to create, update, deactivate, reactivate and assign roles to user accounts. |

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
| FR-07 | The system shall allow supervisors to view submitted requests and approve or reject pending requests and reopen eligible decisions with confirmation and a reason. Owners and supervisors can read decision history. |

### 3.4 Work Order Management

| ID | Requirement |
|---|---|
| FR-08 | The system shall allow supervisors to create, prioritize, assign and control reassignment of work orders from approved maintenance requests or active preventive maintenance schedules. |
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
| FR-17 | The system shall record and report first response time, review-cycle durations, equipment downtime and repair costs. Downtime and repair costs shall be reported separately for corrective and preventive maintenance. |
| FR-18 | The system shall provide administrators and supervisors with a maintenance dashboard and operational reports showing equipment status, pending requests, work order status, upcoming maintenance and sensor alerts. |

### 3.8 Internal IoT Monitoring

| ID | Requirement |
|---|---|
| FR-19 | The system shall periodically generate and store simulated readings for registered equipment using an internal module, evaluate configured thresholds and generate alerts when thresholds are exceeded. |
| FR-20 | The system shall allow administrators and supervisors to view sensor readings and generated alerts with the associated equipment and reading. |

### 3.9 Approved extensions

| ID | Requirement |
|---|---|
| FR-21 | The system shall retain lifetime activity history and enforce the access boundaries in BR-13. |

FR-02–04 include the [profile definitions](data_model.md#profile-fields). Apply D10 limits after trimming and reject visually empty required values while preserving multilingual text. The [implementation checklist](enhancement_checklist.md) defines the approved presentation and acceptance criteria.

## 4. Non-Functional Requirements

The following are acceptance targets, not claims of completed tests. Performance is assessed under the small, local test workload defined below rather than a production-scale SLA.

| ID | Category | Requirement | Verification |
|---|---|---|---|
| NFR-01 | Authentication | Protected backend operations shall reject unauthenticated or inactive users. | Authentication tests |
| NFR-02 | Authorization | Backend operations shall enforce the role and resource restrictions in Section 2 and the business rules, regardless of UI visibility. | Positive and negative authorization tests |
| NFR-03 | Security | Passwords shall be stored using a salted adaptive password hash, never as plaintext. | Code review and database inspection |
| NFR-04 | Performance | At least 95% of standard equipment and request list calls shall complete within 3 seconds in a local test with 5 concurrent users, 50 equipment records and 200 requests. Record the environment and result. | API performance test |
| NFR-05 | Reliability and Integrity | Reject stale writes using application-managed versions. Scope submission identifiers to the authenticated technician. Related writes shall be atomic; concurrent updates shall preserve valid statuses, unique corrective order per request, unique preventive order per due occurrence, and nonnegative stock. | Database and concurrency integration tests |
| NFR-06 | Usability | The core web screens shall remain usable at 360 px and 1280 px viewport widths, with role-appropriate navigation and no page-level horizontal overflow. Default to Equipment for administrators, Maintenance Requests for supervisors and My Maintenance Requests for technicians. Switch to Dashboard for administrators and supervisors and My Work Orders for technicians only when those screens are available. | Responsive and role-based UI checks |
| NFR-07 | Validation | Invalid input shall be rejected by the backend, and important operations shall display clear success or error feedback. | Validation and scenario tests |
| NFR-08 | Maintainability | Presentation, business logic and data access shall have distinct responsibilities, and automated tests shall cover the principal business rules. | Architecture review and test execution |
| NFR-09 | Reproducibility | The repository shall document installation, database initialization, application startup and test commands sufficient to reproduce a local demonstration. | Clean setup verification |

## 5. Business Rules

| ID | Rule |
|---|---|
| BR-01 | The backend generates a unique immutable tag for new registrations and preserves legacy tags. Every equipment item belongs to the single registered facility and has a unique asset tag. Equipment status is Operational, UnderMaintenance or OutOfService. |
| BR-02 | Each account has one of the three roles and a unique email. Inactive accounts cannot access protected operations. Historical references must not be lost when an account is deactivated. After initialization, at least one active Administrator must remain. Reject deactivation or demotion of the last active Administrator, including concurrent changes. Only administrators reactivate accounts. Reactivation and password changes require fresh login. Revoke all sessions after password changes. Administrators reset passwords only for other accounts. Every user changes their own password after verifying the current one. |
| BR-03 | A request starts as Pending. Only a supervisor can approve or reject once per review cycle. Rejection requires a reason. A supervisor may reopen a rejection or an approval without an order after confirmation and a mandatory reason. Reopening starts a new Pending cycle. Preserve every decision, actor and UTC time atomically; technicians can access only their own requests. |
| BR-04 | Each work order originates from exactly one source: an approved request or an active preventive schedule, never both. The equipment must match its source. An approved request may generate at most one order. |
| BR-05 | A supervisor creates a work order with priority Low, Medium or High and assigns it to an active technician. Block deactivation or role changes that would strand open orders. Only supervisors may reassign Assigned or InProgress orders to a different active technician after confirmation and a mandatory reason. Preserve status, original start time and maintenance data. Atomically check the version and eligibility, replace the assignee and append the actor, UTC time, previous and new assignees and reason. Immediately deny the previous assignee further progress. Completed and Reviewed orders cannot be reassigned. Only the assigned technician may start it or complete it and record its maintenance details, parts and costs. |
| BR-06 | Work orders follow Assigned → InProgress → Completed → Reviewed. Start and completion times are recorded by the system. Only the supervisor can review a completed order; completed/reviewed orders cannot be edited by technicians. |
| BR-07 | Preventive schedules use a positive interval in days and a next due date. A supervisor may generate one preventive work order for the current scheduled due occurrence (including upcoming or overdue maintenance); successful creation advances the next due date by the interval in the same transaction. The order keeps the task text of the schedule from its creation, and later schedule edits do not change it. No automatic work order creation. |
| BR-08 | Used part quantities must be positive and cannot exceed available stock. Record the unit price at usage; inventory deductions and usage records must be consistent and not repeated for the same operation. |
| BR-09 | Completion requires maintenance details; additional repair cost and unit prices are nonnegative. Total cost equals the sum of historical unit price × quantity for used parts, plus additional repair cost. All amounts are in Jordanian dinars (JOD) with up to three decimals. |
| BR-10 | Completed work orders contribute to equipment maintenance history. For corrective and preventive work, actual equipment downtime equals shutdown end minus start. Require both timestamps when a shutdown occurs and reject end before start. No shutdown means zero downtime. Report each source separately and exclude work order duration from downtime calculations. First response time is the first decision timestamp minus submission time. It survives reopening. Each cycle measures from submission or reopening to its decision. An unanswered cycle has no duration. |
| BR-11 | Each simulated reading belongs to a registered equipment sensor, has a value and timestamp, and is compared to that sensor's threshold. Exceeding the threshold generates an alert associated with that reading. The initial sensor configuration is registered by a one-time setup command against existing equipment; no external integration or automatic maintenance request is required. |
| BR-12 | Every authenticated user may view summaries of completed work orders for any equipment, regardless of who performed the work. For technicians, a summary contains only the source type (Corrective or Preventive), completion time, maintenance details recorded at completion, and equipment downtime. It has no fields for the work order number, technician name, parts, costs or request text. This access does not allow a technician to open another technician's request or work order in any status. Administrators and supervisors may view operational reports and sensor alerts; only supervisors make maintenance approval and assignment decisions. |
| BR-13 | Retain append-only activity records for system lifetime. Only administrators read general audit events. Only supervisors and the owning technician read request decisions. Exclude credentials and secrets. Command-line creation of the first Administrator is exempt because no authenticated actor exists. Its evidence is the account creation time. |
| BR-14 | A submission identifier is unique per technician. Identical retries return the original result. Reuse with different content is a conflict. |
| BR-15 | Reject stale versions and review cycles. Check eligibility and write changes and history in one transaction. |

## 6. Design and Change Control

The requirements guide the use case descriptions, interaction and behavior diagrams, domain class diagram, normalized database design, architecture, implementation and tests.

The v0.4.0-design baseline consolidated the original 39 FRs and 13 NFRs into 20 FRs and 9 NFRs. Batch 1 adds FR-21 and BR-13 through BR-15. The previous IDs remain available in Git history. The design and implementation traceability, documentation and incremental plan must be reconciled with the revised IDs before the final design checkpoint is merged. See the associated agent task record for the ID migration map.

The student approved D11 to D14 on 30 December 2026. They clarify BR-02, BR-11, BR-13 and FR-17 without removing a requirement. See the [decision record](enhancement_checklist.md#final-design-corrections).

The student approved D15 and D16 on 30 December 2026. D15 sets spare part visibility for FR-13, FR-14 and BR-12. D16 clarifies the sensor setup in BR-11. Both apply to later releases. See the [decision record](enhancement_checklist.md#approved-decisions-for-later-releases).

The student approved D17 to D19 on 30 December 2026. D17 sets the currency in BR-09. D18 and D19 clarify FR-04, FR-09 and FR-10. See the [decision record](enhancement_checklist.md#approved-decisions-for-v050).

The student approved D20 and the new wording of BR-12 on 31 December 2026. D20 adds the saved task to BR-07. See the [decision record](enhancement_checklist.md#v060-approved-defaults).
