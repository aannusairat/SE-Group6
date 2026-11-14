# System Architecture – Maintenance Management System (MMS)

## 1. Architecture Overview

The Maintenance Management System (MMS) will be developed as a web-based application.

The system will follow a **Three-Tier Architecture**, consisting of three main layers:

- **Presentation Layer:** Provides the user interface through which technicians, supervisors, and administrators interact with the system.
- **Application Layer:** Handles the system's business logic, processes user requests, and manages the system operations.
- **Data Layer:** Stores and manages the system's information in the database.

This architecture separates the user interface, application logic, and data management, making the system easier to maintain and develop.

## 2. Main System Components

The system consists of the following main components:

1. **User Management:** Handles user accounts, authentication, and user roles.
2. **Facility and Equipment Management:** Manages company facilities and equipment information.
3. **Maintenance Request Management:** Allows technicians to submit maintenance requests and supervisors to review them.
4. **Work Order Management:** Allows supervisors to assign maintenance tasks and track their progress.
5. **Preventive Maintenance:** Manages scheduled maintenance activities.
6. **Spare Parts Management:** Records spare parts used during maintenance activities.
7. **Reports and Dashboard:** Displays equipment status, maintenance history, costs, and downtime.
8. **Sensor Simulation and Alerts:** Simulates equipment readings and generates alerts when abnormal readings are detected.

## 3. System Users and Their Responsibilities

The system supports three main user roles:

- **Technician:** Submits maintenance requests, views assigned work orders, and updates maintenance progress.
- **Supervisor:** Reviews maintenance requests, assigns work orders, and monitors maintenance activities.
- **Administrator:** Manages users, facilities, equipment, and system information.

## 4. Data Management

The system will use a database to store and manage its information.

The main data entities include:

- User
- Facility
- Equipment
- Maintenance Request
- Work Order
- Preventive Maintenance Schedule
- Spare Part
- Maintenance Record
- Sensor Reading
- Alert

The relationships between these entities will be represented using an Entity Relationship Diagram (ERD).

## 5. System Interactions and Workflows

The main system workflow is as follows:

1. A technician submits a maintenance request for equipment.
2. A supervisor reviews the request and approves or rejects it.
3. If approved, a work order is created and assigned to a technician.
4. The technician performs the maintenance task and updates its progress.
5. The supervisor reviews the completed work.
6. The system stores the maintenance details in the equipment's maintenance history.

Additionally, the system supports preventive maintenance scheduling and simulated sensor alerts.

## 6. Security Considerations

The system will include basic security measures:

- User authentication.
- Role-based access control.
- Input validation.
- Restricting unauthorized access to system operations.

## 7. Deployment Overview

The system will be developed as a web-based application accessed through a web browser.

The application will communicate with the database to store and retrieve information.

The final deployment structure will be documented after selecting the technology stack.

## 8. Architecture and UML Diagrams

The system design will be represented using the following diagrams:

### System Context and Architecture
- C4 Level 1 – System Context Diagram.
- C4 Level 2 – Container Diagram.
- High-Level Component Diagram.
- Deployment Diagram, where applicable.

### Interaction Modeling
- Use Case Diagram.
- Use Case Descriptions for important use cases.
- Sequence Diagrams for important system interactions.

### Structural Modeling
- Class Diagram showing the main system classes, attributes, operations, and relationships.

### Behavioral and Data Modeling
- Activity Diagram for the maintenance request and work order workflow.
- State Diagram for the work order lifecycle.
- Entity Relationship Diagram (ERD) for database relationships.

The editable diagram source files will be stored in the `/uml/` directory, and their rendered versions will be stored in `/rendered/`.

## 9. Technology Decisions

The programming languages, frameworks, database management system, and deployment tools have not yet been finalized.

Technology selection will be based on project requirements, implementation complexity, and the team's capabilities.
