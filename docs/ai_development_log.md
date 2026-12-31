# AI Development Log

One row per significant agent task. Prompts are in [prompts](../prompts/README.md), results in [testing](testing.md), and defects with their fixes in the [refactoring log](refactoring_log.md). "Student" means the student who gave the brief. A reviewer is named only where the record confirms it. Where a row says "Student", the reviewer name is pending confirmation by the team.

## Design

| Version | Agent and prompt | Changed modules | Issues and corrections | Student review |
|---|---|---|---|---|
| Requirements | ChatGPT · [Requirements](../prompts/design-requirements-revision.md) | [Requirements](requirements.md) | Reduced to 20 FRs and 9 NFRs. Clarified roles, preventive scheduling and internal IoT. | Abdallah Abujamous discussed and accepted scope and scheduling. Final requirements review not recorded. |
| Use cases | ChatGPT · [Use cases](../prompts/design-use-cases.md) | [Three diagrams](../uml/Use%20Case%20Diagram/), [descriptions](use_case_descriptions.md), [traceability](traceability_matrix.md) | Improved layout and role associations. Clarified internal IoT and the periodic trigger. Checked all 20 FR mappings. | Abdallah Abujamous approved the style and asked for the IoT clarification. Final preview not recorded. |
| Behavior | ChatGPT · [Sequences](../prompts/design-sequence-diagrams.md), [activities](../prompts/design-activity-diagrams.md) | [Five sequence](../uml/Sequence%20Diagram/) and [four activity diagrams](../uml/Activity%20Diagram/) | Modeled manual preventive orders, atomic completion and internal IoT. | Abdallah Abujamous approved the scope. Diagram review not recorded. |
| Structure | ChatGPT · [Classes](../prompts/design-class-diagram.md), [ERD](../prompts/design-erd.md) | [Class diagrams](../uml/Class%20Diagram/), [ERD](../uml/ERD/erd_diagram.drawio), [data model](data_model.md) | Normalized the schema. Used a shared work order key for the maintenance record. Converted the diagrams to Draw.io. | Abdallah Abujamous asked for alignment with the behavior diagrams and a concise layout. Final review not recorded. |
| Architecture | ChatGPT · [Architecture](../prompts/design-architecture.md) | [Architecture](architecture.md), three C4 views | Aligned the components with the services. Moved the simulation inside the backend and removed the external simulator. | Abdallah Abujamous approved the internal IoT scope and asked for Draw.io. Final diagram review not recorded. |

PR #1 merged the design at `66baca2`, tagged `v0.4.0-design`.

## Releases

| Version and PR | Agent and prompt | Changed modules | Issues and corrections | Student review |
|---|---|---|---|---|
| v0.1.0, PR #2 `e12993e` | OpenAI Codex · [Foundation](../prompts/v0.1.0-application-foundation.md), [review](../prompts/v0.1.0-foundation-review.md) | [API](../src/backend/), [UI](../src/frontend/), [tests](../tests/Mms.Api.Tests/), [plan](incremental_development_plan.md), [security](security.md) | Fixed directory creation, antiforgery registration, API challenges and test isolation. The review found that a health check could create missing paths and that focus was lost on retry. | Merged by pull request. Review findings and reviewer name pending. |
| v0.2.0, PR #3 `f391a2b` | OpenAI Codex · [Accounts](../prompts/v0.2.0-authentication-user-management.md), [correction](../prompts/v0.2.0-authentication-review.md) | API, UI, [AccountTests](../tests/Mms.Api.Tests/AccountTests.cs), [CONTRIBUTING](../CONTRIBUTING.md) | Corrected five review findings on sessions, HTTPS, login limits, email validation and an unapproved rule. The student then approved the last administrator rule. Two failing tests reproduced the gap first. | Student requested the BR-02 correction and confirmed the [manual smoke test](testing.md#v020-student-manual-smoke-test). |
| v0.3.0, PR #4 `ba3782e` | OpenAI Codex · [Facility and equipment](../prompts/v0.3.0-facility-equipment-management.md), [correction](../prompts/v0.3.0-facility-equipment-review.md) | API, UI, [FacilityEquipmentTests](../tests/Mms.Api.Tests/FacilityEquipmentTests.cs), shared test setup | The review found that invisible asset tags were accepted. Eight failing cases reproduced it. Also corrected a button name and a typo. | Student confirmed [four checks](testing.md#v030-student-manual-smoke-test) and deferred the rest to v1.0.0. |
| v0.4.0, PR #5 `0bb1382` | OpenAI Codex · [Requests](../prompts/v0.4.0-maintenance-requests.md), [correction](../prompts/v0.4.0-maintenance-requests-review.md), [UI refinement](../prompts/v0.4.0-maintenance-requests-ui-refinement.md) | [Domain](../src/backend/Domain/MaintenanceRequest.cs), [service](../src/backend/Services/MaintenanceService.cs), [page](../src/frontend/src/Requests.tsx), [tests](../tests/Mms.Api.Tests/MaintenanceRequestTests.cs) | Corrected a query that EF could not translate. The review found stale controls after a lost response and inconsistent length checks. The refinement fixed lost focus and a stale message. | Student requested the UI refinement and reported [7 of 7 manual cases](testing.md#v040-maintenance-request-ui-refinement) passed. |

