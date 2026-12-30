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

The **Maintenance Management System (MMS)** is a database-driven web application designed to manage equipment and maintenance operations within a single facility.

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
| Programming Language | C# (.NET 10), TypeScript |
| Database | SQLite, EF Core 10 |
| Web Framework | ASP.NET Core Web API, React 19, Vite, Bootstrap 5 |
| Security and tests | Cookie authentication, Identity password hashing, xUnit, OpenAPI |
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
| `uml/rendered/` | Exported diagrams in PNG, SVG, or PDF formats. |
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
| `use_case_descriptions.md` | Describes the main flows and alternatives of each use case. |
| `data_model.md` | Defines the tables, constraints, and staged migrations. |
| `security.md` | Documents the access rules and security controls. |
| `enhancement_checklist.md` | Lists the approved enhancements and decisions with their status. |
| `refactoring_log.md` | Records defects, corrections, and refactoring. |
| `design_system.md` | Describes the interface style, components, and page patterns. |
| `testing.md` | Documents the testing approach and results. |
| `report.md` | Contains the final project report source. |

---

### 4.3 Run MMS locally

Use Windows PowerShell from the repository root. Install the .NET 10 SDK and Node.js 24 with npm 11. Verified with SDK 10.0.405, Node.js 24.19.0 and npm 11.17.0. Restore from NuGet and npm, build, test and apply the migration.

```powershell
dotnet tool restore
dotnet restore MMS.slnx
dotnet build MMS.slnx --no-restore
dotnet test MMS.slnx --no-build
dotnet ef database update --project src/backend --no-build
npm.cmd --prefix src/frontend ci
npm.cmd --prefix src/frontend run build
```

The migrations create or upgrade `%LOCALAPPDATA%\MMS\mms.db` with one sample facility and empty `USERS`, `EQUIPMENT` and `MAINTENANCE_REQUEST` tables on a fresh install. `AddMaintenanceRequests` upgrades v0.3.0 with request history, retaining the facility, users and equipment. To override the path, set `$env:Database__Path` to an absolute file path in the migration, bootstrap and API shells. `AddReliabilityControls` adds record versions and submission IDs. `AddProfiles` adds the facility, user and equipment profile fields. `AddActivityLog` adds the `ACTIVITY_LOG` table and moves existing request decisions into it. `AddWorkOrders` adds the work order tables and extends the log. The API opens an existing database. Health returns 503 for a missing file.

#### Back up before upgrading

`AddProfiles` rebuilds SQLite tables. If it is interrupted, the database can be left partly upgraded. `AddActivityLog` and `AddWorkOrders` each run in one transaction. `AddActivityLog` stops without changes if an existing decision is incomplete. Stop the API, then copy the database and any `-wal` and `-shm` files beside it.

```powershell
$mmsDb = if ($env:Database__Path) { $env:Database__Path } else { Join-Path $env:LOCALAPPDATA "MMS\mms.db" }
$mmsBackup = Join-Path (Split-Path $mmsDb) ("backup-" + (Get-Date -Format "yyyyMMdd-HHmmss"))
New-Item -ItemType Directory $mmsBackup
Copy-Item "$mmsDb*" $mmsBackup
```

To restore, keep the API stopped, move the failed database files aside and copy every file from the backup folder to the original location.

#### Create the first administrator

For a fresh database, run once after migration, with the API stopped. Existing v0.2.0 installations can sign in with their existing accounts. The command accepts process-local configuration and exits. It requires an empty `USERS` table. Choose a unique email and a password of 12–128 characters. Use a private terminal and keep the password out of command history.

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

A successful command prints `Administrator created.` and exits with code 0. A repeat or invalid configuration exits with code 1. The API rejects a demotion or deactivation that would leave no active Administrator. Assign another active Administrator first.

#### Start the HTTPS application

Use a private local directory outside the repository. The following exports the development certificate and an unencrypted private key for Vite. Protect the directory with user-only permissions and remove the export after use. Trust only your own local development certificate.

```powershell
dotnet dev-certs https --trust
$mmsCertDir = Join-Path $env:LOCALAPPDATA "MMS\tls"
New-Item -ItemType Directory -Force $mmsCertDir
$env:MMS_DEV_CERT = Join-Path $mmsCertDir "localhost.pem"
dotnet dev-certs https --export-path $env:MMS_DEV_CERT --format PEM --no-password
$env:NODE_EXTRA_CA_CERTS = $env:MMS_DEV_CERT
```

Start the API in a second terminal from the repo root.

```powershell
dotnet run --project src/backend --no-build --launch-profile Mms.Api
```

In the terminal with the certificate variables, start Vite.

```powershell
npm.cmd --prefix src/frontend run dev
```

Open [MMS](https://localhost:5173/) and sign in. Each role starts on its main page.

| Role | Starts on | Can do |
|---|---|---|
| Administrator | Equipment | Register and edit equipment, manage users and the facility, and search recorded changes in the Activity log |
| Supervisor | Maintenance requests | Approve, reject with a reason or reopen a request, create, reassign and review work orders, and view equipment |
| Technician | My work orders | Start and complete assigned work orders, submit a request for registered equipment, follow its decisions, and view equipment |

- Click a total above a list to filter by that status. Lists show 10 records per page, or 25 or 50.
- MMS generates each asset tag at registration. The tag never changes.
- Request details show every decision. If two supervisors act on the same request, the second sees the saved decision.
- Create a work order from an approved request. The request can then no longer be reopened. Reassign the open orders of a technician before deactivating the account.
- Every user can view their profile and change their password from the profile menu. A password change ends all their sessions.
- Sign out from the sidebar or the profile menu.

Stop both processes with Ctrl+C. To see the interface with sample records instead of your own database, use the [visual review script](tests/README.md#review-the-interface).

[System status](https://localhost:5173/status) checks [health](https://localhost:5173/api/health). Expect HTTP 200 and `{"status":"healthy"}` when the facility is readable. Check the database path and migration for 503. For a TLS error, verify both certificate paths, re-export the current development certificate and restart Vite. Without `MMS_DEV_CERT`, the [HTTP status page](http://localhost:5173/status) supports the Foundation health demonstration only. The development API exposes [OpenAPI JSON](https://localhost:7180/openapi/v1.json).

See [contributing](CONTRIBUTING.md), [security](docs/security.md) and [verification](docs/testing.md).

## 5. Incremental Development

The MMS will be developed through design checkpoints and functional increments, following **Semantic Versioning (MAJOR.MINOR.PATCH)**.

### 5.1 Design history

| Tags | Commit | Scope |
|---|---|---|
| `v0.1.0-design`, `v0.2.0-design` | `4abb786` | Initial architecture and interaction design |
| `v0.2.1-design`, `v0.3.0-design` | `465ca8b` | Documentation fixes and structural milestone |
| `v0.4.0-design` | `66baca2` | Complete revised requirements, design and traceability |

The working releases are v0.1.0 foundation, v0.2.0 authentication and accounts, v0.3.0 facility and equipment, and v0.4.0 requests (PR #5, merge `0bb1382`). The [approved enhancements](docs/enhancement_checklist.md) in Batches 1 to 5 form the v0.4.1 baseline (PR #6, merge `91ad913`). Setup above describes the current branch, which adds v0.5.0 work orders. v0.5.0 awaits student review. Manual acceptance of Batches 3 to 5 and v0.5.0 is pending.

## 6. Contributions

The team will confirm responsibilities and reconcile author aliases during student review. Run `git shortlog -sn HEAD` for commit counts by Git author. See the [AI development log](docs/ai_development_log.md) for task and review records.
