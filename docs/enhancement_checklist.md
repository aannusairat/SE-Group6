# Approved implementation checklist

The rows define acceptance checks. The batch sections below record what is implemented. See [requirements](requirements.md), [model](data_model.md), [security](security.md) and [traceability](traceability_matrix.md).

## Dependency order

1. B1 design alignment. Student-approved.
2. B2 validation, concurrency, submission recovery, projection, pagination and UI reliability. Student-approved checkpoint 1 at 85fcce2.
3. B3 profiles, activation, tags and passwords. Release sensitive writes only with B4 audit coverage. Student-approved technically on 30 December 2026. Manual acceptance is pending.
4. B4 activity history, decision cycles and reopening. Install ActivityLog before enabling B3 sensitive writes. Verify upgrade on isolated copies. Student-approved technically on 30 December 2026. Manual acceptance is deferred.
5. B5 Industrial Precision and all existing screens. Implemented. Student review and manual acceptance are pending.
6. v0.5.0 corrective orders and assignee safeguards. Follow with v0.6.0 preventive occurrences, v0.7.0 atomic stock and historical pricing, v0.8.0 history and reports, v0.9.0 simulated readings and alerts, then v1.0.0 integration and optional animations.

The student reported the [manual acceptance](testing.md#student-manual-acceptance) of the core workflows on 31 December 2026. The [mapping](testing.md#mapping-to-the-numbered-manual-tests) shows partial coverage of the numbered checks. PR #16 merged the interface polish at `f27aa9e`, tagged `v0.9.1`. The pending notes in this file refer to those.

## Functional scope

| ID | Target | Requirements and dependencies | Acceptance |
|---|---|---|---|
| BUG-001 | B3 | FR-02, BR-02, B4 | Administrator restores the same ID. Old sessions fail and fresh login succeeds. Other roles receive 403. |
| FE-001 | B3 | FR-04, BR-01 | Concurrent registrations generate distinct tags. Preserve old tags, skip collisions, cross six digits and reject overrides. |
| FE-002 | B4 | FR-07, BR-03/04/15, FE-003 | Supervisor confirms reasoned reopening. Reject stale cycles and linked orders. Test order race in v0.5.0. |
| FE-003 | B4 | FR-21, BR-13, D01 | Backfill terminal decisions once. Append events atomically. Enforce scoped reads, retention and secret exclusion. |

## Presentation scope

Apply NFR-06/07 throughout. Use React, TypeScript and Bootstrap. Map Deep Navy #172B3A to navigation, Steel Blue #365B70 to primary controls, Industrial Amber #C58B35 to emphasis with navy text, Soft Gray #F4F6F8 to background, White #FFFFFF to surfaces and Charcoal #263442 to body text. Verify contrast, keyboard focus and status text independently of color.

| ID | Target | Requirements and dependencies | Acceptance |
|---|---|---|---|
| UX-001 | B5 | FR-04, UX-021 | Administrator opens Edit directly from equipment rows. |
| UX-002 | B5 | FR-02, BUG-001 | Show Edit and state-appropriate Activate or Deactivate with confirmation. |
| UX-003 | B5 | FR-07, UX-004 | Retain supervisor quick decisions on pending rows and details. Hide terminal controls. |
| UX-004 | B5 | FR-02/07, FE-002 | Confirm consequential actions. Escape and Cancel preserve drafts and restore focus without writes. |
| UX-005 | B5 | FR-06/07, UX-015 | Show request ID, asset, status, owner, description, times and reasons. |
| UX-006 | B5 | FR-02/05/07, UX-022 | Use shared labeled statuses across lists and details. |
| UX-007 | B5 | FR-02/05/06/07, UX-015 | Search names, tags and request text. Filter by role or status within authorized records. |
| UX-008 | B5 | FR-17, D05 | Display UTC instants consistently in local time and preserve calendar dates. |
| UX-009 | B5 | FR-07, FE-003 | Show reviewer display names and times through authorized history. |
| UX-010 | B5 | NFR-06, UX-022 | Align headings, controls and spacing at 360 and 1280 px without page overflow. |
| UX-011 | B5 | NFR-06/08, UX-022 | Redesign login, shell, users, facility, equipment, requests and account flows before Work Orders. |
| UX-012 | B5 | FR-03, UX-016 | Place Facility under administrator Settings and enforce direct access. |
| UX-013 | B5 | NFR-06, UX-022 | Use semantic icons with accessible names and visible focus. |
| UX-014 | B5 | NFR-09, UX-011 | Remove sign-in status link. Preserve direct status and health checks. |
| UX-015 | B5 | FR-02/05/06/07, UX-007 | Use compact summaries, separate details and bounded pages with stable ID tie-breakers. |
| UX-016 | B3/B5 | FR-03, profiles | Preserve singleton data and validate optional facility fields. |
| UX-017 | B3/B5 | FR-02, profiles | Display profile and system dates. Enforce role-only authority. B3-C01 and B3-C02 removed employee ID and job title. |
| UX-018 | B5 | FR-04, FE-001 | Explain immutable tags and system-managed timestamps. |
| UX-019 | B3/B5 | FR-04/05, profiles | Require new category and location. Preserve unknown legacy values. |
| UX-020 | v0.8.0 | FR-16, BR-12, v0.5.0 records | Integrate completed history into equipment details without private work data. |
| UX-021 | B5 | FR-04/05, UX-001 | Show tag, name, location, status, Details and administrator-only Edit in compact rows. The Batch 5 brief added location. |
| UX-022 | B5 | NFR-06/08 | Centralize palette, typography, spacing, forms, tables and focus styles. |
| UX-023 | B5 | NFR-02/06 | Default to Equipment, Maintenance Requests and My Maintenance Requests respectively for Administrator, Supervisor and Technician. Switch to Dashboard for the first two and My Work Orders for technicians when available. No placeholders. |
| UX-024 | B5 | NFR-07, D03/04 | Share loading, success, error, conflict and uncertain-result feedback with safe retry. |
| UX-025 | B3/B5 | FR-01, BR-02, FE-003 | Require current password, revoke every session on success and require fresh login. |
| UX-026 | B2/B5 | NFR-07, UX-004 | Protect dirty forms across navigation, cancellation and sign-out. |
| UX-027 | B5 | NFR-06, UX-008 | Standardize IDs, dates, empty values and statuses. Extend to costs and durations with reporting. |
| UX-028 | B5 | FR-02/05/06/07/21, UX-015 | Use one server-side pagination control with 10 records by default, options 10, 25 and 50, numbered pages, previous and next, record range and total. Keep search and filters. |
| UX-029 | B5 | FR-21, UX-015 | Show Activity, Target, Performed by and Date in compact rows. Open full details by mouse or keyboard. Keep every filter. |

## Phase 0 findings and dispositions

| Finding | Target | Disposition and verification |
|---|---|---|
| A01 High | B4 and v0.5.0 | D01/D05, FE-002/003. Preserve decisions and test stale cycles and linked-order races. |
| A02 High | v0.5.0 | D02, BR-05. Block stranded orders and verify reassignment and old-assignee denial. |
| A03 Medium | B2 | NFR-07. Reject invisible-only required labels and preserve valid multilingual names. |
| A04 Medium | B2 | FR-01. Keep throttled identities blocked through cache overflow until expiry. |
| A05 Medium | B2 | D04, BR-14. Simulate lost responses and verify one saved row per owner/key. |
| A06 Medium | B2 | D03, BR-15. Race stale editors and verify conflict without lost updates. |
| A07 Medium | B2/B5 | UX-004/026. Cancel deactivation with unsaved fields and verify draft retention. |
| A08 Low | B2 | FR-06, UX-015. Load equipment on form entry. History remains usable when equipment fetch fails. |
| A09 Low | B1 and v1.0.0 | NFR-09. Reconcile PR #5 now. Complete contributions before submission. A written final report is no longer required (student, 31 December 2026). |

## Approved engineering decisions

| Decision | Delivery | Acceptance |
|---|---|---|
| D07 | v0.5.0 | Confirm reasoned reassignment of Assigned and InProgress orders. Retain status, start and data. Record actor, both assignees, UTC time and reason. Reject terminal orders, stale writes and stranded assignments. Deny previous assignee immediately. |
| D08 | v0.5.0, v0.6.0, v0.8.0 | Capture actual corrective and preventive shutdown intervals, validate endpoints and report each source separately. No shutdown gives zero even when work takes time. |
| D09 | B5, v0.5.0, v0.8.0 | Verify UX-023 for all roles before and after each target exists. Keep route guards and direct access checks. |
| D10 | B2 and B3 | Reject invisible-only required labels, preserve multilingual text and enforce the [approved limits](data_model.md#profile-fields). Verify nullable legacy values and the 100-to-150 name expansion. |

All four decisions are approved. Batch 2 implements the visibility and trimming portion of D10. Batch 3 implements the remaining profile rules.

## Batch 2 implementation

The [student brief](../prompts/v0.4.0-batch-2-core-reliability-security.md) brings the backend portion of UX-007/015 and A08 forward. [Verification](testing.md#batch-2-reliability-and-security) and [traceability](traceability_matrix.md#batch-2-implementation) cover the student-approved checkpoint.

| Task | Implemented and verified |
|---|---|
| B2.1 · A03 | Required labels and request text need a visible base. HTTP cases cover Arabic, combining marks, joiners, invisible values and trimmed limits. |
| B2.2 · A04 | Live account counters survive capacity pressure. Tests cover 429, expiry, recovery and the separate IP limit. |
| B2.3 · A06 | Four current entities use version checks. Reviews also check cycle 1. Concurrent edits produce one winner. |
| B2.4 · A05 | Owner-scoped submission UUIDs return the original ID on equivalent retry. Tested races, changed content and lost responses. |
| B2.5 | User list SQL selects public fields only. Equipment and request lists use projections. |
| B2.6 | Bounded pages, search and filters apply before existing screens display results. Verified all 200 requests across four pages. |
| B2.7 · A07/A08 | Cancel keeps the user draft. The technician loads equipment only on form entry and can retry independently. |

B5 retains the redesigned filters, responsive tables, full pagination controls and broader dirty-form protection. B4 retains decision history and reopening.

## Batch 3 implementation

The [Batch 3 brief and its corrections](../prompts/v0.4.0-batch-3-profiles-accounts-asset-tags.md) define this scope. [Verification](testing.md#batch-3-profiles-accounts-and-asset-tags) and [traceability](traceability_matrix.md#batch-3-implementation) hold the evidence. The student gave technical approval on 30 December 2026. [Manual acceptance](testing.md#batch-3-student-manual-testing) is pending. Release Batch 3 together with B4, which adds its audit coverage.

| Task | Implemented |
|---|---|
| Facility profile · UX-016 | Optional description, contact email and contact phone on the singleton facility. |
| User profile · UX-017 | Optional phone and specialization. System-managed creation and last login times. Read-only My account page. |
| Equipment profile · UX-019 | Required category and location on registration. Optional manufacturer, model, serial number and installation date. |
| Asset tags | Server-generated EQP tags. Clients cannot supply or change a tag. |
| Reactivation | Administrator-only, same identity, fresh login required. |
| Password change | Current password check, throttling and revocation of every session. |

| Approved removal | Attribute | Status |
|---|---|---|
| B3-C01 | User.EmployeeId | Removed from every layer, test, diagram and current rule |
| B3-C02 | User.JobTitle | Removed from every layer, test, diagram and current rule |
| B3-C03 | Facility.FacilityType | Removed from every layer, test, diagram and current rule |
| B3-C04 | Facility.Address | Removed from every layer, test, diagram and current rule |

The two B4 questions from this batch are resolved by D12 and D13 below.

## Final design corrections

The [design review](../prompts/v0.4.0-final-design-corrections.md) found six medium and eight low issues. The student approved D11 to D14 and the correction brief on 30 December 2026. The student then approved the corrections M1 to M6 and L1 to L8 and the stable design baseline. Manual checks MT-11 and MT-12 are pending.

| Decision | Rule | Delivery |
|---|---|---|
| D11 | Administrators cannot reset their own password in Manage Users. They use My account and verify the current password. Resets for other users still revoke all their sessions. | Implemented |
| D12 | B4 creates ActivityLog without `work_order_id`, `previous_assignee_id`, `new_assignee_id` and the reassignment event. v0.5.0 adds them and preserves existing records. | Implemented in B4 and v0.5.0 |
| D13 | Command-line creation of the first Administrator writes no activity event. CreatedAt is the evidence. Later operations follow the audit rules. | Implemented in B4 |
| D14 | v0.5.0 creates the PreventiveSchedule table. Its functions stay in v0.6.0. v0.9.0 adds a repeatable, duplicate-safe sensor setup command. | Table implemented in v0.5.0. Command implemented in [v0.9.0](#v090-implementation) |

| Finding | Correction |
|---|---|
| M1 | D11 enforced in the backend, hidden in the form and tested |
| M2 | `listActiveTechnicians()` and `listSpareParts(page)` [contracts](architecture.md#13-final-design-corrections) with role and resource limits |
| M3 | v0.5.0 creates PREVENTIVE_SCHEDULE before WORK_ORDER |
| M4 | ActivityLog delivered in [two stages](data_model.md#staged-schema-delivery) |
| M5 | Bootstrap exception in BR-13 and the data model |
| M6 | Sensor setup command for v0.9.0 |
| L1 | UC05, CD02 and SD06 show resets, the own-password restriction and session revocation |
| L2 | CD02 shows the session dependency and page arguments. SD03, SD04 and SD05 use the same calls |
| L3 | CD01 no longer repeats four associations as ActivityLog attributes |
| L4 | C4 levels 2 and 3 name their technologies |
| L5 | SD07 source and export match |
| L6 | AD03 review flow leaves the decision apart from the incoming arrow |
| L7 | FR-17, UC14 and SD07 report downtime and repair costs separately by source, as the v0.8.0 scope already stated |
| L8 | Stale statuses and the assignee column dependency corrected |

## Batch 4 implementation

The [student brief](../prompts/v0.4.0-batch-4-activity-log-reopening.md) defines this scope. [Verification](testing.md#batch-4-activity-log-and-reopening) and [traceability](traceability_matrix.md#batch-4-implementation) hold the evidence. The student gave technical approval on 30 December 2026. [Manual acceptance](testing.md#batch-4-student-manual-testing) is deferred.

| Task | Implemented |
|---|---|
| B4.1 ActivityLog · FE-003, D12, D13 | Append-only first stage with one typed target per event. No work order columns. Bootstrap writes no event. |
| B4.2 Event coverage | All 13 available event types. The change and its events commit in one transaction. |
| B4.3 Migration | One transactional step moves each decision, compares every value, then removes the three old columns. |
| B4.4 Reopening · FE-002 | Supervisor only, with a reason and confirmation. Starts a new Pending cycle and keeps earlier decisions. |
| B4.5 Decision history · D05 | Shown in request details to supervisors and the owner. Durations are calculated, never stored. |
| B4.6 Activity log page | Administrators only, with filters and bounded pages. Uses the current interface style. |
| Unchanged updates | Saving a user, facility or equipment record with the same normalized data succeeds without a write, version change or event. The student requested this [correction](../prompts/v0.4.0-batch-4-activity-log-reopening.md#follow-up-unchanged-updates) after approval. |

The approved event list has no submission, login or logout event, so none is recorded. The request row is the evidence of a submission.

## Batch 5 implementation

The [student brief](../prompts/v0.4.0-batch-5-ui-redesign.md) defines this scope. The [design system](design_system.md) documents the result. [Verification](testing.md#batch-5-interface-redesign) and [traceability](traceability_matrix.md#batch-5-implementation) hold the evidence. Student review and [manual acceptance](testing.md#batch-5-student-manual-testing) are pending.

| Task | Implemented |
|---|---|
| Design system · UX-010/013/022 | Tokens, components, icons and patterns for every existing page and later modules |
| Navigation · UX-012/014/023 | Collapsible sidebar, phone drawer, breadcrumb and profile menu. Role menus and starting pages. Sign Out in the sidebar and the profile menu |
| Lists · UX-001/003/005/006/007/015/021 | Compact tables that become cards when narrow, separate details, labeled statuses, search and filters |
| Totals · UX-015 | Clickable totals per status from the API, limited by role |
| Pagination · UX-028 | One control for every list |
| Activity log · UX-029 | Four columns and a side panel with full details |
| Equipment form · UX-018/019 | Searchable Category and Location with custom values. Category stays in the details |
| Forms and feedback · UX-002/004/024/025/026 | Inline validation, confirmation, unsaved changes guard, conflict comparison and accurate messages for unchanged saves |
| Formats · UX-008/009/016/017/027 | One format for dates, times, numbers and IDs. Mixed Arabic and English text keeps its order |

UX-020 stays in v0.8.0. Costs join UX-027 with reporting.

The student then requested the [final refinements](../prompts/v0.4.0-batch-5-ui-redesign.md#follow-up-final-refinements):

| Task | Implemented |
|---|---|
| List search | Ignores the case of English letters in Users, Equipment, Requests and Activity log. This replaces the earlier case-sensitive rule |
| Sign-in panel | A gauge face, the wordmark, the product name and one sentence |
| Logo | One MMS wordmark on every page and in the browser tab |
| Browser tests | Stored in [tests/browser](../tests/README.md#run-the-browser-tests) |

## Approved decisions for later releases

The student approved D15 and D16 on 30 December 2026. v0.7.0 implements D15 and v0.9.0 implements D16.

| Decision | Rule | Delivery |
|---|---|---|
| D15 | Administrators manage spare part inventory and prices. Supervisors may view spare parts and costs. Technicians working on an assigned InProgress order see part details and available quantities without prices. Approved maintenance history access and parts usage stay unchanged. Enforce these limits in the backend. | v0.7.0 |
| D16 | The sensor setup command can run repeatedly. It skips a sensor type already registered for the same equipment and preserves existing sensors and readings. One equipment record may have several approved sensor types. | v0.9.0 |

## Mandatory gates for v0.5.0

- Reopening must refuse a request with a linked work order, inside the same write transaction.
- Test order creation racing with reopening. Only one may succeed.
- Rebuild ACTIVITY_LOG with the work order columns and compare every existing record on a populated copy.

All three gates pass. See the [verification](testing.md#v050-work-orders).

## Approved decisions for v0.5.0

The student approved these on 30 December 2026. All are implemented.

| Decision | Rule |
|---|---|
| D17 | The Jordanian dinar (JOD) is the only currency. Every cost shows it with three decimals. It is not stored, and later price and cost fields follow the same rule. |
| D18 | A completed work order cannot be corrected. MMS warns before completion. |
| D19 | Completing a work order does not change the equipment status. An administrator changes it on the equipment record. |

## v0.5.0 implementation

The [student brief](../prompts/v0.5.0-work-orders.md) defines this scope. [Traceability](traceability_matrix.md#v050-implementation) holds the mapping. Released in PR #7, merge `b09499d`. Initial student visual review completed. Formal [manual acceptance](testing.md#v050-student-manual-testing) is pending.

| Task | Implemented |
|---|---|
| Corrective orders · FR-08, BR-04 | One order per approved request, with a technician and a priority. The request can no longer be reopened |
| Execution · FR-09, BR-06, D08 | Start and complete own orders. Details, additional cost and an explicit answer about a shutdown |
| Review · FR-10 | Totals, filters, progress and a final review by a supervisor |
| Reassignment · D02, D07, A02 | Open orders only, with a reason and an event. Accounts with open orders are protected |
| Activity log · D12 | Three columns and the reassignment event. Every earlier record is kept |
| Landing page · D09 | Technicians start on My work orders |

Preventive orders, parts, total costs and reports stay in their planned releases.

## v0.6.0 implementation

The [student brief](../prompts/v0.6.0-preventive-maintenance.md) defines this scope. [Traceability](traceability_matrix.md#v060-implementation) holds the mapping. Merged by PR #9 at `9a622cb` and tagged. Student review and manual acceptance are pending.

| Task | Implemented |
|---|---|
| Schedules · FR-11 | Add, edit, deactivate and reactivate a task, interval and next due date for one piece of equipment |
| Due work · FR-12 | Overdue and upcoming schedules, most urgent first, with search, filters and totals |
| Preventive orders · FR-08, BR-04, BR-07 | One order per due date, which moves the schedule to its next date. Execution is the same as for corrective orders |

### v0.6.0 approved defaults

The approved design did not settle these points. The student approved them on 31 December 2026. D20 replaces the first default for the task text.

| Point | Default |
|---|---|
| Overdue | Due before today, using the local date of the server. Work due today is Upcoming |
| Upcoming | Every active schedule that is not overdue, without a limit in days |
| Next date | Due date plus interval, as BR-07 says. A schedule that is several intervals late therefore stays overdue until each due date has an order or a supervisor edits the date |
| Limits | Interval from 1 to 3650 days. Due date from 2000 to 2100. A past due date is allowed. If an order moves the date past 2100, that date may stay when the schedule is edited, as approved on 31 December 2026 |
| Used due date | A schedule cannot return to a due date that already has an order |
| Task text · D20 | A preventive order saves the task of its schedule when it is created and never changes it. This follows D18. An older order keeps its text only when the original is [proved](data_model.md#v090-scheduled-task-migration). Otherwise it shows the current text with the label "Current schedule task. The original was not recorded." The first default showed the current text for every order |
| Activity log | No schedule events, because the approved event list has none |

## v0.7.0 implementation

The [task prompt](../prompts/v0.7.0-spare-parts-costs.md) defines this increment. The implementation is merged into `dev` at `bfd5177` and tagged. The regression fix is merged by PR #11 at `8f90ace` and tagged `v0.7.1`. The [test record](testing.md#v070-browser-regression) holds the build, integration and browser results. Student review and manual acceptance remain pending.

| Task | Implemented |
|---|---|
| Inventory · FR-13, D15 | Administrator list, create and update. Supervisors may read stock and prices. |
| Part usage · FR-14, BR-08 | Assigned technician can select quantities only for their own InProgress order. Completion rejects duplicate or insufficient quantities. |
| Cost · FR-15, BR-09 | Usage stores price at completion; stock deduction, usage, maintenance record and completion share one transaction. Supervisor work order details calculate parts and total costs. |

## v0.8.0 implementation

The [task prompt](../prompts/v0.8.0-history-reporting.md) defines this increment. [Traceability](traceability_matrix.md#v080-implementation) holds the mapping. It is merged into `dev` by PR #12 at `371d273`. The test record followed in PR #13 at `0eab18e`, tagged `v0.8.0`. Student review and manual acceptance are pending.

| Task | Implemented |
|---|---|
| History · FR-16, BR-12, UX-020 | Completed and reviewed work of both sources in the equipment details, in pages. Technicians read a summary |
| Dashboard · FR-18, D09, UX-023 | Totals by status, requests waiting longest, next schedules, recent work and the newest sensor alerts. First page for administrators and supervisors |
| Reports · FR-17, D05, D08, L7 | First response, review cycles, and downtime and cost for each source |

### v0.8.0 approved defaults

The approved design did not settle these points. The student approved all five on 31 December 2026, and the code uses them. One earlier point is closed: FR-18 requires sensor alerts on the dashboard, and the [integration](testing.md#v080-and-v090-integration) with v0.9.0 added them.

| Point | Default |
|---|---|
| History for technicians | Type, completion time, maintenance details and downtime. No cost, because D15 hides prices from them |
| Links for administrators | None to requests, work orders or schedules, which they cannot open |
| Report period | All recorded work, without a date filter |
| Average duration | The mean of all answered requests or decided cycles, with the longest beside it |
| Short lists | Five entries each |

**BR-12 wording.** BR-12 and UC04 did not say what a summary contains, so the full maintenance details in the history seemed to conflict with them. On 31 December 2026 the student approved wording that names the fields, and a hint beside the maintenance details. Access is unchanged.

## v0.9.0 implementation

The [student brief](../prompts/v0.9.0-simulated-iot-monitoring.md) defines this scope. [Traceability](traceability_matrix.md#v090-implementation) holds the mapping. It is integrated with v0.8.0 and merged into `dev` by PR #14 at `1f37b4d`. The [final quality review](testing.md#final-quality-review) followed in PR #15 at `f0d078c`, tagged `v0.9.0`. Student review and manual acceptance are pending.

| Task | Implemented |
|---|---|
| Sensor setup · D14, D16 | Repeatable command and a version-controlled list |
| Simulation · FR-19, BR-11 | Internal scheduler and worker. A value above the threshold creates one linked alert. A value equal to it does not |
| Monitoring · FR-20, BR-12 | Sensor monitoring page with alerts, filters, search and details, and a Sensors panel on the equipment page |

### v0.9.0 approved decisions

The student approved these choices on 31 December 2026 in the [closure brief](../prompts/v0.9.0-simulated-iot-monitoring.md#closure). They fill gaps in the approved documents.

| Topic | Decision |
|---|---|
| Sensor list | Eight sensors of type Temperature, Vibration and Pressure on five equipment records, with sample thresholds. They are [simulation values, not safety limits](../config/README.md#sample-thresholds) |
| Missing equipment | The command skips and names a tag that does not exist. A later run adds it |
| Interval and values | One cycle per minute, with about 3% of readings above the threshold |
| Growth | Readings are kept forever. Eight sensors add about 11,500 rows a day |
| Alert handling | Alerts are read-only. They cannot be acknowledged or closed |
| Out-of-service equipment | Its active sensors still produce readings |
| Sensor management | None. `is_active` and thresholds exist in the database, but no page or command changes them for an existing sensor |
| Refresh | The monitoring page updates when the user selects Refresh. It shows the time of the last successful load |
| New sensors | A sensor without any reading makes its equipment page [slower](testing.md#v090-limits) until the next cycle |
| Diagrams | CD02 now shows the totals, equipment sensors and setup operations. The ERD now shows one sensor of each type per equipment |
