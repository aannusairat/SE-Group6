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

## Batch 1 — approved design alignment

Codex used [the student prompt](../prompts/v0.4.0-batch-1-design-alignment.md) on `feature/core-workflow-enhancements` from v0.4.0 (PR #5, merge `0bb1382`). The earlier pending PR notes describe pre-merge status. Student approval covers the enhancement scope and six decisions. Batch 1 document review remains pending.

Skills used for the preceding audit were `requesting-code-review`, `react-best-practices` and `frontend-testing-debugging`. Batch 1 used `pdf:pdf` for course guidance and `requesting-code-review` for independent review. Updated the [checklist](enhancement_checklist.md), requirements, architecture, data model, use cases, UML and matching SVGs, security, plan, traceability and evidence. The 13-table design replaces the prior 12-table instruction. InProgress reassignment and preventive downtime were open at initial alignment and resolved at final closure. No executable changes or new runtime results.

## Batch 1 — final closure

The student approved D07–D10 in the [closure prompt](../prompts/v0.4.0-batch-1-final-design-closure.md). Codex used `requesting-code-review` for independent consistency review. Updated the [checklist](enhancement_checklist.md#approved-engineering-decisions), requirements, security, data model, use cases, plan, traceability, tests and diagrams. Separated the UC12 reassignment flow from creation and clarified diagram identifiers. The 150-character name limit requires coordinated B3 changes to the UI, API and SQLite. All implementation remains planned.

Visually inspected all 12 modified diagram pairs using local Chrome, with XML-based previews beside the SVGs. Draw.io desktop was unavailable. Regenerated the changed annotation panels from source geometry and updated existing exports in place. Checked labels, relationships, multiplicities and layouts. Added white backgrounds to sequence guards where lifelines crossed text. The final browser bounding-box check reported zero clipped or overlapping SVG text pairs. Native Draw.io rendering remains unverified. No database, executable, dependency or Git history changes.

## Batch 1 — reopened for UML and ERD correction

Student inspection rejected the earlier annotation-based changes. The [correction prompt](../prompts/v0.4.0-batch-1-uml-erd-correction.md) governs this revision. Codex used `requesting-code-review` for independent read-only review. Rebuilt the entity and class compartments, associations, use-case boundaries and affected workflows. Added SD06 administration and SD07 reporting. Updated all three C4 views and retained AD02, AD04 and SD05. Corrected reversed history extensions, the sensor-alert connector, optional follow-up and review paths, account role guards, and explicit landing and reporting behavior.

Verified 20 diagram pairs. The 14 rebuilt pairs were exported from their editable XML elements, with connector points and labels checked against the SVGs. The ERD has 13 entities, 23 FK relationships, eight ActivityLog links and seven version columns. Inspected Chrome previews and corrected routing and overlaps. Native Draw.io rendering was unavailable. Batch 1 remains open for student inspection. No executable, database, dependency or Git history changes.

## Batch 1 — UML notation recovery and resumed verification

The [student brief](../prompts/v0.4.0-batch-1-uml-notation-recovery.md) reopened visual review. Codex used `requesting-code-review` for an independent read-only review and follow-up against the approved requirements, model and use cases. The earlier session recovered original Draw.io styles from `0bb1382`, restored actor placement and aggregation markers, added execution bars and operator tabs, and attached labels and guards to their connectors. It corrected actor associations, failure branches, role and confirmation checks, reporting, the duplicate reopening operation, and direct review of completed orders.

After resuming, Codex repaired SD01 and SD06 connection coordinates, trimmed the SD01 lifelines to the page and added the missing SD06 registration return to the web application. Rechecked all 20 source models, including the untracked SD06 and SD07. The ERD and CD01 agree on 23 relationships and their multiplicities. The ERD has 13 entities, eight ActivityLog links and seven version columns. Checked actor associations, dependency directions, activity guard attachment, sequence endpoints and activation overlap. The final source checks and Git whitespace checks passed.

The [native export checklist](../uml/rendered/README.md) identifies 17 outdated UML and ERD SVGs. C4L1–3 match source labels and connector counts. Native Draw.io rendering and export remain pending. No tool installation or executable changes. Batch 1 remains open for student inspection.

## Batch 1 \u2014 Native export and verification

The [follow-up brief](../prompts/v0.4.0-batch-1-uml-notation-recovery.md) resumed visual verification. No installed skill was specific to this desktop CLI task. Draw.io Desktop 33.0.9 at `C:\Program Files\draw.io\draw.io.exe` exported all 20 files using `-x -f svg -e -u --theme light -b 12`. The [export checklist](../uml/rendered/README.md) records each pair. All 20 embedded models matched source cell IDs, properties, geometry and endpoints. Rendered SVG cell IDs matched too.

Inspected 20 native PNG previews at 1000 pixels wide. Corrected UCD01 shared actor endpoints, AD02 and AD04 initial fills and final node centers, AD03 merge visibility and SD07 first-response label placement. Re-exported and inspected those five again. Browser-specific SVG rendering remains for student review. Git diff checks passed. All changes remain local. Batch 1 awaits explicit student approval.

## Batch 1 — Targeted consistency check

The [focused brief](../prompts/v0.4.0-batch-1-targeted-consistency.md) covered six observations. No specialized skill was needed for the document comparison and native CLI export. The baseline at 0bb1382 explicitly excludes severity classification. Confirmed mandatory technician ownership, alert-only monitoring, immutable source equipment, ActivityLog constraints and the SD02 and SD06 workflow guards. Clarified ownership in the data model.

UX-015 lacked page inputs for four lists in CD02. Added listUsers(page) and page arguments for equipment and both request lists. Aligned SD02 and documented bounded summaries and stable ID ordering for B5. Draw.io Desktop 33.0.9 exported both SVGs. Embedded models and rendered cell IDs matched CD02 (78 cells) and SD02 (189 cells). Native PNG previews passed. Git diff checks passed. Student approval remains pending.

## Batch 2 — core reliability and security

Codex implemented the [student brief](../prompts/v0.4.0-batch-2-core-reliability-security.md) on `feature/core-workflow-enhancements` at `0bb1382`. The student approved the local Batch 1 design. Reviewed the checklist, D01–D10, A03–A08, FR-01–07, UC01/03/05–07/09/16, C4, CD01/02, SD01/02/06, AD01 and ERD against the v0.4.0 implementation. The [checklist](enhancement_checklist.md#batch-2-implementation) records the approved early delivery of paging and equipment loading.

Skills used were `systematic-debugging`, `requesting-code-review`, `frontend-testing-debugging`, `react-best-practices` and `pdf:pdf`. The course PDF was inspected through its embedded text streams because the local PDF packages were unavailable. The [refactoring record](refactoring_log.md#batch-2-reliability-corrections) describes the reproduced defects and corrections.

Updated [API and domain](../src/backend/), [migration](../src/backend/Data/Migrations/20261230085424_AddReliabilityControls.cs), [React forms](../src/frontend/src/) and [integration tests](../tests/Mms.Api.Tests/). The independent read-only reviewer identified a late-response race, raw length checks and unhandled storage errors. Codex corrected all three and verified them with HTTP and browser checks. The reviewer confirmed the corrected paths with no remaining blocker.

[Verification](testing.md#batch-2-reliability-and-security) records 83 passes, both builds, isolated fresh and upgrade migrations, no pending EF changes, two browser widths and 200 timed calls. [Traceability](traceability_matrix.md#batch-2-implementation) links the implementation and evidence. The student approved Batches 1 and 2 and committed and pushed checkpoint 1 at 85fcce2.

## Batch 3 — profiles, accounts and asset tags

Codex implemented the first local version from the [Batch 3 brief](../prompts/v0.4.0-batch-3-profiles-accounts-asset-tags.md). Claude Code (Opus 5.6) then took over, reviewed the data model and completed the [corrections and closure brief](../prompts/v0.4.0-batch-3-corrections-closure.md).

Claude Code removed the four approved attributes across the code, migration, tests, diagrams and documents. It verified the migration on isolated databases, wrote the browser and workload script, corrected review findings and removed the temporary browser test host. An attempted snapshot before the first edits failed, so the only snapshot dates from after the removals. The edits were count-checked replacements.

**Skills.** `engineering:documentation`, for these records. No other installed skill was invoked by Claude Code. Skills used by Codex for its part of Batch 3 were not recorded.

**Independent review.** A separate read-only Claude Code agent found no blocker. It reported one medium and three low findings. Three were corrected, as listed in the [refactoring log](refactoring_log.md#batch-3-corrections). The fourth is the [open decision](security.md#batch-3-controls) on administrator self-reset. The reviewer did not check the later corrections, diagrams or documents.

**Diagrams.** Updated CD01, ERD and SD06 and exported them with native Draw.io. Preview inspection found one label crossing a connector after the USERS box shrank. Corrected and re-exported.

[Verification](testing.md#batch-3-profiles-accounts-and-asset-tags) records the results. No Git writes were made. Batch 3 awaits student testing and approval. Batch 4 has not started.

## Final design review and corrections

Claude Code (Opus 5.6) first ran a [read-only design review](../prompts/v0.4.0-final-design-consistency-review.md) of the documents and all 20 diagrams. It found no critical or high issue, six medium and eight low. The student approved D11 to D14 and the [corrections](../prompts/v0.4.0-final-design-corrections.md).

Claude Code reproduced the own-password gap with a failing test, corrected it and updated the affected diagrams and documents. The later migrations, lookups and sensor command remain design only. D11 closes the open decision recorded in the Batch 3 entry above.

**Skills.** `engineering:system-design` for the review and `engineering:documentation` for the records. No other installed skill was invoked.

**Independent review.** A separate read-only Claude Code agent reviewed the own-password correction by reading the code. It found no bypass, no regression and no password disclosure. It reported one low test gap, now closed. It did not review the diagrams or documents.

**Corrections during the work.** The first browser script had wrong expectations and was fixed. A draft of the checklist mislabeled findings M2 to M4 and was corrected against the review before saving.

[Verification](testing.md#final-design-corrections) records the results. No Git writes were made. Batch 4 has not started.

## Batch 4 — activity log and controlled request reopening

The student approved the final design corrections (M1 to M6, L1 to L8), the stable design baseline, decisions D01 to D16 and the technical acceptance of Batch 3. Manual acceptance is still pending. Claude Code (Opus 5.6) then implemented the [Batch 4 brief](../prompts/v0.4.0-batch-4-activity-log-reopening.md) on `feature/core-workflow-enhancements` at `85fcce2`.

Claude Code wrote the activity log, the transactional migration, reopening, decision history, the administrator page and the tests. D15 and D16 are recorded as future decisions only.

**Choices for student review.**

- Submissions are not logged because the approved event list has no such event.
- A save without changes recorded one update event. The student rejected this, and the correction below replaced it.
- `ClockBehind` and its error type are new. The rule that refuses such an action was already approved.

**Skills.** None newly invoked. The records follow `engineering:documentation`, loaded earlier in the same session.

**Independent review.** A separate read-only Claude Code agent read the code and found no material defect. It reported six minor findings. All were corrected, and its follow-up reading found the corrections sound. It ran no tests and did not review the documents or diagrams. The dialog close fix and the last browser cases came after its follow-up started and were verified by the browser script.

**Diagrams.** CD02 and SD02 now show the page argument of `decisionHistory`. Both were exported with native Draw.io, compared with their sources and inspected.

[Verification](testing.md#batch-4-activity-log-and-reopening) records the results, including the mistakes corrected on the way. No Git writes were made. Batch 4 awaits student review. Batch 5 has not started.

## Batch 4 correction — unchanged updates

The student gave Batch 4 technical approval and deferred manual acceptance. Claude Code (Opus 5.6) implemented the [correction brief](../prompts/v0.4.0-batch-4-unchanged-updates.md) for users, facility and equipment. It wrote the tests first and reproduced the unwanted write.

One Batch 4 test asserted the replaced rule and was updated. A first build failed on a missing parenthesis and one new test used an invalid name. Both were corrected.

**Skills.** None newly invoked. No separate reviewer was requested for this correction.

[Verification](testing.md#batch-4-unchanged-updates) records the results. No Git writes were made. Batch 5 has not started.
