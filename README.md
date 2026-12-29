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
| `testing.md` | Documents the testing approach and results. |
| `report.md` | Contains the final project report source. |

---

### 4.3 Run the foundation locally

Use Windows PowerShell from the repository root. Install the .NET 10 SDK and Node.js 24 with npm 11. Verified with SDK 10.0.405, Node.js 24.19.0 and npm 11.17.0. Restore from NuGet and npm, build, test and apply the migration.

```powershell
dotnet tool restore
dotnet restore MMS.slnx
dotnet build MMS.slnx --no-restore
dotnet test MMS.slnx --no-build
dotnet ef database update --project src/backend --no-build
npm.cmd --prefix src/frontend ci
npm.cmd --prefix src/frontend run build
dotnet dev-certs https --export-path src/frontend/localhost.pem --format PEM
```

The EF migration creates the database directory and one sample facility in `%LOCALAPPDATA%\MMS\mms.db`. For a custom database, set `$env:Database__Path` to an absolute file path in both the migration and API shells. The API opens an existing database. A missing file returns 503 without creating it. The certificate command exports only the public certificate. Keep the file local.

Start the API in one terminal.

```powershell
dotnet run --project src/backend --no-build --launch-profile Mms.Api
```

Start Vite in another terminal. Node uses the public certificate to validate the local HTTPS API.

```powershell
$env:NODE_EXTRA_CA_CERTS = (Resolve-Path src/frontend/localhost.pem).Path
npm.cmd --prefix src/frontend run dev
```

Open [the status page](http://localhost:5173/). The browser calls [the proxied health endpoint](http://localhost:5173/api/health). Expect HTTP 200 and `{"status":"healthy"}` when the facility is readable. For HTTP 503, check the database path and migration. For a proxy TLS error, export the current development certificate and restart Vite. Stop each terminal with Ctrl+C.

The development API provides [OpenAPI JSON](https://localhost:7180/openapi/v1.json). Direct browser access requires a trusted local development certificate. The Vite HTTP page is for the local health demonstration. Use a single HTTPS origin for authenticated deployment. See [security](docs/security.md) and [test evidence](docs/testing.md).

## 5. Incremental Development

The MMS will be developed through design checkpoints and functional increments, following **Semantic Versioning (MAJOR.MINOR.PATCH)**.

### 5.1 Design history

| Tags | Commit | Scope |
|---|---|---|
| `v0.1.0-design`, `v0.2.0-design` | `4abb786` | Initial architecture and interaction design |
| `v0.2.1-design`, `v0.3.0-design` | `465ca8b` | Documentation fixes and structural milestone |
| `v0.4.0-design` | `66baca2` | Complete revised requirements, design and traceability |

The first working release target is `v0.1.0` after student review and merge. The five existing tags mark design checkpoints. `v0.4.0-design` is the baseline for the whole system. The foundation provides the status page, API, database initialization and tests. See the [review and regression evidence](docs/refactoring_log.md) and the [increment plan](docs/incremental_development_plan.md) for the remaining work.

## 6. Contributions

The team will confirm responsibilities and reconcile author aliases during student review. Run `git shortlog -sn HEAD` for commit counts by Git author. See the [AI development log](docs/ai_development_log.md) for task and review records.
