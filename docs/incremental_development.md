# Maintenance Management System (MMS)
# Incremental Development Plan

## 1. Purpose

This document defines the incremental development strategy for the Maintenance Management System (MMS).

The system will be developed through a sequence of small, reviewable increments. Each functional increment will have two checkpoints:

1. **Design checkpoint:** Requirements, architecture, and relevant UML diagrams are prepared or updated.
2. **Working checkpoint:** The functionality is implemented using Agentic AI, reviewed, tested, and demonstrated.

Each completed working increment will be merged through a GitHub Pull Request and assigned a version tag.

The planned versions are based on the current requirements specification. They may be adjusted following team reviews, architecture decisions, and implementation findings.

## 2. Development and Versioning Strategy

The project will follow semantic versioning:

`vMAJOR.MINOR.PATCH`

The project will use the following conventions:

- `-design`: Identifies a reviewed design checkpoint before implementation.
- A normal version tag: Identifies the corresponding implemented and tested increment.
- `PATCH`: Used for bug fixes that do not introduce new functionality.
- `v1.0.0`: Identifies the final integrated release.

Each design and working checkpoint must represent a reviewed and merged repository state before it is tagged.

## 3. Increment Overview

The following table summarizes the planned development increments.

| Version | Type | Capability / Scope | Deliverable / Evidence | Requirements / Design Links |
|---|---|---|---|---|
| v0.1.0-design | Design | Project foundation and system architecture | Initial architecture and UML diagrams | Requirements; C4; use cases; `/uml/` |
| v0.1.0 | Working | Application foundation | Runnable application skeleton and initial tests | `/src/`; `/tests/` |
| v0.2.0-design | Design | Authentication and user management | Authentication and role-permission design | FR-01–FR-04; NFR-01–NFR-03 |
| v0.2.0 | Working | Authentication and user management | Login, logout, user management, and tests | Authentication and user modules |
| v0.3.0-design | Design | Facility and equipment management | Facility/equipment models and interactions | FR-05–FR-09; BR-01 |
| v0.3.0 | Working | Facility and equipment management | Facility and equipment functionality with tests | Facility and equipment modules |
| v0.4.0-design | Design | Maintenance request management | Request workflow and status design | FR-10–FR-14; BR-03 |
| v0.4.0 | Working | Maintenance request management | Request submission, review, approval, and rejection | Maintenance request module |
| v0.5.0-design | Design | Work order management | Work order lifecycle and assignment design | FR-15–FR-21; BR-04–BR-06 |
| v0.5.0 | Working | Work order management | Work order creation, assignment, progress, and completion | Work order module |
| v0.6.0-design | Design | Preventive maintenance | Maintenance scheduling and workflow design | FR-22–FR-24 |
| v0.6.0 | Working | Preventive maintenance | Schedule creation and upcoming maintenance display | Preventive maintenance module |
| v0.7.0-design | Design | Spare parts and maintenance costs | Spare parts and cost data design | FR-25–FR-27 |
| v0.7.0 | Working | Spare parts and maintenance costs | Spare parts recording and maintenance cost tracking | Spare parts and cost modules |
| v0.8.0-design | Design | Maintenance history, reports, and dashboard | Reporting and dashboard design | FR-28–FR-31; FR-36–FR-37 |
| v0.8.0 | Working | Maintenance history, reports, and dashboard | Maintenance history, reports, and dashboard functionality | History, reporting, and dashboard modules |
| v0.9.0-design | Design | Simulated IoT monitoring and alerts | Sensor data flow, threshold, and alert design | FR-32–FR-35 |
| v0.9.0 | Working | Simulated IoT monitoring and alerts | Simulated readings, threshold checks, alerts, and tests | Sensor monitoring and alert modules |
| v1.0.0 | Final Release | Complete integrated MMS | Integrated application, final tests, documentation, and demonstration | All approved requirements and final design |

## 4. Detailed Increment Descriptions

### Increment 1 — Project Foundation

**Design checkpoint: v0.1.0-design**

**Main question:** How will the MMS be structured, and how will its main components interact?

**Scope:**
- Define the system boundary and external actors.
- Establish the initial system architecture.
- Identify the main application components.
- Define the initial data model.
- Identify the main system use cases.
- Select the technology stack and development tools.

**Tools:**
- PlantUML or Draw.io for diagrams.
- GitHub for version control.
- Architecture and modeling tools selected by the team.

