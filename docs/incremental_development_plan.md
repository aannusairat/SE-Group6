# Maintenance Management System (MMS)

# Incremental Development Plan

## 1. Purpose

This document defines the incremental development strategy for the Maintenance Management System (MMS).

The system will be developed through small, reviewable increments. Each functional increment will normally have two checkpoints:

1. **Design checkpoint:** Requirements, architecture, and relevant UML diagrams are prepared or updated.
2. **Working checkpoint:** Functionality is implemented using Agentic AI, reviewed, tested, and demonstrated.

Each completed checkpoint will be merged through a GitHub Pull Request and assigned an appropriate version tag.

The design work will also be delivered progressively. The initial architecture diagrams, interaction diagrams, and structural diagram will be developed and reviewed as separate design milestones.

The plan is based on the current requirements specification. It may be adjusted following team reviews, architecture decisions, and implementation findings.

## 2. Development and Versioning Strategy

The project will follow semantic versioning:

`vMAJOR.MINOR.PATCH`

The project will use the following conventions:

- `-design`: Identifies a reviewed design checkpoint before implementation.
- A normal version tag: Identifies the corresponding implemented and tested increment.
- `PATCH`: Used for bug fixes that do not introduce new functionality.
- `v1.0.0`: Identifies the final integrated release.

Each design and working checkpoint must represent a reviewed and merged repository state before it is tagged.

The initial design milestones will be organized as follows:

- `v0.1.0-design`: System architecture diagrams.
- `v0.2.0-design`: System interaction diagrams.
- `v0.3.0-design`: System structural diagram.

Subsequent design and working checkpoints will cover the individual functional capabilities of the MMS.

## 3. Increment Overview

| Version | Type | Capability / Scope | Deliverable / Evidence | Requirements / Design Links |
|---|---|---|---|---|
| v0.1.0-design | Design | System architecture | C4 Context, C4 Container, Component diagrams | `/uml/`; `architecture.md` |
| v0.1.0 | Working | Application foundation | Runnable application skeleton and initial tests | `/src/`; `/tests/` |
| v0.2.0-design | Design | System interactions | Use Case, Sequence, Activity diagrams and important Use Case Descriptions | Requirements; `/uml/` |
| v0.2.0 | Working | Authentication and user management | Login, logout, user management, role permissions, and tests | FR-01–FR-04; NFR-01–NFR-03; BR-02 |
| v0.3.0-design | Design | System structure | Class Diagram and relevant structural/data model updates | `/uml/`; requirements |
| v0.3.0 | Working | Equipment management | Equipment registration, updates, viewing, and tests | FR-05–FR-08; BR-01 |
| v0.4.0-design | Design | Maintenance request management | Request workflow and status design | FR-09–FR-13; BR-03 |
| v0.4.0 | Working | Maintenance request management | Request submission, review, approval, and rejection | Maintenance request module |
| v0.5.0-design | Design | Work order management | Work order lifecycle and assignment design | FR-14–FR-20; BR-04–BR-06; BR-08 |
| v0.5.0 | Working | Work order management | Work order creation, assignment, progress, and completion | Work order module |
| v0.6.0-design | Design | Preventive maintenance | Maintenance scheduling and workflow design | FR-21–FR-24 |
| v0.6.0 | Working | Preventive maintenance | Schedule creation, upcoming maintenance display, and related work orders | Preventive maintenance module |
| v0.7.0-design | Design | Spare parts and maintenance costs | Spare parts and cost data design | FR-25–FR-27 |
| v0.7.0 | Working | Spare parts and maintenance costs | Spare parts recording and maintenance cost tracking | Spare parts and cost modules |
| v0.8.0-design | Design | Maintenance history, reports, and dashboard | Reporting and dashboard design | FR-28–FR-33; FR-38–FR-39 |
| v0.8.0 | Working | Maintenance history, reports, and dashboard | Maintenance history, response time, downtime, reports, and dashboard functionality | History, reporting, and dashboard modules |
| v0.9.0-design | Design | Simulated IoT monitoring and alerts | Sensor data flow, threshold, and alert design | FR-34–FR-37; BR-07 |
| v0.9.0 | Working | Simulated IoT monitoring and alerts | Simulated readings, threshold checks, alerts, and tests | Sensor monitoring and alert modules |
| v1.0.0 | Final Release | Complete integrated MMS | Integrated application, final tests, documentation, and demonstration | All approved requirements and final design |

## 4. Detailed Increment Descriptions

### Increment 1 — System Architecture

**Design checkpoint: v0.1.0-design**

**Main question:** How will the MMS be structured, and how will its main components interact?

**Scope:**

- Define the system boundary and external actors.
- Establish the initial system architecture.
- Identify the main application components.
- Define the responsibilities of the main components.
- Select the technology stack and development tools.

**Expected design deliverables:**

- C4 Level 1 System Context Diagram.
- C4 Level 2 Container Diagram.
- High-level architecture/component diagram.
- Initial technology-stack decision.

**Tools:**

- PlantUML or Draw.io.
- GitHub for version control.
- Architecture and modeling tools selected by the team.

