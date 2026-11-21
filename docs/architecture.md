# System Architecture – Maintenance Management System (MMS)

## 1. Architecture Overview

The Maintenance Management System (MMS) will be developed as a web-based application.

The system will follow a Three-Tier Architecture, consisting of three main layers:

- **Presentation Layer:** Provides the user interface through which technicians, supervisors, and administrators interact with the system.
- **Application Layer:** Handles the system's business logic, processes user requests, and manages system operations. It contains the main system modules.
- **Data Layer:** Handles data access and stores and retrieves the system's information from the database.

This architecture separates the user interface, application logic, and data management, making the system easier to maintain and develop.

The system will initially support a single facility.

An external IoT Simulator will generate simulated
sensor readings and send them to the MMS Application
Layer. The MMS will process these readings, evaluate
predefined thresholds, and generate alerts when
necessary.

## 2. Main System Components

The system consists of the following main components, which are implemented as modules within the Application Layer:

1. **User Management:** Handles user accounts, authentication, and user roles.
2. **Facility and Equipment Management:** Manages the information of the supported facility and its equipment.
3. **Maintenance Request Management:** Allows technicians to submit maintenance requests and supervisors to review them.
4. **Work Order Management:** Allows supervisors to assign maintenance tasks and track their progress.
5. **Preventive Maintenance:** Manages scheduled maintenance activities and related work orders.
6. **Spare Parts and Maintenance Cost Management:** Records spare parts and costs associated with maintenance activities.
7. **Maintenance History:** Maintains records of completed maintenance activities for each piece of equipment.
8. **Reports and Dashboard:** Displays equipment status, maintenance history, costs, downtime, response time, and maintenance activities.
9. **Sensor Reading and Alert Processing:** Receives simulated sensor readings from the external IoT Simulator, evaluates them against configured thresholds, and generates alerts when thresholds are exceeded.

## 3. System Users and Their Responsibilities

The system supports three main user roles:

- **Technician:** Submits maintenance requests, views assigned work orders, updates maintenance progress, and records spare parts and maintenance details.
- **Supervisor:** Reviews maintenance requests, approves or rejects them, assigns work orders, and monitors maintenance activities.
- **Administrator:** Manages users, facility and equipment information, and monitors system reports and dashboards.

## 4. Data Management

The system will use a centralized database to store and manage its information.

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

Each equipment item belongs to the registered facility. Maintenance requests are associated with equipment and store information such as the request description, submission date, and status.

Approved maintenance requests can lead to work orders. Work orders are assigned to technicians and record maintenance activities, including the spare parts used and associated costs.

Maintenance records are linked to the relevant equipment and work orders to maintain the equipment's maintenance history.

Preventive maintenance schedules are associated with equipment and contain information such as maintenance frequency and the next scheduled maintenance date.

Sensor readings are associated with equipment. The system uses predefined thresholds to evaluate simulated readings and generates alerts when those thresholds are exceeded.

The relationships between these entities will be represented using an Entity Relationship Diagram (ERD).

## 5. System Interactions and Workflows

The main corrective maintenance workflow is as follows:

1. A technician submits a maintenance request for equipment.
2. A supervisor reviews the request and approves or rejects it.
3. If approved, a work order is created and assigned to a technician.
4. The technician performs the maintenance task and updates its progress.
5. The technician records the maintenance details and completion time.
6. The supervisor reviews the completed work.
7. The system stores the maintenance details in the equipment's maintenance history.

Additionally, the system supports preventive maintenance scheduling, where work orders can be created based on scheduled maintenance activities.

The external IoT Simulator generates and sends simulated sensor readings to the MMS independently of the maintenance request workflow. The MMS receives and processes these readings, evaluates them against predefined thresholds, and generates alerts when the configured thresholds are exceeded.

## 6. Security Considerations

The system will include the following basic security measures:

- User authentication.
- Role-based access control.
- Secure password hashing.
- Input validation.
- Restricting unauthorized access to system operations.

## 7. Deployment Overview

The system will be developed as a web-based application accessed through a web browser.

The application will communicate with the database to store and retrieve information.

The final deployment structure will be documented after selecting the technology stack.

## 8. Architecture and UML Diagrams

The system design will be represented using the following diagrams:

### 8.1 System Context and Architecture

- C4 Level 1 – System Context Diagram.
- C4 Level 2 – Container Diagram.
- High-Level Component Diagram.
- Deployment Diagram, where applicable.

### 8.2 Interaction Modeling

- Use Case Diagram.
- Use Case Descriptions for important use cases.
- Sequence Diagrams for important system interactions.

### 8.3 Structural Modeling

- Class Diagram showing the main system classes, attributes, operations, and relationships.

### 8.4 Behavioral and Data Modeling

- Activity Diagram for the maintenance request and work order workflow.
- State Diagram for the work order lifecycle.
- Entity Relationship Diagram (ERD) for database relationships.

The editable diagram source files will be stored in the `/uml/` directory, and their rendered versions will be stored in the `/uml/rendered/` directory.

## 9. Technology Decisions

The programming languages, frameworks, database management system, and deployment tools have not yet been finalized.

Technology selection will be based on project requirements, implementation complexity, and the team's capabilities.