**Expected design deliverables:**
- C4 Level 1 System Context Diagram.
- C4 Level 2 Container Diagram.
- High-level architecture/component diagram.
- Use Case Diagram.
- Initial data model or ERD.
- Initial technology-stack decision.

**Acceptance criteria:**
- The system boundary and main actors are clearly defined.
- The main components and their responsibilities are documented.
- The initial architecture and diagrams are reviewed by the team.
- The selected technology stack is documented.

**Working checkpoint: v0.1.0**

**Main question:** Can the initial application structure run successfully?

**Scope:**
- Establish the application project structure.
- Configure the selected development environment.
- Establish the initial database connection.
- Provide a basic application entry point or health check.

**Tools:**
- Selected programming language and framework.
- Selected database.
- Agentic AI coding tool.
- Appropriate testing tools.

**Acceptance criteria:**
- The application starts successfully.
- The database connection works.
- The basic application structure is organized.
- Initial tests or health checks pass.
- Run instructions are documented.

### Increment 2 — Authentication and User Management

**Design checkpoint: v0.2.0-design**

**Main question:** How will users authenticate, and how will access permissions differ between administrators, supervisors, and technicians?

**Scope:**
- Design the login and logout workflow.
- Define the user model.
- Define role-based access permissions.
- Define secure password storage.

**Requirements:** FR-01–FR-04, NFR-01–NFR-03.

**Tools:** PlantUML or Draw.io, selected architecture tools, and security design references.

**Acceptance criteria:**
- The user model and role permissions are documented.
- Login and logout interactions are modeled.
- Security requirements are considered in the design.

**Working checkpoint: v0.2.0**

**Main question:** Can users authenticate and access only the functions allowed by their roles?

**Scope:**
- Implement login and logout.
- Implement user account management.
- Implement role-based access control.
- Store passwords securely.

**Tools:** Selected coding agent, application framework, database, and testing framework.

**Acceptance criteria:**
- Registered users can log in and log out.
- Invalid credentials are rejected.
- Users cannot access functions outside their permissions.
- Administrators can create, update, and deactivate accounts.
- Authentication tests pass.

### Increment 3 — Facility and Equipment Management

**Design checkpoint: v0.3.0-design**

**Main question:** How will the company organize its facilities and associate equipment with each facility?

**Scope:**
- Define facility and equipment data models.
- Define the relationship between facilities and equipment.
- Design equipment registration and update interactions.
- Define equipment maintenance status information.

**Requirements:** FR-05–FR-09, BR-01.

**Tools:** UML/ERD modeling tools and the selected architecture tools.

**Acceptance criteria:**
- Facility and equipment relationships are documented.
- Equipment must belong to a registered facility.
- Registration, update, and viewing workflows are designed.

**Working checkpoint: v0.3.0**

**Main question:** Can authorized users manage facilities and their equipment?

**Scope:**
- Register and update facilities.
- Register and update equipment.
- Associate equipment with facilities.
- Display equipment details and maintenance status.

**Tools:** Selected coding agent, application framework, database, and testing framework.

**Acceptance criteria:**
- Administrators can manage facilities and equipment.
- Equipment cannot be registered without a valid facility.
- Authorized users can view equipment details.
- Equipment management tests pass.

### Increment 4 — Maintenance Request Management

**Design checkpoint: v0.4.0-design**

**Main question:** How does a maintenance request move from submission to supervisor review?

**Scope:**
- Design the maintenance request data model.
- Define request statuses.
- Model request submission and supervisor review.
- Define approval and rejection workflows.

**Requirements:** FR-10–FR-14, BR-03.

**Tools:** UML activity and sequence diagrams, ERD, and architecture tools.

**Acceptance criteria:**
- Request statuses and transitions are documented.
- Technician submission and supervisor review are modeled.
- Only supervisors can approve or reject requests.

**Working checkpoint: v0.4.0**

**Main question:** Can technicians submit requests and supervisors review them?

**Scope:**
- Submit maintenance requests for registered equipment.
- Store request descriptions and submission dates.
- Display submitted requests.
- Approve or reject requests.
- Display request statuses according to user permissions.

**Tools:** Selected coding agent, application framework, database, and testing framework.

**Acceptance criteria:**
- Technicians can submit maintenance requests.
- Requests are associated with registered equipment.
- Supervisors can approve or reject requests.
- Request statuses are updated correctly.
- Request management tests pass.

### Increment 5 — Work Order Management