**Acceptance criteria:**

- The system boundary and external actors are clearly defined.
- The main containers and components are identified.
- Component responsibilities are documented.
- The architecture diagrams are reviewed by the team.
- The technology-stack decision is documented.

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

### Increment 2 — System Interaction Design and Authentication

**Design checkpoint: v0.2.0-design**

**Main question:** How will users interact with the MMS, and how will the main system workflows operate?

**Scope:**

- Identify the main system actors and use cases.
- Model the important interactions between users and the system.
- Model representative interactions between system components.
- Model important workflows and decisions.
- Define the main use case descriptions.

**Expected design deliverables:**

- Use Case Diagram.
- Important Use Case Descriptions.
- Sequence Diagram(s) for representative interactions.
- Activity Diagram(s) for important workflows.

**Requirements:** Use the relevant functional requirements and user roles from `requirements.md`.

**Tools:**

- PlantUML or Draw.io.
- GitHub.
- Architecture and UML modeling tools.

**Acceptance criteria:**

- The main actors and use cases are identified.
- Important use cases have clear descriptions.
- Sequence diagrams show the main interactions.
- Activity diagrams show the important workflow steps and decisions.
- The diagrams are consistent with the architecture.
- The team reviews and approves the diagrams.

**Working checkpoint: v0.2.0 — Authentication and User Management**

**Main question:** Can users authenticate and access only the functions allowed by their roles?

**Scope:**

- Implement login and logout.
- Implement user account management.
- Implement role-based access control.
- Store passwords securely.

**Requirements:** FR-01–FR-04, NFR-01–NFR-03, BR-02.

**Tools:**

- Selected coding agent.
- Application framework.
- Database.
- Testing framework.

**Acceptance criteria:**

- Registered users can log in and log out.
- Invalid credentials are rejected.
- Users cannot access functions outside their permissions.
- Administrators can create, update, and deactivate accounts.
- Authentication tests pass.

### Increment 3 — Structural Design and Equipment Management

**Design checkpoint: v0.3.0-design**

**Main question:** What are the main classes in the MMS, and how are they related?

**Scope:**

- Identify the main application and domain classes.
- Define important class attributes and operations.
- Define associations and multiplicities.
- Identify inheritance or composition where applicable.
- Review the structural model against the system requirements.

**Expected design deliverables:**

- Class Diagram.
- Relevant updates to the initial data model, if needed.

**Requirements:** Use the relevant requirements from `requirements.md`.

**Tools:**

- PlantUML or Draw.io.
- GitHub.
- UML modeling tools.

**Acceptance criteria:**

- The principal domain classes are identified.
- Important attributes and operations are documented.
- Class relationships and multiplicities are clear.
- The class diagram is consistent with the architecture and use cases.
- The team reviews and approves the diagram.

**Working checkpoint: v0.3.0 — Equipment Management**

**Main question:** Can authorized users manage the company's equipment?

**Scope:**

- Register equipment belonging to the company.
- Update equipment information.
- Display equipment details.
- Display equipment maintenance status.

**Requirements:** FR-05–FR-08, BR-01.

**Tools:**

- Selected coding agent.
- Application framework.
- Database.
- Testing framework.

**Acceptance criteria:**

- Administrators can register and update equipment.
- Equipment information is stored correctly.
- Authorized users can view equipment details.
- Equipment maintenance status is displayed.
- Equipment management tests pass.

### Increment 4 — Maintenance Request Management

**Design checkpoint: v0.4.0-design**

**Main question:** How does a maintenance request move from submission to supervisor review?

**Scope:**

- Define the maintenance request data model.
- Define request statuses.
- Model request submission and supervisor review.
- Define approval and rejection workflows.

**Requirements:** FR-09–FR-13, BR-03.

**Tools:** UML activity and sequence diagrams, data modeling tools, and architecture tools.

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
- Design the recording of maintenance details and completion time.

**Requirements:** FR-14–FR-20, BR-04–BR-06, BR-08.

**Tools:** UML activity diagrams, sequence diagrams, data modeling tools, and architecture tools.

**Acceptance criteria:**

- Work order lifecycle is documented.
- Assignment rules are defined.
- Technician permissions are documented.
- Completion and review workflows are modeled.
- Required maintenance details before completion are defined.

**Working checkpoint: v0.5.0**

**Main question:** Can supervisors assign work orders and technicians complete them?

**Scope:**

- Create work orders for approved requests.
- Assign work orders to registered technicians.
- Set work order priorities.
- Allow technicians to view assigned work.
- Update work order progress and status.
- Record the maintenance description and completion time.
- Allow supervisors to review completed work.

**Tools:** Selected coding agent, application framework, database, and testing framework.

**Acceptance criteria:**

- Approved requests can generate work orders.
- Supervisors can assign work to registered technicians.
- Technicians can update only their assigned work orders.
- Completed work orders contain the maintenance description and completion time.
- A work order cannot be marked as completed before the technician records the maintenance details.
- Work order tests pass.

### Increment 6 — Preventive Maintenance

**Design checkpoint: v0.6.0-design**

**Main question:** How will the system schedule and display upcoming preventive maintenance activities?

