# Maintenance Management System (MMS)

---

## 1. Group Information

### Project Details

| Item | Information |
|---|---|
| **Group Number** | 6 |
| **Case-Study Title** | Maintenance Management System (MMS) |
| **Course** | Software Engineering |
| **Instructor** | Dr. Samer ElKababji |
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

The **Maintenance Management System (MMS)** is a database-driven web application designed to manage equipment and maintenance operations within a single facility.

The system supports preventive and corrective maintenance through maintenance requests, work orders, spare parts management, maintenance history, operational reports, and internally simulated IoT sensor alerts.

### 2.2 Functions

MMS is a web application with a dashboard. Administrators, supervisors, and technicians use it to manage equipment and maintenance. It provides:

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
| Programming Language | C# (.NET 10), TypeScript |
| Database | SQLite, EF Core 10 |
| Web Framework | ASP.NET Core Web API, React 19, Vite, Bootstrap 5 |
| Security | Cookie authentication, Identity password hashing |
| Tests | xUnit, Playwright |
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
| **Use Case Diagrams:** [overall](uml/Use%20Case%20Diagram/UCD01_overall.drawio), [planning](uml/Use%20Case%20Diagram/UCD02_maintenance_planning.drawio), [execution](uml/Use%20Case%20Diagram/UCD03_maintenance_execution.drawio) | Represent the functions available to each actor. |
| **Sequence Diagrams:** [authentication](uml/Sequence%20Diagram/SD01_authentication.drawio), [corrective maintenance](uml/Sequence%20Diagram/SD02_corrective_maintenance.drawio), [preventive maintenance](uml/Sequence%20Diagram/SD03_preventive_maintenance.drawio), [work order execution](uml/Sequence%20Diagram/SD04_work_order_execution.drawio), [IoT monitoring](uml/Sequence%20Diagram/SD05_internal_iot_monitoring.drawio), [administration](uml/Sequence%20Diagram/SD06_administration.drawio), [reporting](uml/Sequence%20Diagram/SD07_reporting.drawio) | Illustrate interactions between actors and system components in important scenarios. |
| **Activity Diagrams:** [corrective maintenance](uml/Activity%20Diagram/AD01_corrective_maintenance.drawio), [preventive maintenance](uml/Activity%20Diagram/AD02_preventive_maintenance.drawio), [work order execution](uml/Activity%20Diagram/AD03_work_order_execution.drawio), [IoT monitoring](uml/Activity%20Diagram/AD04_internal_iot_monitoring.drawio) | Represent the workflows with their activities and decisions. |
| **Class Diagrams:** [domain model](uml/Class%20Diagram/CD01_domain_model.drawio), [application services](uml/Class%20Diagram/CD02_application_services.drawio) | Describe the domain classes and application service operations. |
| **[ERD](uml/ERD/erd_diagram.drawio)** | Defines the normalized relational data model. |

Every diagram also has an [SVG version](uml/rendered/README.md).

---

## 4. Repository Structure

The repository is organized to separate application source code, documentation, diagrams, tests, and development evidence.

### 4.1 Main Repository Structure

| Directory / File | Purpose |
|---|---|
| `README.md` | Project overview and repository documentation. |
| `docs/` | Project documentation and engineering records. |
| `uml/` | Editable UML and architecture diagram source files. |
| `uml/rendered/` | SVG exports of every diagram. |
| `src/` | Application source code. |
| `tests/` | Unit, integration, and system tests. |
| `data/` | Description of the synthetic sample data. |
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
| `use_case_descriptions.md` | Describes the main flows and alternatives of each use case. |
| `data_model.md` | Defines the tables, constraints, and staged migrations. |
| `security.md` | Documents the access rules and security controls. |
| `enhancement_checklist.md` | Lists the approved enhancements and decisions with their status. |
| `refactoring_log.md` | Records defects, corrections, and refactoring. |
| `design_system.md` | Describes the interface style, components, and page patterns. |
| `testing.md` | Documents the testing approach and results. |

---

### 4.3 Run MMS locally

Run every command in Windows PowerShell from the repository root.