**Design checkpoint: v0.5.0-design**

**Main question:** How will approved requests become work orders, and how will technicians complete assigned work?

**Scope:**
- Define the work order data model.
- Design work order creation and assignment.
- Define work order statuses and transitions.
- Model technician progress updates and completion.
- Design the recording of maintenance details.

**Requirements:** FR-15–FR-21, BR-04–BR-06.

**Tools:** UML activity diagrams, sequence diagrams, ERD, and architecture tools.

**Acceptance criteria:**
- Work order lifecycle is documented.
- Assignment rules are defined.
- Technician permissions are documented.
- Completion and review workflows are modeled.

**Working checkpoint: v0.5.0**

**Main question:** Can supervisors assign work orders and technicians complete them?

**Scope:**
- Create work orders for approved requests.
- Assign work orders to registered technicians.
- Set work order priorities.
- Allow technicians to view assigned work.
- Update work order progress and status.
- Record completed maintenance activities.
- Allow supervisors to review completed work.

**Tools:** Selected coding agent, application framework, database, and testing framework.

**Acceptance criteria:**
- Approved requests can generate work orders.
- Supervisors can assign work to registered technicians.
- Technicians can update only their assigned work orders.
- Completed work orders contain maintenance details.
- Work order tests pass.

### Increment 6 — Preventive Maintenance

**Design checkpoint: v0.6.0-design**

**Main question:** How will the system schedule and display upcoming preventive maintenance activities?

**Scope:**
- Define preventive maintenance schedules.
- Define maintenance frequency and next scheduled date.
- Design upcoming maintenance display.

**Requirements:** FR-22–FR-24.

**Tools:** UML, ERD, and architecture tools.

**Acceptance criteria:**
- Preventive maintenance schedule information is defined.
- Scheduling and display workflows are documented.

**Working checkpoint: v0.6.0**

**Main question:** Can authorized users create schedules and view upcoming maintenance?

**Scope:**
- Create preventive maintenance schedules.
- Store maintenance frequency.
- Calculate or maintain the next scheduled date.
- Display upcoming maintenance activities.

**Tools:** Selected coding agent, application framework, database, and testing framework.

**Acceptance criteria:**
- Authorized users can create schedules.
- Schedule information is stored correctly.
- Upcoming maintenance activities are displayed.
- Preventive maintenance tests pass.

### Increment 7 — Spare Parts and Maintenance Costs

**Design checkpoint: v0.7.0-design**

**Main question:** How will spare parts used during maintenance and their associated costs be recorded?

**Scope:**
- Define spare parts data.
- Design spare part registration and updates.
- Define the relationship between work orders, spare parts, and costs.

**Requirements:** FR-25–FR-27.

**Tools:** ERD, UML, and architecture tools.

**Acceptance criteria:**
- Spare parts and cost relationships are documented.
- The recording workflow is designed.

**Working checkpoint: v0.7.0**

**Main question:** Can the system record spare parts and maintenance costs?

**Scope:**
- Register and update spare parts.
- Record spare parts used by technicians.
- Store maintenance costs associated with completed work orders.

**Tools:** Selected coding agent, application framework, database, and testing framework.

**Acceptance criteria:**
- Spare part information can be managed.
- Technicians can record used spare parts.
- Maintenance costs are associated with the correct work orders.
- Relevant tests pass.

### Increment 8 — Maintenance History, Reports, and Dashboard

**Design checkpoint: v0.8.0-design**

**Main question:** How will the system present maintenance history and summarize maintenance operations?

**Scope:**
- Design equipment maintenance history.
- Identify report information and calculations.
- Design dashboard information and layout.
- Define downtime and maintenance cost reporting.

**Requirements:** FR-28–FR-31, FR-36–FR-37.

**Tools:** UML, ERD, dashboard design tools, and architecture tools.

**Acceptance criteria:**
- Maintenance history relationships are documented.
- Report data sources are identified.
- Dashboard information is defined.
- Report and dashboard interactions are modeled.

**Working checkpoint: v0.8.0**

**Main question:** Can authorized users monitor equipment and maintenance operations through history, reports, and dashboards?

**Scope:**
- Maintain equipment maintenance history.
- Display maintenance history.
- Generate maintenance reports.
- Display equipment status and maintenance information.
- Present pending requests, work orders, and maintenance activities.
- Display equipment downtime and maintenance costs.

**Tools:** Selected coding agent, application framework, database, and testing framework.

