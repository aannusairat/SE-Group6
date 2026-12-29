# AI Development Log

| Increment / version | Agent task / prompt | Changed modules | Issues / corrections | Student review |
|---|---|---|---|---|
| Requirements revision (untagged) | ChatGPT — [Requirements](../prompts/design-requirements-revision.md) | [Requirements](requirements.md) | Reduced scope to 20 FRs and 9 NFRs; clarified roles, preventive scheduling and internal IoT. | Abdallah Abujamous — scope and scheduling discussed and accepted; final requirements review pending. |
| Use case design (untagged) | ChatGPT — [Use cases](../prompts/design-use-cases.md) | [Three Draw.io diagrams](../uml/Use%20Case%20Diagram/), SVGs, [descriptions](use_case_descriptions.md), [traceability](traceability_matrix.md) | Improved layout and role associations; clarified internal IoT and periodic trigger. All 20 FR mappings checked. | Abdallah Abujamous — approved diagram style and requested IoT clarification. Final local preview pending. |
| Behavioral design (untagged) | ChatGPT — [Sequence diagrams](../prompts/design-sequence-diagrams.md), [activity diagrams](../prompts/design-activity-diagrams.md) | [Five sequence diagrams](../uml/Sequence%20Diagram/), [four activity diagrams](../uml/Activity%20Diagram/), [traceability](traceability_matrix.md) | Aligned core workflows with revised requirements; modeled manual preventive orders, atomic completion and internal IoT. Source XML and SVG previews checked. | Abdallah Abujamous — approved scope; diagram review pending. |
| Structural design (untagged) | ChatGPT — [Class diagram](../prompts/design-class-diagram.md), [ERD](../prompts/design-erd.md) | [Domain and service models](../uml/Class%20Diagram/), [ERD](../uml/ERD/erd_diagram.drawio), [data model](data_model.md), [traceability](traceability_matrix.md) | Reconciled sequence operations, scheduling, atomic completion and internal IoT; normalized persistence and derived calculations. Simplified optional fields, converted class diagrams to Draw.io, and used a shared work order key for the maintenance record. Checked diagram sources and SVG previews. | Abdallah Abujamous — requested sequence/activity alignment and concise Draw.io layout; final review pending. |
| Architecture revision (untagged) | ChatGPT — [Architecture](../prompts/design-architecture.md) | [Architecture](architecture.md), three C4 Draw.io views and SVGs, project description and README | Aligned backend components with the service class model; moved periodic simulation inside the backend and removed the external simulator. | Abdallah Abujamous — approved internal IoT scope and requested Draw.io conversion; final diagram review pending. |
| v0.1.0 working candidate | OpenAI Codex — [Application foundation](../prompts/v0.1.0-application-foundation.md) | [API](../src/backend/), [UI](../src/frontend/), [tests](../tests/Mms.Api.Tests/), [plan](incremental_development_plan.md), [security](security.md), [setup](../README.md) | Compared the complete v0.4.0-design with the plan, corrected obsolete mappings and documented the downtime question. Fixed SQLite directory creation, antiforgery registration, API challenges, test isolation and favicon errors. See [results](testing.md) and [traceability](traceability_matrix.md). | Pending student review and pull request. |
| v0.1.0 foundation review | OpenAI Codex and independent read-only reviewer — [review prompt](../prompts/v0.1.0-foundation-review.md) | [API](../src/backend/), [status page](../src/frontend/src/), [tests](../tests/Mms.Api.Tests/), [guidelines](../AGENTS.md), [review evidence](refactoring_log.md) | Prevented health checks from creating missing paths, isolated SQLite errors, retained keyboard focus and strengthened security checks. Updated plan and traceability. Skills used include `requesting-code-review`, `react-best-practices`, `frontend-testing-debugging`, `systematic-debugging` and `pdf:pdf`. | Student review and pull request pending. |

The earlier entries describe work before tagging. The [plan](incremental_development_plan.md) records the merged design tags.

## v0.2.0 working candidate

| Increment | Agent task | Changed modules | Issues and corrections | Student review |
|---|---|---|---|---|
| v0.2.0 | OpenAI Codex and independent read-only reviewer · [task](../prompts/v0.2.0-authentication-user-management.md) | [API](../src/backend/), [React UI](../src/frontend/src/), [tests](../tests/Mms.Api.Tests/AccountTests.cs), [setup](../README.md), [handoff](../CONTRIBUTING.md) | Compared SD01, UC01, UC02, UC05, CD01, CD02, C4 and ERD against the approved baseline. Resolved NuGet and test logging permissions, fixed five [review findings](refactoring_log.md) and verified [27 tests and two browser widths](testing.md). | Pending student review and pull request |

Skills used were `requesting-code-review`, `react-best-practices`, `frontend-testing-debugging`, `frontend-app-builder` and `systematic-debugging`. The course PDF was read using PDF.js. Image generation supplied a UI reference. The implementation uses native React controls and Bootstrap. Playwright exercised the live application in local Chrome. The only added project dependency is the development-only Node 24 type package for Vite HTTPS configuration.

### v0.2.0 final correction