## Approved enhancements after v0.4.0

All work was on `feature/core-workflow-enhancements`. PR #6 merged it at `91ad913`, tagged `v0.4.1`.

| Batch | Agent and prompt | Changed modules | Issues and corrections | Student review |
|---|---|---|---|---|
| 1 Design | OpenAI Codex · [Brief and follow-ups](../prompts/v0.4.0-batch-1-design-alignment.md) | [Checklist](enhancement_checklist.md), requirements, data model, use cases, security, plan, 20 [diagrams](../uml/) | The agent first added changes as annotation panels and exported them with its own renderer. The student rejected this. The diagrams were rebuilt with native symbols, SD06 and SD07 were added, and all 20 were exported with Draw.io Desktop. A last check added missing page arguments to CD02 and SD02. | Student inspected the diagrams, reopened the batch, then approved it with D01 to D10. |
| 2 Reliability | OpenAI Codex · [Brief](../prompts/v0.4.0-batch-2-core-reliability-security.md) | API, domain, [AddReliabilityControls](../src/backend/Data/Migrations/20261230085424_AddReliabilityControls.cs), forms, [ReliabilityTests](../tests/Mms.Api.Tests/ReliabilityTests.cs) | Reproduced five defects before fixing them. The review found a late response race, raw length checks and unhandled storage errors. | Student approved it at checkpoint `85fcce2`. |
| 3 Profiles and accounts | OpenAI Codex, then Claude Code · [Brief and corrections](../prompts/v0.4.0-batch-3-profiles-accounts-asset-tags.md) | Profiles, reactivation, password change, asset tags, [AddProfiles](../src/backend/Data/Migrations/20261230092850_AddProfiles.cs), CD01, ERD, SD06 | The student removed four redundant attributes (B3-C01 to B3-C04). The review found one Medium and three Low issues. Three were fixed, and D11 later closed the fourth. | Student gave technical approval. Manual acceptance pending. |
| Design review | Claude Code · [Review and corrections](../prompts/v0.4.0-final-design-corrections.md) | AdministrationService, Users page, ten diagrams, data model | Found six Medium and eight Low issues. An administrator could replace their own password without the current one. A failing test reproduced it. | Student approved D11 to D14 and all corrections. |
| 4 Activity log and reopening | Claude Code · [Brief and correction](../prompts/v0.4.0-batch-4-activity-log-reopening.md) | [ActivityLog](../src/backend/Domain/ActivityLog.cs), [AddActivityLog](../src/backend/Data/Migrations/20261230113211_AddActivityLog.cs), reopening, history, administrator page, CD02, SD02 | The review found six Low issues, all fixed. The first interruption test proved nothing and was replaced. The agent had logged saves without changes. The student rejected that, and such saves now write nothing. | Student approved D15 and D16 and gave technical approval. Manual acceptance deferred. |
| 5 Interface | Claude Code · [Brief and follow-ups](../prompts/v0.4.0-batch-5-ui-redesign.md) | Every page, [ui](../src/frontend/src/ui/), [design system](design_system.md), totals, counts and suggestions in the API, [browser tests](../tests/browser/) | The review found five Medium and eight Low issues, then six Low in the refinements. All are fixed. Two of the 13 were corrected without reproducing them. The redesign also fixed a false conflict after an unchanged facility save. | Student gave positive visual feedback and requested the refinements. Technical review and manual acceptance pending. |
| 5 Quality gate and corrections | Claude Code · [Follow-up](../prompts/v0.4.0-batch-5-ui-redesign.md#follow-up-quality-gate-and-final-corrections) | Traceability, CD02, motion test, document and prompt consolidation, [AGENTS](../AGENTS.md) | No code defect found. Some browser checks were [narrower](testing.md#browser-check-coverage) than before. The reduced-motion test covered only the sign-in page. Six IDs were missing from the matrix and five operations from CD02. | Student requested the corrections. Review pending. |

Choices in Batches 4 and 5 for student review:

- Submissions, sign-ins and sign-outs are not logged, because the approved event list has none of them.
- Two open-license fonts are stored in the repository. Only the base layer of Bootstrap is loaded.
- Narrow lists show cards instead of tables, with the same data and actions.

## Work orders

| Version | Agent and prompt | Changed modules | Issues and corrections | Student review |
|---|---|---|---|---|
| v0.5.0, PR #7 `b09499d` | Claude Code · [Brief](../prompts/v0.5.0-work-orders.md) | [Domain](../src/backend/Domain/WorkOrder.cs), [service](../src/backend/Services/WorkOrderService.cs), [AddWorkOrders](../src/backend/Data/Migrations/20261230143015_AddWorkOrders.cs), [pages](../src/frontend/src/WorkOrders.tsx), [shared commands](../src/frontend/src/Commands.tsx), request and account checks, CD02 | Regression tests found an activity log query that SQLite could not run. Browser tests and screenshots found three layout defects. The review found one Medium and two Low issues, all [fixed](refactoring_log.md#v050-work-orders). | Student approved D17 to D19 and completed an initial visual review. Merged by pull request. Reviewer name and formal manual acceptance pending |
| v0.5.0 closure | Claude Code · [Follow-up](../prompts/v0.5.0-work-orders.md#follow-up-targeted-closure) | [Auth](../src/frontend/src/Auth.tsx), completion form, [Money](../src/frontend/src/ui/Format.tsx), decisions | An expired session erased a typed completion. A failing test reproduced it. CD02 already matched the code and design, so it is unchanged. | Student requested the closure. Merged with v0.5.0. Formal manual acceptance pending |
| Developer handover | Claude Code · [Follow-up](../prompts/v0.5.0-work-orders.md#follow-up-developer-handover) | [README](../README.md), [CONTRIBUTING](../CONTRIBUTING.md), [tests guide](../tests/README.md), release status | The draft had a duplicate heading. The certificate folder could be readable by other local accounts, so the setup now restricts it. A follow-up moved the workflow to `dev` and reads the password from the printed path. Documentation only. | Student requested the follow-up. Review pending |
| v0.6.0 | Claude · [Brief](../prompts/v0.6.0-preventive-maintenance.md) | [Domain](../src/backend/Domain/PreventiveMaintenanceSchedule.cs), [service](../src/backend/Services/MaintenanceService.Schedules.cs), [pages](../src/frontend/src/Schedules.tsx), work order list and details, Activity log query, shared equipment picker and order dialog | The v0.5.0 list and details joined every order to a request, so a preventive order would have been counted but never shown. Both now follow either source. | Pending, including the [defaults](enhancement_checklist.md#v060-defaults-awaiting-approval). Reviewer name pending |
| v0.7.0, merge `bfd5177` | OpenAI Codex · [Brief](../prompts/v0.7.0-spare-parts-costs.md) | Spare part domain and EF model, staged migration, inventory API and UI, work order completion and cost projection, integration and browser tests, traceability and release records | The initial migration designer lacked the EF migration namespace. The first real test run exposed a mistaken downgrade expectation, brittle response equality, and missing technician authorization on the paged inventory endpoint; corrected after the run. The later rerun passed. | Pending. Reviewer name pending |
| v0.7.0 browser regression, PR #11 `8f90ace` | Claude Code · [Follow-up](../prompts/v0.7.0-spare-parts-costs.md#follow-up-browser-regression) | [Work order details](../src/frontend/src/WorkOrders.tsx), [spare-parts.spec](../tests/browser/specs/spare-parts.spec.ts), records | Two test faults hid a missing historical unit price on the supervisor page. All three are [corrected](testing.md#v070-browser-regression). | Student requested the fix. Review pending |
| v0.9.0, PR pending | Claude Code · [Brief](../prompts/v0.9.0-simulated-iot-monitoring.md) | [Sensor](../src/backend/Domain/Sensor.cs), [worker](../src/backend/Services/SensorWorker.cs), [scheduler](../src/backend/Services/InternalScheduler.cs), [setup command](../src/backend/Services/SensorSetup.cs), [AddMonitoring](../src/backend/Data/Migrations/20261231110240_AddMonitoring.cs), [pages](../src/frontend/src/Monitoring.tsx), equipment details, review script | The review found one Medium and four Low issues, all [fixed](refactoring_log.md#v090-simulated-iot-monitoring). The Medium one was a test that proved nothing. The closure review found two Low issues: a weak test, now fixed, and a clock limit. The [final refinements](refactoring_log.md#v090-final-refinements) fixed that limit. Their first query was correct but slow, so it was replaced. | The student approved the [implementation decisions](enhancement_checklist.md#v090-approved-decisions). Code review pending. Reviewer name pending |

Choices for student review:

- Of the work order actions, only reassignment is written to the Activity log, as approved. The order itself stores the other names and times.
- Technicians see the reported problem but not who reported it. Administrators have no work order page.
- Completion needs an explicit yes or no about a shutdown. A shutdown cannot end in the future. The API sets no earliest date.

## Skills and independent review

Claude Code ran as Opus 5.6. Each independent reviewer was a separate read-only agent. Claude Code reviewers read code and did not run the tests, except in v0.5.0. v0.6.0 was written with Claude Opus 5.6 in the Claude app.

| Task | Skills used | Independent review |
|---|---|---|
| v0.1.0 | `requesting-code-review`, `react-best-practices`, `frontend-testing-debugging`, `systematic-debugging`, `pdf:pdf` | Yes |
| v0.2.0 | `requesting-code-review`, `react-best-practices`, `frontend-testing-debugging`, `frontend-app-builder`, `systematic-debugging` | Yes. Final correction not reviewed again |
| v0.3.0 | `requesting-code-review`, `react-best-practices`, `frontend-testing-debugging`, `systematic-debugging` | Yes |
| v0.4.0 | `requesting-code-review`, `react-best-practices`, `frontend-testing-debugging`, `systematic-debugging`, `pdf:pdf` | Yes. UI refinement not reviewed again |
| Batch 1 | `requesting-code-review`, `pdf:pdf`. The preceding audit also used `react-best-practices` and `frontend-testing-debugging` | Yes. None for the last consistency check |
| Batch 2 | `requesting-code-review`, `react-best-practices`, `frontend-testing-debugging`, `systematic-debugging`, `pdf:pdf` | Yes |
| Batch 3 | `engineering:documentation`. Codex skills were not recorded | Yes. Later corrections not reviewed |
| Design review | `engineering:system-design`, `engineering:documentation` | Yes, for the password correction only |
| Batch 4 | `engineering:documentation`, loaded earlier | Yes. None for the unchanged updates correction |
| Batch 5 | `frontend-design:frontend-design`, `ui-motion-kit:design-tokens`, `ui-motion-kit:motion-system`, `ui-motion-kit:ui-states`, `dataviz`, `design:accessibility-review` | Yes, with a closing check of the refinements |
| Quality gate and corrections | None newly invoked | None requested |
| v0.5.0 | `engineering:testing-strategy`, `ui-motion-kit:ui-states`, `design:ux-copy` | Yes, with a closing check of the corrections. This reviewer also ran the backend tests in a separate copy |
| v0.5.0 closure | None newly invoked | None requested |
| Developer handover | `engineering:documentation` | None requested |
| v0.6.0 | None | None requested |
| v0.7.0 | None applied. The `documents` skill was inspected and found to cover Word files, not this Markdown and code task. | None requested |
| v0.7.0 browser regression | `engineering:debug` | None requested |
| v0.9.0 | `engineering:testing-strategy`, `ui-motion-kit:ui-states` | Yes, three times. The first reviewer only read the code. The closure reviewer checked the corrected version with tests and injected faults. A third review covered the final refinements and the equipment test correction. It found no product defect. Its corrections were not reviewed again |
