# MMS Data Model

The [ERD](../uml/ERD/erd_diagram.drawio) is derived from the [domain class diagram](../uml/Class%20Diagram/CD01_domain_model.drawio). It contains 13 tables and shows the complete final design. All 13 tables exist since v0.9.0. See the [delivery stages](#staged-schema-delivery). Services, enumerations and transient session state are not separate domain tables. Enum values are constrained during implementation.

## Normalization
- Each field stores one value (1NF). Used spare parts use a junction table with the composite key (work_order_id, spare_part_id); quantity and the historical unit price depend on that usage (2NF).
- Non-key attributes describe their own entity (3NF). Equipment, facility, user and part details are referenced rather than duplicated. Two values are saved as they were at that moment, because their source can change later: the unit price of a used part and the scheduled task of a preventive order. Work order equipment is derived from its sole request or schedule source. The source equipment is fixed after creation; to move a preventive schedule to different equipment, deactivate it and create a new schedule.
- Total cost, response time, downtime and equipment maintenance history are derived, not stored redundantly. A maintenance record is created on completion, with work_order_id as its primary and foreign key and both downtime timestamps null for zero downtime.

## Main constraints
- After initialization the account service enforces at least one active Administrator across USERS rows in a single write transaction. BR-02 requires no additional columns or tables.
- Unique user email, equipment asset tag, corrective request per order, preventive (schedule_id, scheduled_due_date), used-part pair, sensor (sensor_id, recorded_at), alert per reading and maintenance record per work order. Apply source uniqueness only to non-null source keys (filtered/partial unique indexes if needed).
- Exactly one work order source; scheduled_due_date is present only for preventive orders, and scheduled_task is allowed only for them. Create the order and advance the schedule in a single transaction.
- Use positive part quantities and interval days, nonnegative stock and costs, and valid paired downtime timestamps. Completion, usage records, stock changes and maintenance record creation are atomic.
- Enforce role/ownership checks and lifecycle transitions in the application service layer. Keep historical unit price at usage even if inventory price later changes.
- The sensor worker stores readings and linked alerts atomically; retries reuse the sample timestamp to prevent duplicates. Threshold exceeded generates an alert. No severity classification or external IoT dependency is required by the revised requirements.
- Authentication uses server-side transient session state and salted adaptive password hashes. Protected operations check the active user, role and resource access.

The diagram is a logical relational model; concrete SQL types, checks, indexes and migrations will be finalized and tested during implementation.

## Profile fields

Existing keys and fields remain. Preserve unknown historical dates as NULL. New timestamps are system-managed UTC instants. Display local dates and times consistently. InstallationDate is a calendar date without timezone conversion. Apply D10 limits in UTF-16 code units after trimming. Map optional blanks to NULL. Reject visually empty required labels, including invisible-only or combining-only strings. Preserve multilingual spelling and legitimate combining marks.

| Record | Fields and validation |
|---|---|
| Facility | Description (2000), ContactEmail (254, email syntax), ContactPhone (30, international text) are optional. Keep name, location and singleton ID 1. Location carries the place or address text. |
| User | PhoneNumber (30) and Specialization (100) are optional. UserId and the unique email identify an account. CreatedAt is required on creation and nullable for legacy accounts. LastLoginAt is nullable until successful authentication. Only Role governs permissions. Specialization is informational. |
| Equipment | Category (100) and Location (200) are required on registration. Legacy NULL values remain valid on unrelated edits. Manufacturer, Model and SerialNumber (100 each) and InstallationDate are optional. RegisteredAt is required on creation and nullable for legacy rows. SerialNumber has no uniqueness requirement. |

Facility.Name, User.FullName and Equipment.Name expand from 100 to 150. Facility.Location remains 200. Email remains 254 and descriptions 2000. Preserve the existing tag and password constraints. B2 handles visibility and trimming. B3 must align HTML, DTOs, domain validation, EF lengths and SQLite name checks in the same release. Preserve existing valid values and identifiers without truncation. Test upgrades and boundaries at 100, 101, 150 and 151.

The student approved four removals on 30 December 2026 in the [Batch 3 corrections](../prompts/v0.4.0-batch-3-profiles-accounts-asset-tags.md#follow-up-corrections-and-closure): User.EmployeeId, User.JobTitle, Facility.FacilityType and Facility.Address. They duplicated existing identity, role and location data. No replacement fields or lookup tables were added.

## Tags, submissions and concurrency

Allocate the next positive decimal suffix after the highest canonical EQP tag, starting at 1. Use at least six digits, from EQP-000001 through EQP-999999 then EQP-1000000. Never wrap or truncate. Under the SQLite writer, skip occupied values using the existing NOCASE unique index. Retry a tag collision with the next value in a fresh transaction. Fail safely on numeric exhaustion. Preserve all legacy tags, including noncanonical values. Reject client tag fields on registration and update.

Every request has a mandatory submitted_by foreign key to the authenticated technician who submitted it. Deactivation preserves that link. Sensor thresholds generate alerts linked to readings only. New submissions require a client-generated UUID retained across retries. Store submission_id with a unique filtered index on (submitted_by, submission_id). Legacy rows retain NULL. Compare equipment ID and trimmed description with the immutable original under the write transaction. Identical replay returns the original request ID and success without another event. Different content returns 409. Never infer duplicates from description alone.

Use positive integer version fields on Facility, User, Equipment, MaintenanceRequest, WorkOrder, PreventiveMaintenanceSchedule and SparePart. Initialize at 1, compare the expected version on every mutable command and increment on success. Use conditional writes and roll back on mismatch. Login metadata updates atomically without replacing profile fields. Keep status, stock, source eligibility and authorization checks inside the transaction. A conflict returns 409 with a specific problem type and a fresh read before retry.

## ActivityLog

ACTIVITY_LOG is the thirteenth table. Each row records one committed event. All references use restricted foreign keys. Actor is always the authenticated user, including historical users who later become inactive. The table below is the final contract. B4 and v0.5.0 delivered it in [two stages](#staged-schema-delivery). Target columns are nullable individually. Exactly one target is required and must match the event family.

| Column | Type and constraint |
|---|---|
| activity_id | INTEGER primary key, generated, immutable |
| actor_id | INTEGER required FK USERS.user_id |
| occurred_at | UTC timestamp required, server supplied |
| event_type | Required enum with the closed event list below |
| target_user_id, facility_id, equipment_id, request_id, work_order_id | Nullable INTEGER FKs to the corresponding primary keys |
| review_cycle | Positive INTEGER required only for request events |
| reason | Nullable text, required only for rejection, reopening and reassignment, visible trimmed text up to 2000 UTF-16 units |
| previous_assignee_id, new_assignee_id | Nullable INTEGER FKs to USERS, both required and distinct only for reassignment |

Account events are UserCreated, UserUpdated, RoleChanged, UserDeactivated, UserReactivated, PasswordReset and PasswordChanged. FacilityUpdated targets Facility. EquipmentRegistered and EquipmentUpdated target Equipment. RequestApproved, RequestRejected and RequestReopened target MaintenanceRequest. WorkOrderReassigned targets WorkOrder from v0.5.0. Record distinct actions once each. An update that changes nothing is not an action and records no event. A password reset always is. Store no payload snapshots, credentials or tokens.

Index (occurred_at, activity_id), (actor_id, occurred_at), and each target FK with activity_id. Filtered unique indexes on (request_id, review_cycle) allow one approval or rejection combined per cycle and one reopening per new cycle. Order events by activity_id for equal timestamps. Appending is the only application write. Retain records for system lifetime.

## Assignment and downtime

D07 uses the WorkOrder version and the same SQLite writer as account changes. Validate the supervisor, confirmation, visible reason, expected version, open status and different active technician. Update only the assignment and version and append WorkOrderReassigned with both identities, actor, UTC time and reason. Preserve original start, current status and maintenance data. Recheck the current assignee on every progress command. Reject deactivation or role changes that leave an Assigned or InProgress order without an eligible technician.

D08 applies to both sources. Record actual shutdown endpoints in UTC on the completion record, both absent for zero or both present with end at or after start. Compute the difference independently of work duration. Group downtime and total cost by the immutable request or schedule source for reporting. Capture corrective downtime in v0.5.0, extend to preventive work in v0.6.0 and report separately in v0.8.0.

## Review cycles and migration

Start at cycle 1. Require expected version and cycle on review, reopening and corrective order creation. Under the SQLite writer, recheck the supervisor, current state and linked order. A decision changes Pending to Approved or Rejected and appends the matching event. A confirmed reopening with a reason increments the cycle, sets Pending and appends RequestReopened for the new cycle. A linked order blocks reopening. Before Work Orders exist there are no linked orders. Once available, check the order FK in the same transaction as the transition. Concurrent order creation and reopening must yield one winner.

Keep current status as the workflow state. Derive reviewer, response timestamp and reason from the decision event. First response uses the first decision minus submitted_at. Cycle 1 starts at submission. Subsequent cycles start at their reopening event. An unanswered cycle has no duration. Reject timestamps preceding the cycle start.

On an isolated upgrade, backfill one decision event per terminal legacy request using its original reviewer, timestamp and reason. Pending rows have no decision. Verify counts, FKs, state and exact values before removing reviewed_by, responded_at and rejection_reason from MAINTENANCE_REQUEST. Rebuild SQLite constraints and indexes transactionally. Preserve original keys and tags. Abort on inconsistent rows and restore from backup on failure. Never fabricate missing history.

## Batch 2 physical migration

[AddReliabilityControls](../src/backend/Data/Migrations/20261230085424_AddReliabilityControls.cs) adds positive `version` columns to FACILITY, USERS, EQUIPMENT and MAINTENANCE_REQUEST. Existing and new records start at 1. Requests also start at `review_cycle` 1. The nullable `submission_id` stores UUIDs as SQLite text. The unique filtered index applies to `(submitted_by, submission_id)` where the identifier is present. Existing submissions retain NULL. AddActivityLog later moved the original decision fields into ACTIVITY_LOG.

SQLite adds the columns with inline checks and creates the index in the migration transaction. This avoids rebuilding referenced tables. The [EF mapping](../src/backend/Data/MmsDbContext.cs) treats versions, review cycle and request status as concurrency tokens. A changed edit, deactivation or decision advances the version once. A user, facility or equipment edit with the same normalized values keeps the version and writes nothing. A credential rehash also advances the account version. Identical submission replay returns the original ID without changing the version.

Back up the target database before applying the migration with the [local setup](../README.md#43-run-mms-locally). Downgrading removes the version, cycle and submission fields, including retry identifiers. The [verification](testing.md#batch-2-reliability-and-security) used isolated SQLite files.

## Staged schema delivery

The ERD and CD01 describe the finished system. Each release creates only the tables it needs (D12, D14). SQLite rejects a write to a table whose foreign key names a missing table, even when the value is NULL. A reference therefore waits until its parent table exists. Do not add placeholder tables, omit a foreign key or disable foreign key enforcement in the application to work around this.

| Release | Tables added | State |
|---|---|---|
| v0.1.0 to v0.4.0 and Batch 3 | FACILITY, USERS, EQUIPMENT, MAINTENANCE_REQUEST | Implemented |
| B4 | ACTIVITY_LOG, first stage | Implemented |
| v0.5.0 | PREVENTIVE_SCHEDULE, WORK_ORDER, MAINTENANCE_RECORD. Completes ACTIVITY_LOG | Implemented |
| v0.6.0 | None. Adds schedule functions to the existing table | Implemented, in review |
| v0.7.0 | SPARE_PART, WORK_ORDER_SPARE_PART | Implemented, in review. [Upgrade checked](testing.md#v070-browser-regression) |
| v0.9.0 | SENSOR, SENSOR_READING, ALERT. Adds `scheduled_task` to WORK_ORDER | Implemented, in review. [Sensor upgrade](testing.md#v090-simulated-iot-monitoring-and-alerts) and [task upgrade](testing.md#scheduled-task-and-summary-wording) checked |

**ACTIVITY_LOG in B4.** Omit `work_order_id`, `previous_assignee_id`, `new_assignee_id` and the WorkOrderReassigned event. Only `work_order_id` depends on WORK_ORDER. The assignee columns reference USERS and wait because only reassignment uses them. Require exactly one of the four available targets, matching the event family.

**ACTIVITY_LOG in v0.5.0.** Create PREVENTIVE_SCHEDULE before WORK_ORDER, then complete the log. SQLite cannot alter a CHECK constraint, so rebuild the table to extend the event list, target rule and assignee rules. Copy every row with its original key, actor, time, event, target, cycle and reason. Set the three new columns to NULL. Recreate the indexes and restricted foreign keys. Before release, test the upgrade on a populated copy and compare row counts and values. Run foreign key and integrity checks and confirm that the application still only appends. No other table references ACTIVITY_LOG.

**Bootstrap (D13).** The command that creates the first Administrator writes no event. `USERS.created_at` is its evidence. Never insert an invented actor or event. Every later operation in the event list is recorded.

### v0.7.0 physical migration

`AddSparePartsCosts` creates `SPARE_PART` and `WORK_ORDER_SPARE_PART`. Spare parts have a positive version, a visible name, optional description, JOD unit price with at most three decimals and nonnegative stock. The usage table has the composite key `(work_order_id, spare_part_id)`, positive quantity, historical unit price and restricted foreign keys to both parent rows. Inventory is deducted and usage is inserted in the same transaction that completes the work order. The [upgrade check](testing.md#v070-browser-regression) on a populated copy passed.

**Sensors (D14).** The v0.9.0 setup command registers simulated sensors for existing equipment from a version-controlled configuration. It runs in one transaction. It skips a sensor type already registered on that equipment, so a second run adds nothing and leaves existing sensors, thresholds and readings unchanged. Different approved sensor types can share one equipment record (D16). It needs no extra entity and no administration screen.

### v0.9.0 physical migration

[AddMonitoring](../src/backend/Data/Migrations/20261231110240_AddMonitoring.cs) creates the last three tables and changes no existing one.

- **SENSOR:** type up to 50 and unit up to 20 characters, and a positive threshold up to 1,000,000 with three decimals. A unique index on `(equipment_id, sensor_type)`, which ignores the case of English letters, enforces D16.
- **SENSOR_READING:** a value with three decimals and a UTC time. The unique index on `(sensor_id, recorded_at)` stops a retry from storing a sample twice.
- **ALERT:** one per reading. The message keeps the value and threshold of that moment.
- Every foreign key is restricted. A downgrade refuses to run while sensors exist.

### v0.9.0 scheduled task migration

[AddScheduledTask](../src/backend/Data/Migrations/20261231140202_AddScheduledTask.cs) adds the nullable `scheduled_task` to WORK_ORDER (D20). It runs in one transaction and does not rebuild the table. A check allows a task only on preventive orders, with 1 to 2,000 characters.

- **Proof for older orders.** A schedule starts at version 1. Each order and each real edit adds exactly 1, and nothing else writes a schedule. If `version - 1` equals the number of its orders, it was never edited, so its current task is the original and is copied. Any edit, even of the interval or status, leaves NULL, because the original cannot be known.
- **New orders** always have a task. The domain sets it and EF refuses a later change. The database accepts NULL, because older orders may need it.
- **Downgrade.** It stops with `CK_ScheduledTasksWouldBeLost` while any task is saved. Restore a backup in that case.
- **Limit.** Someone who edited the database file directly could have changed a task without its version.

## Batch 4 physical migration

[AddActivityLog](../src/backend/Data/Migrations/20261230113211_AddActivityLog.cs) runs in one transaction with foreign keys enabled. An error or interruption leaves the previous schema and data in place.

1. Check every request. Stop with `CK_LegacyDecisions` if a decision has a missing or unknown reviewer, an invalid or early timestamp, a missing reason or a cycle other than 1.
2. Copy the requests into a new table and add one event per approved or rejected request.
3. Compare every migrated decision with its original while the old columns still exist. Stop with `CK_MigratedDecisions` on any difference.
4. Remove the old table with `reviewed_by`, `responded_at` and `rejection_reason`. Keep IDs, versions, submission keys and the ID sequence.

Pending requests get no event. Nothing is invented for earlier account, facility or equipment changes.

The downgrade restores the three columns only when the log contains nothing except cycle 1 decisions. Otherwise it stops with `CK_ActivityWouldBeLost`. Restore a backup in that case.

SQLite checks the event type, the single matching target, the cycle and the presence of a reason. Filtered unique indexes allow one decision and one reopening per cycle. The application refuses to save a changed or deleted event. Someone with direct write access to the database file can still alter them.

## v0.5.0 physical migration

[AddWorkOrders](../src/backend/Data/Migrations/20261230143015_AddWorkOrders.cs) runs in one transaction with foreign keys enabled. An error or interruption leaves the previous schema and data in place.

1. Create PREVENTIVE_SCHEDULE, WORK_ORDER and MAINTENANCE_RECORD, in this order. The schedule table stays empty until v0.6.0.
2. Copy ACTIVITY_LOG into a table with the new columns and rules. Compare every value while the original still exists. Stop with `CK_CopiedActivity` on any difference.
3. Replace the original, keep the ID sequence and recreate the indexes.

The downgrade stops with `CK_WorkOrdersWouldBeLost` if a work order, schedule or reassignment event exists. Restore a backup in that case.

SQLite checks the single source, the columns that each status requires, the order of the times, a nonnegative cost and paired shutdown times. A filtered unique index allows one order per request. `other_cost` holds up to 999,999,999.999 with three decimals. Amounts are in JOD ([D17](enhancement_checklist.md#approved-decisions-for-v050)), so no currency column is needed.