**Acceptance criteria:**
- Completed maintenance activities appear in equipment history.
- Authorized users can view maintenance history.
- Reports display correct maintenance information.
- Dashboard displays relevant operational information.
- Reporting and dashboard tests pass.

### Increment 9 — Simulated IoT Monitoring and Alerts

**Design checkpoint: v0.9.0-design**

**Main question:** How will simulated sensor readings be processed and converted into maintenance alerts?

**Scope:**
- Define simulated sensor readings.
- Define sensor threshold configuration.
- Design the threshold-checking workflow.
- Design alert generation and display.

**Requirements:** FR-32–FR-35.

**Tools:** UML sequence/activity diagrams, architecture tools, and sensor simulation tools.

**Acceptance criteria:**
- Sensor reading structure is documented.
- Threshold comparison logic is defined.
- Alert generation and viewing workflows are modeled.

**Working checkpoint: v0.9.0**

**Main question:** Can the system detect simulated readings that exceed configured thresholds and generate alerts?

**Scope:**
- Generate or receive simulated sensor readings.
- Compare readings against predefined thresholds.
- Generate alerts when thresholds are exceeded.
- Display alerts to authorized users.

**Tools:** Selected coding agent, application framework, database, simulation tools, and testing framework.

**Acceptance criteria:**
- Simulated sensor readings are processed.
- Readings above configured thresholds generate alerts.
- Readings within thresholds do not generate threshold-exceeded alerts.
- Authorized users can view alerts.
- Sensor monitoring tests pass.

### Final Increment — System Integration and Release

**Version: v1.0.0**

**Main question:** Does the complete MMS operate correctly as one integrated system?

**Scope:**
- Integrate all completed modules.
- Validate the main user workflows.
- Review security and role permissions.
- Verify data consistency.
- Execute system and integration tests.
- Update architecture and UML diagrams to match the final implementation.
- Complete documentation and final demonstration.

**Tools:** Selected coding agent, GitHub, application testing tools, and documentation tools.

**Acceptance criteria:**
- All approved core requirements are implemented.
- Main use cases work end-to-end.
- The application is demonstrable.
- Integration and system tests pass, with failures resolved or documented.
- Final diagrams match the implementation.
- Traceability matrix is complete.
- AI development log and prompt records are complete.
- Installation and execution instructions are reproducible.
- Final report and README are prepared.
- The final repository is tagged `v1.0.0`.

## 5. Cross-Cutting Requirements

The following non-functional requirements apply across multiple increments rather than belonging to only one feature:

- NFR-04 and NFR-05: Performance and concurrent access.
- NFR-06, NFR-07, and NFR-08: Usability and user feedback.
- NFR-09, NFR-10, and NFR-11: Input validation, data consistency, and access protection.
- NFR-12 and NFR-13: Maintainability and documentation.

These requirements must be considered and validated throughout development.

## 6. Increment Completion Workflow

Every design and working increment shall follow the applicable process below.

### Design Checkpoint

1. Identify the requirements covered by the increment.
2. Define the increment's scope.
3. Create or update the relevant architecture and UML diagrams.
4. Review the design with the team.
5. Merge the reviewed documentation through a GitHub Pull Request.
6. Create the corresponding `-design` version tag on the merged commit.

### Working Checkpoint

1. Prepare the implementation task and relevant Agentic AI prompt record.
2. Direct the coding agent to inspect the repository and implement the increment.
3. Review the generated implementation.
4. Run and validate the appropriate tests.
5. Correct issues and update the design if implementation changes it.
6. Update `ai_development_log.md` and `traceability_matrix.md`.
7. Merge the reviewed work through a GitHub Pull Request.
8. Create the working version tag on the merged commit.

The team must retain merged branches as evidence of individual contributions.

## 7. Tools and Technology Decisions

The final programming language, application framework, database, testing framework, and Agentic AI coding tool will be selected and documented during the project foundation and architecture work.

The team will use GitHub for version control and collaboration. PlantUML, Mermaid, or Draw.io may be used for editable architecture and UML diagrams.

The selected tools and technology stack must be recorded in the architecture documentation and updated if decisions change.

## 8. Plan Maintenance

This document will be updated whenever the team approves changes to the project scope, requirements, architecture, or increment sequence.

Each completed increment must be reflected in the version history, traceability matrix, AI development log, and testing documentation.

The planned increments represent the intended development roadmap; actual completion will be determined by the acceptance criteria and evidence for each version.