Codex applied the [student-approved task](../prompts/v0.2.0-authentication-review.md) to BR-02, UC05, CD02, the account service, HTTP conflict response, frontend feedback and tests. Reused the prior independent review and full browser evidence. Skills used for this correction were `react-best-practices`, `frontend-testing-debugging` and `systematic-debugging`. Two failing cases reproduced the defect. The final suite passed 33 cases and the targeted Chrome rerun passed at both widths. See the [compliance matrix](testing.md#original-prompt-compliance-matrix). Final student approval remains pending.

### v0.2.0 student manual smoke test

The student reported overall success. Manual checks covered backend and frontend startup, HTTP sign-in restrictions, HTTPS configuration, migration, invalid and successful administrator bootstrap, login, current account information, user listing, Supervisor and Technician creation, rejection of the last active Administrator’s demotion and deactivation, and clear validation feedback.

Codex recorded the [student’s confirmed scenarios](testing.md#v020-student-manual-smoke-test) in the documentation. Final student approval remains pending.

## v0.3.0 working candidate

Codex implemented the [facility and equipment task](../prompts/v0.3.0-facility-equipment-management.md) on `feature/facility-equipment-management` from `v0.2.0` at `f391a2b`. Compared UC03, UC06, UC07, CD01, CD02 and the ERD with FR-03–FR-05 and BR-01. Added [domain and mapping](../src/backend/Data/MmsDbContext.cs), [administration operations](../src/backend/Services/AdministrationService.Equipment.cs), [controllers](../src/backend/Controllers/), [React pages](../src/frontend/src/) and [integration tests](../tests/Mms.Api.Tests/FacilityEquipmentTests.cs). The [test fixture extraction](refactoring_log.md) reused the authenticated setup.

Skills used were `react-best-practices` and `frontend-testing-debugging`. The first fixture extraction command had a JavaScript quoting error before writing files. The corrected extraction built successfully. Both builds passed, tests increased from 33 to 43, and live Chrome checks passed for all three roles at both widths. [Verification and compliance](testing.md#v030-facility-and-equipment) records the partial performance result. Student manual testing and final approval remain pending.

### v0.3.0 review follow-up

Codex applied the [correction prompt](../prompts/v0.3.0-facility-equipment-review.md) after an independent read-only review using `requesting-code-review`. The correction used `systematic-debugging` and `frontend-testing-debugging`. Eight failing cases reproduced invisible-tag acceptance. Registration validation, UI guidance, the Details accessible name and a Markdown typo were corrected. Both builds passed, the focused suite passed 22 cases and the full suite passed 55. [Targeted browser evidence](testing.md#v030-review-corrections) covers both widths. NFR-04 remains partial. Student manual testing and approval are pending.

### v0.3.0 student manual smoke test

The student confirmed Administrator login, viewing facility information, equipment registration and viewing equipment details. The student deferred the remaining manual checks to v1.0.0 final system testing. Codex recorded the [confirmed and deferred scenarios](testing.md#v030-student-manual-smoke-test) for final verification. The 55 automated passes and independent review findings and corrections remain documented above. Final student approval is pending.

## v0.4.0 maintenance requests candidate

Codex implemented the [prompt](../prompts/v0.4.0-maintenance-requests.md) on `feature/maintenance-requests` from `v0.3.0` at `ba3782e`. Checked FR-06, FR-07, BR-03, BR-12, UC16, UC09, D09, SD02, AD01, CD01, CD02, C4 and the ERD against `66baca2`. Added the [domain](../src/backend/Domain/MaintenanceRequest.cs), [service](../src/backend/Services/MaintenanceService.cs), [API](../src/backend/Controllers/MaintenanceRequestsController.cs), [migration](../src/backend/Data/Migrations/20261229155937_AddMaintenanceRequests.cs), [React page](../src/frontend/src/Requests.tsx) and [tests](../tests/Mms.Api.Tests/MaintenanceRequestTests.cs).

Skills used were `pdf:pdf`, `react-best-practices`, `frontend-testing-debugging` and `systematic-debugging`. Corrected the EF read projection and JSX fragment. Used the explicit build for migration generation and an isolated HTTPS test host for Windows certificate access. [Verification](testing.md#v040-maintenance-requests) records 55 baseline and 65 final passes, both builds, role checks and NFR-04. [Refactoring](refactoring_log.md) records the query correction and shared status component. Student review, manual testing, approval and pull request remain pending.

### v0.4.0 independent review and corrections

An independent read-only reviewer used `requesting-code-review` on the complete diff and untracked files. The review identified stale controls after a lost decision response and inconsistent text length semantics. Codex applied the [correction prompt](../prompts/v0.4.0-maintenance-requests-review.md) using `systematic-debugging`, `react-best-practices` and `frontend-testing-debugging`. Updated the request page, domain validator and integration tests. [Evidence](testing.md#v040-independent-review-corrections) records both reproductions, keyboard focus correction, 68 passes, builds and browser checks. [Security](security.md) documents direct-write limitations. Student review, manual testing and approval remain pending.

### v0.4.0 student-requested UI refinement

After manual smoke testing, Codex applied the [refinement prompt](../prompts/v0.4.0-maintenance-requests-ui-refinement.md) using `react-best-practices`, `frontend-testing-debugging` and `systematic-debugging`. Updated [Requests](../src/frontend/src/Requests.tsx) and [dialog styling](../src/frontend/src/app.css) for supervisor cards, shared confirmations and badges. Corrected Escape focus restoration and stale rejection feedback. The [test record](testing.md#v040-maintenance-request-ui-refinement) distinguishes the student's seven manual passes from Codex's 68 regression passes, frontend build and browser checks at both widths. Final student approval and pull request remain pending.
