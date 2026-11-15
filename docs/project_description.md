# Maintenance Management System (MMS)

## 1. Project Overview

The Maintenance Management System (MMS) is a web-based application designed to help companies manage and organize their equipment maintenance activities within a single facility.

The system provides a centralized platform for managing equipment, maintenance requests, work orders, technicians, spare parts, maintenance schedules, and maintenance records.

It supports both preventive and corrective maintenance and provides dashboards and reports to help management monitor maintenance operations.

## 2. Problem Statement

Companies manage different types of equipment, maintenance requests, and maintenance activities.

When these activities are handled manually or through disconnected systems, several problems can occur, including:
- Difficulty tracking equipment and its maintenance history.
- Delays in handling maintenance requests.
- Poor coordination between technicians and supervisors.
- Difficulty assigning and monitoring work orders.
- Limited visibility into maintenance costs and equipment downtime.
- Difficulty identifying equipment that requires preventive maintenance.

The MMS aims to address these problems by providing a centralized system that improves maintenance organization, coordination, and monitoring.

## 3. Project Objectives

The main objectives of the system are to:

1. Centralize equipment information within the facility.
2. Allow users to submit and manage maintenance requests.
3. Enable supervisors to create and assign work orders to technicians.
4. Track the progress and completion of maintenance activities.
5. Support preventive maintenance scheduling.
6. Manage spare parts and maintenance costs.
7. Maintain equipment maintenance history.
8. Monitor simulated sensor readings and generate alerts when predefined thresholds are exceeded.
9. Provide dashboards and reports to monitor equipment status, maintenance activities, downtime, response time, and repair costs.

## 4. Project Scope

### 4.1 Included Features

The system will include:

- User authentication and role-based access control.
- Equipment management within a single facility.
- Maintenance request submission and management.
- Work order creation, assignment, and tracking.
- Preventive maintenance scheduling.
- Spare parts and maintenance cost management.
- Equipment maintenance history.
- Maintenance reports and dashboards.
- Simulated IoT sensor readings and alerts.

### 4.2 Excluded Features

The following features are outside the initial project scope:

- Integration with physical IoT hardware.
- Mobile application development.
- Automatic purchasing of spare parts.
- Integration with external ERP systems.
- GPS-based technician tracking.
- Machine learning-based equipment failure prediction.

## 5. System Users

The system will support three main user roles.

### 5.1 Technician

Technicians will be able to:
- View assigned work orders.
- Update maintenance progress.
- Record completed maintenance activities.
- Report used spare parts and repair costs.
- View relevant equipment information.
- Submit maintenance requests.

### 5.2 Supervisor

Supervisors will be able to:
- Review maintenance requests.
- Approve or reject maintenance requests.
- Assign work orders to technicians.
- Set maintenance priorities.
- Monitor technician activities.
- Review completed work orders.

### 5.3 Administrator

Administrators will be able to:
- Manage system users and roles.
- Manage facility information.
- Manage equipment information.
- Monitor overall maintenance operations.
- Access system dashboards and reports.

## 6. Initial Assumptions

The project will be developed based on the following assumptions:

1. The system will initially support one facility.
2. Equipment information is already available and can be registered in the system.
3. Each system user has an individual account.
4. Users have permissions based on their assigned roles.
5. Supervisors are responsible for assigning work orders.
6. Preventive maintenance schedules can be configured by authorized users.
7. IoT readings will be simulated rather than collected from physical sensors.
8. The system will use a centralized database to store information.

## 7. Expected Outcome

The expected outcome is a functional web-based Maintenance Management System that allows a company to manage equipment and maintenance activities within a single facility.

The system should demonstrate equipment management, maintenance request handling, work order workflows, preventive maintenance scheduling, maintenance history, reporting, and simulated sensor alerts.

The final application will provide a centralized environment that improves the organization, tracking, and monitoring of maintenance operations.