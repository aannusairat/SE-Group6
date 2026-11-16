# Maintenance Management System (MMS) — Requirements

## 1. Introduction

This document defines the functional and non-functional requirements of the Maintenance Management System (MMS).

The requirements describe the expected system behavior, supported user activities, and quality standards. They will guide the system design, implementation, and testing.

## 2. User Roles

The system supports three main roles:

- **Administrator:** Manages users, facility information, equipment, and system-wide information.
- **Supervisor:** Reviews maintenance requests, assigns work orders, and monitors maintenance activities.
- **Technician:** Handles assigned work orders and records maintenance activities.

## 3. Functional Requirements

### 3.1 Authentication and User Management

| ID | Requirement |
|---|---|
| FR-01 | The system shall allow users to log in using their registered credentials. |
| FR-02 | The system shall allow users to log out of their accounts. |
| FR-03 | The system shall restrict access to system functions according to the user's assigned role. |
| FR-04 | The administrator shall be able to create, update, and deactivate user accounts. |

### 3.2 Facility and Equipment Management

| ID | Requirement |
|---|---|
| FR-05 | The administrator shall be able to manage the information of the facility supported by the system. |
| FR-06 | The administrator shall be able to register equipment and associate it with the facility. |
| FR-07 | The administrator shall be able to update equipment information. |
| FR-08 | Authorized users shall be able to view equipment details and its current maintenance status. |

### 3.3 Maintenance Request Management

| ID | Requirement |
|---|---|
| FR-09 | The technician shall be able to submit a maintenance request for registered equipment. |
| FR-10 | The system shall store the request description, submission date, equipment, and request status. |
| FR-11 | The supervisor shall be able to view submitted maintenance requests. |
| FR-12 | The supervisor shall be able to approve or reject maintenance requests. |
| FR-13 | The system shall allow users to view the status of maintenance requests according to their permissions. |

### 3.4 Work Order Management

| ID | Requirement |
|---|---|
| FR-14 | The supervisor shall be able to create work orders for approved maintenance requests. |
| FR-15 | The supervisor shall be able to assign work orders to technicians. |
| FR-16 | The supervisor shall be able to set the priority of a work order. |
| FR-17 | The technician shall be able to view work orders assigned to them. |
| FR-18 | The technician shall be able to update the progress and status of assigned work orders. |
| FR-19 | The technician shall be able to record the maintenance description and completion time when completing a work order. |
| FR-20 | The supervisor shall be able to review completed work orders. |

### 3.5 Preventive Maintenance

| ID | Requirement |
|---|---|
| FR-21 | Authorized users shall be able to create preventive maintenance schedules for equipment. |
| FR-22 | The system shall store the maintenance frequency and next scheduled maintenance date. |
| FR-23 | The system shall display upcoming preventive maintenance activities. |
| FR-24 | Authorized users shall be able to create work orders based on scheduled preventive maintenance activities. |

### 3.6 Spare Parts and Maintenance Costs

| ID | Requirement |
|---|---|
| FR-25 | Authorized users shall be able to register and update spare part information. |
| FR-26 | The system shall allow technicians to record the spare parts and quantities used during maintenance. |
| FR-27 | The system shall store maintenance costs associated with completed work orders. |

### 3.7 Maintenance History and Reports

| ID | Requirement |
|---|---|
| FR-28 | The system shall maintain a history of maintenance activities for each equipment item. |
| FR-29 | Authorized users shall be able to view equipment maintenance history. |
| FR-30 | The system shall provide reports about maintenance activities and equipment status. |
| FR-31 | The system shall provide information about equipment downtime and maintenance costs. |
| FR-32 | The system shall record and report the response time for maintenance requests. |
| FR-33 | The system shall record equipment downtime during corrective maintenance activities. |

### 3.8 Simulated IoT Monitoring

| ID | Requirement |
|---|---|
| FR-34 | The system shall support simulated sensor readings for registered equipment. |
| FR-35 | The system shall compare simulated readings against predefined thresholds. |
| FR-36 | The system shall generate an alert when a simulated reading exceeds its configured threshold, including the affected equipment and reading. |
| FR-37 | Authorized users shall be able to view generated sensor alerts. |

### 3.9 Dashboard

| ID | Requirement |
|---|---|
| FR-38 | The system shall provide a dashboard displaying an overview of maintenance operations. |
| FR-39 | The dashboard shall display relevant information such as equipment status, pending requests, work orders, and maintenance activities. |

## 4. Non-Functional Requirements

### 4.1 Security

| ID | Requirement |
|---|---|
| NFR-01 | The system shall require authentication before users can access protected functions. |
| NFR-02 | The system shall enforce role-based access control. |
| NFR-03 | User passwords shall be stored securely using password hashing rather than plain text. |

### 4.2 Performance

| ID | Requirement |
|---|---|
| NFR-04 | Under the team's defined normal test conditions, common operations such as viewing equipment and maintenance requests shall respond within 3 seconds. |
| NFR-05 | The system shall support multiple users accessing the application concurrently without losing data consistency. |

### 4.3 Usability

| ID | Requirement |
|---|---|
| NFR-06 | The system shall provide a clear and consistent user interface. |
| NFR-07 | The system shall provide navigation and functions appropriate to each user's role. |
| NFR-08 | The system shall display clear confirmation or error messages when users perform important operations. |

### 4.4 Reliability and Data Integrity

| ID | Requirement |
|---|---|
| NFR-09 | The system shall validate user input before saving information. |
| NFR-10 | The system shall preserve data consistency when maintenance requests and work orders are updated. |
| NFR-11 | The system shall prevent unauthorized users from modifying restricted information. |

### 4.5 Maintainability

| ID | Requirement |
|---|---|
| NFR-12 | The application shall be organized into understandable and maintainable modules. |
| NFR-13 | The system shall use clear documentation to support future maintenance and development. |

## 5. Business Rules

The system shall follow these initial business rules:

- **BR-01:** Every equipment item must be associated with the registered facility.
- **BR-02:** Every user must have an assigned system role.
- **BR-03:** Only supervisors can approve or reject maintenance requests.
- **BR-04:** Work orders must be assigned to a registered technician.
- **BR-05:** Technicians can update only work orders assigned to them.
- **BR-06:** Completed maintenance activities must be recorded in the equipment maintenance history.
- **BR-07:** Sensor alerts are generated when readings exceed configured thresholds.
- **BR-08:** A work order can only be marked as completed after the technician records the maintenance details.

## 6. Requirement Priorities

Requirements will be prioritized during incremental development:

- **High:** Essential functionality required for the core system.
- **Medium:** Important supporting functionality.
- **Low:** Additional functionality that can be implemented after the core system.

The final priority and version assignment of each requirement will be documented in the incremental development plan.

## 7. Notes

This is the initial requirements specification. Requirements may be refined during design and development following team reviews and feedback.

Any approved changes must be reflected in the requirements document and the traceability matrix.