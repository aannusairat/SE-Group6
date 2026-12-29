# Maintenance Management System (MMS)

---

## 1. Group Information

### Project Details

| Item | Information |
|---|---|
| **Group Number** | 6 |
| **Case-Study Title** | Maintenance Management System (MMS) |
| **Course** | Software Engineering |
| **Instructor** | Dr.Samer ElKababji |
| **Team Size** | 4 Students |

### Team Members

| No. | Student Name | Student ID |
|---:|---|---:|
| 1 | Abdullah Nusairat | 20201182 |
| 2 | Mahmoud Alboom | 20230675 |
| 3 | Abdallah Abujamous | 20231181 |
| 4 | Zaid Shihab | 20221074 |

---

## 2. Project Overview

### 2.1 System Description

The **Maintenance Management System (MMS)** is a database-driven web application designed to manage equipment and maintenance operations within a single company.

The system supports preventive and corrective maintenance through maintenance requests, work orders, spare parts management, maintenance history, operational reports, and internally simulated IoT sensor alerts.

### 2.2 Expected Final Outcome

A functional web application/dashboard that enables administrators, supervisors, and technicians to manage equipment and maintenance activities efficiently.

The final system is expected to provide:

- Equipment and user management.
- Maintenance request submission and tracking.
- Work order creation and assignment.
- Preventive maintenance management.
- Spare parts and repair cost tracking.
- Maintenance history and operational reports.
- Simulated IoT monitoring and alerts.

### 2.3 Main Technologies and Tools

| Category | Technology / Tool |
|---|---|
| Programming Language | To be determined |
| Database | To be determined |
| Web Framework | To be determined |
| Version Control | Git and GitHub |
| Diagram Modeling | Draw.io |
| Implementation Workflow | Agentic AI |

---

## 3. Architecture and Diagrams

The project uses architecture and UML diagrams to represent the system structure, functionalities, interactions, and workflows.

### 3.1 Architecture Diagrams

| Diagram | Description |
|---|---|
| **[C4 Context Diagram](uml/Context%20Diagram/C4L1_context.drawio)** | Shows the three user roles and the MMS system boundary. |
| **[C4 Container Diagram](uml/Container%20Diagram/C4L2_container.drawio)** | Illustrates the main application containers and their relationships. |
| **[Component Diagram](uml/Component%20Diagram/C4L3_component.drawio)** | Describes the main software components and their dependencies. |

### 3.2 UML Diagrams

| Diagram | Description |
|---|---|
| **Use Case Diagram** | Represents the system functionalities available to each actor. |
| **Sequence Diagrams** | Illustrate interactions between actors and system components in important scenarios. |
| **Activity Diagram** | Represents the maintenance workflow, including activities and decisions. |
| **Class Diagrams** | Describe the domain classes and application service operations. |
| **[ERD](uml/ERD/erd_diagram.drawio)** | Defines the normalized relational data model. |

---

## 4. Repository Structure

The repository is organized to separate application source code, documentation, diagrams, tests, and development evidence.

### 4.1 Main Repository Structure

| Directory / File | Purpose |
|---|---|
| `README.md` | Project overview and repository documentation. |
| `docs/` | Project documentation and engineering records. |
| `uml/` | Editable UML and architecture diagram source files. |
| `rendered/` | Exported diagrams in PNG, SVG, or PDF formats. |
| `src/` | Application source code. |
| `tests/` | Unit, integration, and system tests. |
| `data/` | Sample datasets and appropriate project data. |
| `prompts/` | Agentic AI implementation prompts and task records. |
| `config/` | Application configuration files. |

### 4.2 Main Documentation Files

| File | Description |
|---|---|
| `project_description.md` | Describes the project purpose, scope, and objectives. |
| `requirements.md` | Documents the functional and non-functional requirements. |
| `incremental_development_plan.md` | Defines the planned development increments and milestones. |
| `architecture.md` | Documents the system architecture and design decisions. |
| `ai_development_log.md` | Records the use of Agentic AI during implementation. |
| `traceability_matrix.md` | Maps requirements to design, implementation, and testing. |
| `testing.md` | Documents the testing approach and results. |
| `report.md` | Contains the final project report source. |

---

## 5. Incremental Development

The MMS will be developed through design checkpoints and functional increments, following **Semantic Versioning (MAJOR.MINOR.PATCH)**.

### 5.1 Planned Development Versions

| Version | Type | Capability / Scope |
|---|---|---|
| `v0.1.0-design` | Design | System context, container, and component architecture. |
| `v0.1.0` | Working | Application foundation and project setup. |
| `v0.2.0-design` | Design | Use cases, use case descriptions, and sequence/activity workflows. |
| `v0.2.0` | Working | Authentication and user management. |
| `v0.3.0-design` | Design | Class diagram and structural design. |
| `v0.3.0` | Working | Equipment management. |
| `v0.4.0` | Working | Maintenance request management. |
| `v0.5.0` | Working | Work order creation and assignment. |
| `v0.6.0` | Working | Preventive maintenance management. |
| `v0.7.0` | Working | Spare parts and repair cost management. |
| `v0.8.0` | Working | Maintenance history, reports, and dashboard. |
| `v0.9.0` | Working | Simulated IoT monitoring and alerts. |
| `v1.0.0` | Final Release | Integrated and tested Maintenance Management System. |
