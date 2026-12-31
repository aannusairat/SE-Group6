# MMS — Use Case Descriptions

The [overall diagram](../uml/Use%20Case%20Diagram/UCD01_overall.drawio) covers the 21 main use cases. UC05, UC09, UC12 and UC16 include activation, reopening, reassignment and decision history. Two detailed views elaborate central workflows: [Maintenance Planning](../uml/Use%20Case%20Diagram/UCD02_maintenance_planning.drawio) and [Execution and Monitoring](../uml/Use%20Case%20Diagram/UCD03_maintenance_execution.drawio). UC and D identifiers are retained in Draw.io node IDs and in this document for traceability, but are hidden from use case node labels. The three human actors are Administrator, Supervisor and Technician, associated directly with their allowed use cases. Time (Periodic Trigger) represents the periodic trigger, not a user role or an external software system. FR-19 is shown as an internal periodic system behavior (UC19) triggered by Time; the IoT simulator runs inside MMS and is not initiated by viewing alerts. All protected human use cases require an active authenticated session and the appropriate role and resource access. Login itself is not a repeated include.

## UC01 — Log In

- **Primary actor:** Registered user (any of the three roles, before session establishment)
- **Requirements:** FR-01
- **Precondition:** User provides registered credentials; no current session is required.
- **Main success scenario:** Verify credentials and active state; establish session and record LastLoginAt in UTC. Open the available role-specific landing page under D09.
- **Alternative flow:** Wrong credentials or inactive account: deny access.
- **Postcondition:** Authenticated session.

## UC02 — Log Out

- **Primary actor:** Any authenticated MMS role
- **Requirements:** FR-01
- **Precondition:** Authenticated session.
- **Main success scenario:** End the session and return to login.
- **Alternative flow:** Expired session: return to login.
- **Postcondition:** Session ended.

## UC03 — View Equipment

- **Primary actor:** Any authenticated MMS role
- **Requirements:** FR-05
- **Precondition:** Authenticated.
- **Main success scenario:** List and select equipment; show details and status.
- **Alternative flow:** No matching equipment: empty result.
- **Postcondition:** Equipment information displayed.

## UC04 — View Maintenance History

- **Primary actor:** Any authenticated MMS role
- **Requirements:** FR-16
- **Precondition:** Authenticated.
- **Main success scenario:** Select equipment; show completed work summaries with the fields BR-12 allows for the role.
- **Alternative flow:** No completed work: empty history.
- **Postcondition:** History displayed. A technician sees only the BR-12 summary fields and cannot open another technician's request or work order from it.

## UC05 — Manage User Accounts

- **Primary actor:** Administrator
- **Requirements:** FR-02
- **Precondition:** Administrator authenticated.
- **Main success scenario:** Create or edit a profile, assign one role, deactivate or reactivate an account. Require fresh login on reactivation. Reset the password of another account when needed and revoke its sessions. Record sensitive changes atomically. Apply D10 profile validation and check active assignments in the same transaction.
- **Alternative flow:** Reject a duplicate email, stale version, invalid role, change stranding an open order, reset of the administrator’s own password or change that would leave no active Administrator. Direct the administrator to UC20 for their own password. Keep the account and session intact on rejection. An Administrator may deactivate or demote themselves when another active Administrator remains.
- **Postcondition:** Account changes saved.

## UC06 — Update Facility Information

- **Primary actor:** Administrator
- **Requirements:** FR-03
- **Precondition:** Administrator authenticated; single facility exists.
- **Main success scenario:** View and change the facility profile, including name, location and optional fields. Validate D10 limits and the current version.
- **Alternative flow:** Invalid details: reject.
- **Postcondition:** Facility details updated.

## UC07 — Manage Equipment

- **Primary actor:** Administrator
- **Requirements:** FR-04
- **Precondition:** Administrator authenticated.
- **Main success scenario:** Register equipment with Category and Location. Generate the immutable tag and RegisteredAt. Edit permitted profile fields and status using the current version.
- **Alternative flow:** Resolve tag collisions on the server. Reject client-supplied tags, stale versions and invalid information.
- **Postcondition:** Equipment stored.

## UC08 — Manage Spare Parts

- **Primary actor:** Administrator. A supervisor can read inventory, unit prices and stock (D15).
- **Requirements:** FR-13
- **Precondition:** Administrator or supervisor authenticated to browse. Only an administrator may register or edit.
- **Main success scenario:** Browse the paged inventory. Register or edit a spare part, unit price and stock quantity. Supervisors may browse but cannot change inventory. A technician may browse unpriced details and available quantities only while they have an assigned InProgress work order.
- **Alternative flow:** Negative price or stock: reject.
- **Postcondition:** Inventory data saved.

## UC09 — Review and Reopen Maintenance Requests