**Prerequisites:** Git, .NET 10 SDK, and Node.js 24 with npm 11. The [browser tests](tests/README.md#run-the-browser-tests) also need Google Chrome.

#### First-time setup

```powershell
dotnet tool restore
dotnet restore MMS.slnx
npm.cmd --prefix src/frontend ci

$mmsCertDir = Join-Path $env:LOCALAPPDATA "MMS\tls"
New-Item -ItemType Directory -Force $mmsCertDir
icacls $mmsCertDir /inheritance:r /grant:r "$(whoami):(OI)(CI)F"
dotnet dev-certs https --trust
dotnet dev-certs https --export-path "$mmsCertDir\localhost.pem" --format PEM --no-password
icacls $mmsCertDir
icacls "$mmsCertDir\*"
```

The export includes an unencrypted private key, `localhost.key`. The first `icacls` command limits the folder to the signed-in Windows account. The last two must list only that account for the folder and both files. Trust only your own development certificate, never share the folder, and delete it when you stop working on MMS.

#### Quick Start

Use this for development checks and manual testing. It fills a new isolated database with sample records and never opens your development database.

1. Start MMS:

   ```powershell
   powershell -ExecutionPolicy Bypass -File tests/visual-review/start.ps1
   ```

2. Wait for the line `Password:   stored in <path>`.
3. In a second terminal, read the password from that exact path:

   ```powershell
   Get-Content "<path>"
   ```

4. Open [MMS](https://localhost:5173/) and sign in. All three accounts share that password.

   | Role | Email | Starts on |
   |---|---|---|
   | Administrator | admin@mms.example | Dashboard |
   | Supervisor | supervisor@mms.example | Dashboard |
   | Technician | technician@mms.example | My work orders |

5. Press Ctrl+C in the first terminal to stop MMS.

Each start creates another database and password. To reopen one, see [review the interface](tests/README.md#review-the-interface). Never commit passwords, certificates or database files.

#### Persistent development database

Use this to keep your own data between sessions. The default file is `%LOCALAPPDATA%\MMS\mms.db`. For another file, set `$env:Database__Path` to the same absolute path in every terminal used below.

1. Stop the API and [back up](#back-up-before-upgrading) an existing database.
2. Build MMS, then create or upgrade the database:

   ```powershell
   dotnet build MMS.slnx
   dotnet ef database update --project src/backend --no-build
   ```

3. For a new database, [create the first administrator](#create-the-first-administrator).
4. [Start the application](#start-the-https-application).

#### Back up before upgrading

An interrupted `AddProfiles` migration can leave the database partly upgraded, so always keep a copy. With the API stopped, copy the database and any `-wal` and `-shm` files beside it:

```powershell
$mmsDb = if ($env:Database__Path) { $env:Database__Path } else { Join-Path $env:LOCALAPPDATA "MMS\mms.db" }
$mmsBackup = Join-Path (Split-Path $mmsDb) ("backup-" + (Get-Date -Format "yyyyMMdd-HHmmss"))
New-Item -ItemType Directory $mmsBackup
Copy-Item "$mmsDb*" $mmsBackup
```

To restore, keep the API stopped, move the failed database files aside and copy every file from the backup folder to the original location.

#### Create the first administrator

Run this once on a migrated database without users, with the API stopped. Choose a password of 12–128 characters. The prompt keeps it out of the command history.

```powershell
$env:Bootstrap__FullName = Read-Host "Administrator name"
$env:Bootstrap__Email = Read-Host "Administrator email"
$mmsSecret = Read-Host "Administrator password" -AsSecureString
try {
    $env:Bootstrap__Password = [Net.NetworkCredential]::new("", $mmsSecret).Password
    dotnet run --project src/backend --no-build --no-launch-profile -- --bootstrap-admin
} finally {
    Remove-Item Env:Bootstrap__FullName, Env:Bootstrap__Email, Env:Bootstrap__Password -ErrorAction SilentlyContinue
    $mmsSecret.Dispose()
}
```

Success prints `Administrator created.` and exits with code 0. Invalid values or existing users exit with code 1.

#### Set up the simulated sensors

Run this after the equipment exists. It adds the sensors listed in [config/sensors.json](config/sensors.json) and prints how many it added. First check that the asset tags match your equipment. The thresholds are [simulation values, not safety limits](config/README.md#sample-thresholds).

```powershell
dotnet run --project src/backend --no-build --no-launch-profile -- --setup-sensors
```

You can run it again at any time. It keeps existing sensors and readings and skips tags without equipment. After changing the file, build MMS first. The running API then stores one reading per sensor every minute. To change that, set `$env:Monitoring__IntervalSeconds` before starting the API. Zero turns the simulation off.

#### Start the HTTPS application

Start the API in one terminal:

```powershell
dotnet run --project src/backend --no-build --launch-profile Mms.Api
```

Start the interface in another:

```powershell
$env:MMS_DEV_CERT = Join-Path $env:LOCALAPPDATA "MMS\tls\localhost.pem"
$env:NODE_EXTRA_CA_CERTS = $env:MMS_DEV_CERT
npm.cmd --prefix src/frontend run dev
```

Open [MMS](https://localhost:5173/) and sign in. Press Ctrl+C in both terminals to stop.

#### Troubleshooting

- **Port in use:** stop the other MMS instance. MMS needs ports 5173 and 7180.
- **Database problem:** open the [health check](https://localhost:7180/api/health). It returns 200 when MMS can read the facility. For 503, check the database path and apply the migrations.
- **Certificate error:** repeat both `dotnet dev-certs` commands and restart MMS.

See [contributing](CONTRIBUTING.md), [security](docs/security.md) and [testing](docs/testing.md).

---

## 5. Incremental Development

MMS was developed in design checkpoints and functional increments, following **Semantic Versioning (MAJOR.MINOR.PATCH)**.

### 5.1 Design history

| Tags | Commit | Scope |
|---|---|---|
| `v0.1.0-design`, `v0.2.0-design` | `4abb786` | Initial architecture and interaction design |
| `v0.2.1-design`, `v0.3.0-design` | `465ca8b` | Documentation fixes and structural milestone |
| `v0.4.0-design` | `66baca2` | Complete revised requirements, design and traceability |

### 5.2 Working releases

| Version | Pull request and merge | Scope |
|---|---|---|
| v0.1.0 | PR #2, `e12993e` | Application foundation |
| v0.2.0 | PR #3, `f391a2b` | Authentication and accounts |
| v0.3.0 | PR #4, `ba3782e` | Facility and equipment |
| v0.4.0 | PR #5, `0bb1382` | Maintenance requests |
| v0.4.1 | PR #6, `91ad913` | [Approved enhancements](docs/enhancement_checklist.md), Batches 1 to 5 |
| v0.5.0 | PR #7, `b09499d` | Corrective work orders |
| v0.6.0 | PR #9, `9a622cb` | Preventive maintenance schedules and work orders |
| v0.7.0 | Merge `bfd5177` into `dev` | Spare parts and maintenance costs |
| v0.7.1 | PR #11, `8f90ace` | [Spare parts regression fix](docs/testing.md#v070-browser-regression) |
| v0.8.0 | PR #12, `371d273` and PR #13, `0eab18e` | [Maintenance history, reports and dashboard](docs/testing.md#v080-maintenance-history-reports-and-dashboard) |
| v0.9.0 | PR #14, `1f37b4d` and PR #15, `f0d078c` | [Simulated IoT monitoring](docs/testing.md#v090-simulated-iot-monitoring-and-alerts), the [integration with v0.8.0](docs/testing.md#v080-and-v090-integration) and the [final quality review](docs/testing.md#final-quality-review) |
| v0.9.1 | PR #16, `f27aa9e` | [Interface polish and usability corrections](docs/testing.md#interface-polish-for-v100) |

v1.0.0 is the final integrated release. The previous release, v0.9.1, is at `f27aa9e`. The [release check](docs/testing.md#release-readiness-check) records its evidence and the student reviews and manual checks that are still open.

---

## 6. Contributions

| Student | Git author | Main contributions |
|---|---|---|
| Abdullah Nusairat | Abdullah Nusairat | Repository, first README, project description, requirements and increment plan. First container and sequence diagrams. Spare parts and costs (v0.7.0) |
| Mahmoud Alboom | MQaruoti | First component and use case diagrams. Guides for prompts and tests. History, reports and dashboard (v0.8.0, PR #12 and #13) |
| Abdallah Abujamous | Abdallah Abujamous, AbdallahAbujamous | Revised requirements and design (PR #1). v0.1.0 to v0.5.0 (PR #2 to #8), v0.7.1 (PR #11), v0.9.0 and v0.9.1 (PR #14 to #16). Manual acceptance |
| Zaid Shihab | zaidshihab | First context and activity diagrams. Preventive maintenance (v0.6.0, PR #9) |

The team still has to confirm who used this Git author:

| Git author | Main contributions |
|---|---|
| ASUS | Early documentation structure and the prompts folder, November 2026 |

Both tables follow the commits and pull requests. AI agents wrote the code from the students' briefs, as the [AI development log](docs/ai_development_log.md) records. Run `git shortlog -sn HEAD` for commit counts.