**Scope:**

- Define preventive maintenance schedules.
- Define maintenance frequency and next scheduled date.
- Design upcoming maintenance display.
- Design the creation of work orders based on scheduled preventive maintenance activities.

**Requirements:** FR-21–FR-24.

**Tools:** UML, data modeling tools, and architecture tools.

**Acceptance criteria:**

- Preventive maintenance schedule information is defined.
- Scheduling and display workflows are documented.
- The workflow for creating work orders from preventive maintenance schedules is documented.

**Working checkpoint: v0.6.0**

**Main question:** Can authorized users create schedules, view upcoming maintenance, and create related work orders?

**Scope:**

- Create preventive maintenance schedules.
- Store maintenance frequency.
- Calculate or maintain the next scheduled date.
- Display upcoming maintenance activities.
- Create work orders based on scheduled preventive maintenance activities.

**Tools:** Selected coding agent, application framework, database, and testing framework.

**Acceptance criteria:**

- Authorized users can create schedules.
- Schedule information is stored correctly.
- Upcoming maintenance activities are displayed.
- Authorized users can create work orders from scheduled preventive maintenance activities.
- Preventive maintenance tests pass.

### Increment 7 — Spare Parts and Maintenance Costs

**Design checkpoint: v0.7.0-design**

**Main question:** How will spare parts used during maintenance and their associated costs be recorded?

**Scope:**

- Define spare parts data.
- Design spare part registration and updates.
- Define the relationship between work orders, spare parts, quantities, and costs.

**Requirements:** FR-25–FR-27.

**Tools:** Data modeling tools, UML, and architecture tools.

**Acceptance criteria:**

- Spare parts and cost relationships are documented.
- The recording workflow is designed.

**Working checkpoint: v0.7.0**

**Main question:** Can the system record spare parts and maintenance costs?

**Scope:**

- Register and update spare parts.
- Record spare parts and their quantities used during maintenance.
- Store maintenance costs associated with completed work orders.

**Tools:** Selected coding agent, application framework, database, and testing framework.

**Acceptance criteria:**

- Spare part information can be managed.
- Technicians can record used spare parts and their quantities.
- Maintenance costs are associated with the correct completed work orders.
- Relevant tests pass.

### Increment 8 — Maintenance History, Reports, and Dashboard

**Design checkpoint: v0.8.0-design**

**Main question:** How will the system present maintenance history and summarize maintenance operations?

**Scope:**

- Design equipment maintenance history.
- Identify report information and calculations.
- Design dashboard information and layout.
- Define downtime and maintenance cost reporting.
- Define response time and equipment downtime calculations.

**Requirements:** FR-28–FR-33, FR-38–FR-39.

**Tools:** UML, data modeling tools, dashboard design tools, and architecture tools.

**Acceptance criteria:**

- Maintenance history relationships are documented.
- Report data sources are identified.
- Dashboard information is defined.
- Response time and downtime information and calculations are documented.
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
- Record and report maintenance request response time.
- Record equipment downtime during corrective maintenance activities.

**Tools:** Selected coding agent, application framework, database, and testing framework.

**Acceptance criteria:**

- Completed maintenance activities appear in equipment history.
- Authorized users can view maintenance history.
- Reports display correct maintenance information.
- Dashboard displays relevant operational information.
- Response time information is recorded and reported correctly.
- Equipment downtime is recorded during corrective maintenance activities.
- Reporting and dashboard tests pass.

### Increment 9 — Simulated IoT Monitoring and Alerts

**Design checkpoint: v0.9.0-design**

**Main question:** How will simulated sensor readings be processed and converted into maintenance alerts?

**Scope:**

- Define simulated sensor readings.
- Define sensor threshold configuration.
- Design the threshold-checking workflow.
- Design alert generation and display.

**Requirements:** FR-34–FR-37, BR-07.

**Tools:** UML sequence/activity diagrams, architecture tools, and sensor simulation tools.

**Acceptance criteria:**

- Sensor reading structure is documented.
- Threshold comparison logic is defined.
- Alert generation and viewing workflows are modeled.

**Working checkpoint: v0.9.0**

**Main question:** Can the system detect simulated readings that exceed configured thresholds and generate alerts?

**Scope:**

- Generate simulated sensor readings internally in the backend.
- Compare readings against predefined thresholds.
- Generate alerts when thresholds are exceeded, including the affected equipment and sensor reading.
- Display alerts to authorized users.

**Tools:** Selected coding agent, application framework, database, simulation tools, and testing framework.

**Acceptance criteria:**

- Simulated sensor readings are processed.
- Readings above configured thresholds generate alerts that include the affected equipment and reading.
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

Non-functional requirements apply across multiple increments rather than belonging to only one feature.

The team will consider the applicable non-functional requirements throughout development, including:

- Security and authentication.
- Role-based access control.
- Performance and concurrent access.
- Usability and user feedback.
- Input validation and data consistency.
- Access protection.
- Maintainability and documentation.

The specific NFR identifiers and their validation evidence will be maintained in `requirements.md` and `traceability_matrix.md`.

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