- **Primary actor:** Supervisor
- **Requirements:** FR-07, FR-17
- **Precondition:** Supervisor authenticated; submitted request exists.
- **Main success scenario:** View requests and decision history. Approve or reject a Pending cycle with confirmation and a rejection reason when applicable. A supervisor may confirm reopening a rejection or an approval without an order and give a reason. Append the event and update state atomically.
- **Alternative flow:** Reject stale cycles, repeated decisions, linked approvals and invalid reasons. Refresh the saved state after conflict or uncertain response.
- **Postcondition:** Approved or Rejected, or Pending in a new cycle. First and cycle response times remain derivable.

## UC10 — Manage Preventive Schedules

- **Primary actor:** Supervisor
- **Requirements:** FR-11
- **Precondition:** Supervisor authenticated; registered equipment exists.
- **Main success scenario:** Create, update or deactivate schedule with task, positive interval in days and next due date.
- **Alternative flow:** Invalid interval/date or equipment: reject.
- **Postcondition:** Schedule saved.

## UC11 — View Preventive Activities

- **Primary actor:** Supervisor
- **Requirements:** FR-12
- **Precondition:** Supervisor authenticated.
- **Main success scenario:** List active upcoming and overdue schedules based on current date.
- **Alternative flow:** No scheduled activities: empty result.
- **Postcondition:** Due activities displayed.

## UC12 — Create, Assign and Reassign Work Orders

- **Primary actor:** Supervisor
- **Requirements:** FR-08
- **Precondition:** Supervisor authenticated and active technician available. Creation requires an approved request or active schedule. Reassignment requires an existing Assigned or InProgress order.
- **Main success scenario:** Select exactly one valid source; derive equipment; choose from the active technician list, which shows names only; set priority and assign technician; save Assigned order. If preventive, advance schedule due date in same transaction.
- **Alternative flow:** Source invalid, duplicate occurrence/request, or inactive technician: no write.
- **Postcondition:** Assigned order created; next schedule date advanced only for preventive source.
- **Reassignment flow:** Keep the source and due date unchanged. For reassignment, the supervisor selects an Assigned or InProgress order, confirms a different active technician and supplies a reason. Check the version, eligibility and status in the write transaction. Preserve status, start and maintenance data. Append the actor, UTC time, reason and both assignees atomically. Cancel without writes or reject stale, invalid, Completed or Reviewed orders. The former assignee immediately loses progress access.

## UC13 — Monitor & Review Work Orders

- **Primary actor:** Supervisor
- **Requirements:** FR-10
- **Precondition:** Supervisor authenticated.
- **Main success scenario:** View work order statuses; select completed work and review it.
- **Alternative flow:** Not Completed: do not change to Reviewed.
- **Postcondition:** Work status displayed or reviewed.

## UC14 — View Dashboard & Reports

- **Primary actor:** Administrator or Supervisor
- **Requirements:** FR-17, FR-18
- **Precondition:** Administrator or supervisor authenticated.
- **Main success scenario:** Show equipment, requests, orders, upcoming maintenance, alerts and metrics: first response time and cycle durations, and equipment downtime and repair cost, each reported separately for corrective and preventive work.
- **Alternative flow:** No data: show empty/zero as appropriate; an unanswered cycle has no duration. Retain first response after reopening.
- **Postcondition:** Operational summaries displayed.

## UC15 — View Sensor Readings & Alerts

- **Primary actor:** Administrator or Supervisor
- **Requirements:** FR-20
- **Precondition:** Administrator or supervisor authenticated.
- **Main success scenario:** View readings and alerts with equipment and source reading.
- **Alternative flow:** No readings/alerts: empty result.
- **Postcondition:** Sensor information displayed.

## UC16 — Submit & Track Own Requests

- **Primary actor:** Technician
- **Requirements:** FR-06
- **Precondition:** Technician authenticated; registered equipment for submission.
- **Main success scenario:** Submit equipment, description and a persistent submission UUID. Store authenticated technician, submission time and Pending. View own requests, status and decision history. Identical replay returns the original ID. Changed payload with the same key returns 409.
- **Alternative flow:** Invalid equipment/description: reject; other technician's request: deny access.
- **Postcondition:** New request recorded or own request status displayed.

## UC17 — View & Start Assigned Work Orders

- **Primary actor:** Technician
- **Requirements:** FR-09
- **Precondition:** Technician authenticated; order assigned to them.
- **Main success scenario:** List assigned work; start an Assigned order; save InProgress and start timestamp.
- **Alternative flow:** Not assigned to user or wrong status: deny change.
- **Postcondition:** Assigned orders displayed or order started. Recheck current ownership on every progress action, including after reassignment.

## UC18 — Complete Work Order

- **Primary actor:** Technician
- **Requirements:** FR-09, FR-14, FR-15, FR-16, FR-17
- **Precondition:** Technician authenticated; own InProgress work order.
- **Main success scenario:** Record maintenance details, actual shutdown time for either source or zero without shutdown and nonnegative other costs; optionally select positive used-part quantities from the unpriced inventory; validate stock, capture each current unit price and calculate cost; atomically complete with timestamp and deduct stock; make history available.
- **Alternative flow:** Missing details, invalid downtime or quantities, insufficient stock, incorrect status/owner: reject completion and preserve consistency.
- **Postcondition:** Order Completed with recorded details and cost; stock adjusted once when parts are recorded; history available.

## UC19 — Process Simulated Sensor Readings

- **Trigger:** Time (Periodic Trigger); the simulation is executed by the internal IoT component.
- **Requirements:** FR-19
- **Precondition:** The one-time setup command has registered sensors for existing equipment. The internal simulation worker runs.
- **Main success scenario:** At configured interval generate and store reading per active sensor; evaluate its threshold; create linked alert if exceeded.
- **Alternative flow:** No active sensors: no readings; failed write: avoid incomplete or duplicate record.
- **Postcondition:** Reading stored; alert generated only when threshold exceeded.

## UC20 — Change own password

- **Actor:** Any active account, through My account. **Requirement:** FR-01.
- Verify the current password and new password policy. Commit the new hash and PasswordChanged event together. Revoke all sessions and require login. Invalid credentials or stale state leave the account unchanged.

## UC21 — Read administrative activity

- **Actor:** Administrator. **Requirement:** FR-21, BR-13.
- Read paged general events by time, actor or event type. Exclude request decisions and all secrets. Deny other roles. The first Administrator created from the command line has no event (D13). UC09 and UC16 provide the separate history projection.

## Detailed sub-cases

| ID | Related use case | Relationship and behavior |
|---|---|---|
| D01 | UC12 | Include: validate exactly one eligible source, matching equipment, unique request/occurrence, active technician and valid priority. |
| D02 | UC12 | Extend when preventive source is selected; advance next due date as part of the same transaction, mandatory on this branch (BR-07). |
| D03 | UC18 | Include: required maintenance details and additional repair cost (zero allowed). |
| D04 | UC18 | Include: compute cost from usage-time prices and other cost, with no optional-parts assumption. |
| D05 | UC18 | Extend when parts are used; validate positive quantities and available stock, store price at usage and deduct once. |
| D06 | UC18 | Extend if downtime occurs; record both actual UTC endpoints with end at or after start. Use zero for no shutdown. Never substitute order duration. |
| D07 | UC19 | Include: compare each generated reading against its configured threshold. |
| D08 | D07 | Extend if reading exceeds the threshold; store linked alert. |
| D09 | UC09 | Extend when a pending request is rejected; a rejection reason is mandatory for this outcome (BR-03). |

Approval/rejection, starting versus viewing, administrative CRUD operations and report filters are alternative paths or steps rather than artificial includes. A request awaiting its first decision has no first response time; zero downtime is represented when no downtime occurs. The eventual sequence/activity/class diagrams and tests must realize these flows. No execution or runtime validation is asserted here.

## Behavioral diagrams

| Scenario | Use cases | Sequence | Activity |
|---|---|---|---|
| Authentication and password change | UC01, UC02, UC20 | [SD01](../uml/Sequence%20Diagram/SD01_authentication.drawio) | — |
| Administration | UC05, UC06, UC07, UC21 | [SD06](../uml/Sequence%20Diagram/SD06_administration.drawio) | — |
| Reporting | UC14 | [SD07](../uml/Sequence%20Diagram/SD07_reporting.drawio) | — |
| Corrective maintenance | UC16, UC09, UC12 | [SD02](../uml/Sequence%20Diagram/SD02_corrective_maintenance.drawio) | [AD01](../uml/Activity%20Diagram/AD01_corrective_maintenance.drawio) |
| Preventive maintenance | UC10, UC11, UC12 | [SD03](../uml/Sequence%20Diagram/SD03_preventive_maintenance.drawio) | [AD02](../uml/Activity%20Diagram/AD02_preventive_maintenance.drawio) |
| Execute, reassign and review orders | UC12, UC17, UC18, UC13 | [SD04](../uml/Sequence%20Diagram/SD04_work_order_execution.drawio) | [AD03](../uml/Activity%20Diagram/AD03_work_order_execution.drawio) |
| Internal IoT monitoring | UC19, UC15 | [SD05](../uml/Sequence%20Diagram/SD05_internal_iot_monitoring.drawio) | [AD04](../uml/Activity%20Diagram/AD04_internal_iot_monitoring.drawio) |

These diagrams model the core behavior; CRUD and reporting remain covered by their existing use cases. Service operations are represented in the [application service class diagram](../uml/Class%20Diagram/CD02_application_services.drawio), while persistent domain entities and invariants are represented in the [domain class diagram](../uml/Class%20Diagram/CD01_domain_model.drawio) and [ERD](../uml/ERD/erd_diagram.drawio). The [traceability matrix](traceability_matrix.md) records which use cases are implemented.

### List behavior

UX-015 applies to user accounts, equipment, the technician’s own requests and the supervisor’s review queue. Apply authorization before paging. Return bounded summaries with a stable ID tie-breaker and expose details separately. CD02 uses a page argument for these lists. SD02 shows the two request calls. Batch 5 implements these lists with totals and numbered pages (UX-028).
