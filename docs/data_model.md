# MMS Data Model

The [ERD](../uml/ERD/erd_diagram.drawio) is derived from the [domain class diagram](../uml/Class%20Diagram/CD01_domain_model.drawio). It contains 13 tables. Services, enumerations and transient session state are not separate domain tables. Enum values are constrained during implementation.

## Normalization
- Each field stores one value (1NF). Used spare parts use a junction table with the composite key (work_order_id, spare_part_id); quantity and the historical unit price depend on that usage (2NF).
- Non-key attributes describe their own entity (3NF). Equipment, facility, user and part details are referenced rather than duplicated. Work order equipment is derived from its sole request or schedule source. The source equipment is fixed after creation; to move a preventive schedule to different equipment, deactivate it and create a new schedule.
- Total cost, response time, downtime and equipment maintenance history are derived, not stored redundantly. A maintenance record is created on completion, with work_order_id as its primary and foreign key and both downtime timestamps null for zero downtime.

## Main constraints
- After initialization the account service enforces at least one active Administrator across USERS rows in a single write transaction. BR-02 requires no additional columns or tables.
- Unique user email, equipment asset tag, corrective request per order, preventive (schedule_id, scheduled_due_date), used-part pair, sensor (sensor_id, recorded_at), alert per reading and maintenance record per work order. Apply source uniqueness only to non-null source keys (filtered/partial unique indexes if needed).
- Exactly one work order source; scheduled_due_date is present only for preventive orders. Create the order and advance the schedule in a single transaction.
- Use positive part quantities and interval days, nonnegative stock and costs, and valid paired downtime timestamps. Completion, usage records, stock changes and maintenance record creation are atomic.
- Enforce role/ownership checks and lifecycle transitions in the application service layer. Keep historical unit price at usage even if inventory price later changes.
- The sensor worker stores readings and linked alerts atomically; retries reuse the sample timestamp to prevent duplicates. Threshold exceeded generates an alert. No severity classification or external IoT dependency is required by the revised requirements.
- Authentication uses server-side transient session state and salted adaptive password hashes. Protected operations check the active user, role and resource access.

The diagram is a logical relational model; concrete SQL types, checks, indexes and migrations will be finalized and tested during implementation.

## Profile fields

Existing keys and fields remain. Preserve unknown historical dates as NULL. New timestamps are system-managed UTC instants. Display local dates and times consistently. InstallationDate is a calendar date without timezone conversion. Apply D10 limits in UTF-16 code units after trimming. Map optional blanks to NULL. Reject visually empty required labels, including invisible-only or combining-only strings. Preserve multilingual spelling and legitimate combining marks.

| Record | Fields and validation |
|---|---|
| Facility | FacilityType (100), Description (2000), Address (300), ContactEmail (254, email syntax), ContactPhone (30, international text) are optional. Keep name, location and singleton ID 1. |
| User | EmployeeId (50, optional, unique after trim and invariant uppercase, filtered index for non-null values), PhoneNumber (30), JobTitle and Specialization (100 each) are optional. CreatedAt is required on creation and nullable for legacy accounts. LastLoginAt is nullable until successful authentication. Only Role governs permissions. |
| Equipment | Category (100) and Location (200) are required on registration. Legacy NULL values remain valid on unrelated edits. Manufacturer, Model and SerialNumber (100 each) and InstallationDate are optional. RegisteredAt is required on creation and nullable for legacy rows. SerialNumber has no uniqueness requirement. |

Facility.Name, User.FullName and Equipment.Name expand from 100 to 150. Facility.Location remains 200. FacilityType remains 100, email 254 and descriptions 2000. Preserve the existing tag and password constraints. B2 handles visibility and trimming. B3 must align HTML, DTOs, domain validation, EF lengths and SQLite name checks in the same release. Preserve existing valid values and identifiers without truncation. Test upgrades and boundaries at 100, 101, 150 and 151.

For EmployeeId, trim, normalize to Unicode NFC, apply invariant uppercase and normalize to NFC again. Validate the resulting key at 50 units and store it with a filtered unique binary index for non-null values. Use the same key for lookup and writes. Reject collisions with 409. SQLite NOCASE alone covers ASCII only.

## Tags, submissions and concurrency

Allocate the next positive decimal suffix after the highest canonical EQP tag, starting at 1. Use at least six digits, from EQP-000001 through EQP-999999 then EQP-1000000. Never wrap or truncate. Under the SQLite writer, skip occupied values using the existing NOCASE unique index. Retry a tag collision with the next value in a fresh transaction. Fail safely on numeric exhaustion. Preserve all legacy tags, including noncanonical values. Reject client tag fields on registration and update.

Every request has a mandatory submitted_by foreign key to the authenticated technician who submitted it. Deactivation preserves that link. Sensor thresholds generate alerts linked to readings only. New submissions require a client-generated UUID retained across retries. Store submission_id with a unique filtered index on (submitted_by, submission_id). Legacy rows retain NULL. Compare equipment ID and trimmed description with the immutable original under the write transaction. Identical replay returns the original request ID and success without another event. Different content returns 409. Never infer duplicates from description alone.

Use positive integer version fields on Facility, User, Equipment, MaintenanceRequest, WorkOrder, PreventiveMaintenanceSchedule and SparePart. Initialize at 1, compare the expected version on every mutable command and increment on success. Use conditional writes and roll back on mismatch. Login metadata updates atomically without replacing profile fields. Keep status, stock, source eligibility and authorization checks inside the transaction. A conflict returns 409 with a specific problem type and a fresh read before retry.

## ActivityLog

ACTIVITY_LOG is the thirteenth table. Each row records one committed event. All references use restricted foreign keys. Actor is always the authenticated user, including historical users who later become inactive. Target columns are nullable individually. Exactly one target is required and must match the event family.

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

Account events are UserCreated, UserUpdated, RoleChanged, UserDeactivated, UserReactivated, PasswordReset and PasswordChanged. FacilityUpdated targets Facility. EquipmentRegistered and EquipmentUpdated target Equipment. RequestApproved, RequestRejected and RequestReopened target MaintenanceRequest. WorkOrderReassigned targets WorkOrder from v0.5.0. Record distinct actions once each. Store no payload snapshots, credentials or tokens.

Index (occurred_at, activity_id), (actor_id, occurred_at), and each target FK with activity_id. Filtered unique indexes on (request_id, review_cycle) allow one approval or rejection combined per cycle and one reopening per new cycle. Order events by activity_id for equal timestamps. Appending is the only application write. Retain records for system lifetime.

## Assignment and downtime

D07 uses the WorkOrder version and the same SQLite writer as account changes. Validate the supervisor, confirmation, visible reason, expected version, open status and different active technician. Update only the assignment and version and append WorkOrderReassigned with both identities, actor, UTC time and reason. Preserve original start, current status and maintenance data. Recheck the current assignee on every progress command. Reject deactivation or role changes that leave an Assigned or InProgress order without an eligible technician.

D08 applies to both sources. Record actual shutdown endpoints in UTC on the completion record, both absent for zero or both present with end at or after start. Compute the difference independently of work duration. Group by the immutable request or schedule source for reporting. Capture corrective downtime in v0.5.0, extend to preventive work in v0.6.0 and report separately in v0.8.0.

## Review cycles and migration

Start at cycle 1. Require expected version and cycle on review, reopening and corrective order creation. Under the SQLite writer, recheck the supervisor, current state and linked order. A decision changes Pending to Approved or Rejected and appends the matching event. A confirmed reopening with a reason increments the cycle, sets Pending and appends RequestReopened for the new cycle. A linked order blocks reopening. Before Work Orders exist there are no linked orders. Once available, check the order FK in the same transaction as the transition. Concurrent order creation and reopening must yield one winner.

Keep current status as the workflow state. Derive reviewer, response timestamp and reason from the decision event. First response uses the first decision minus submitted_at. Cycle 1 starts at submission. Subsequent cycles start at their reopening event. An unanswered cycle has no duration. Reject timestamps preceding the cycle start.

On an isolated upgrade, backfill one decision event per terminal legacy request using its original reviewer, timestamp and reason. Pending rows have no decision. Verify counts, FKs, state and exact values before removing reviewed_by, responded_at and rejection_reason from MAINTENANCE_REQUEST. Rebuild SQLite constraints and indexes transactionally. Preserve original keys and tags. Abort on inconsistent rows and restore from backup on failure. Never fabricate missing history.

## Batch 2 physical migration

[AddReliabilityControls](../src/backend/Data/Migrations/20261230085424_AddReliabilityControls.cs) adds positive `version` columns to FACILITY, USERS, EQUIPMENT and MAINTENANCE_REQUEST. Existing and new records start at 1. Requests also start at `review_cycle` 1. The nullable `submission_id` stores UUIDs as SQLite text. The unique filtered index applies to `(submitted_by, submission_id)` where the identifier is present. Existing submissions retain NULL. The current four-table database retains the original decision fields for the later B4 history migration.

SQLite adds the columns with inline checks and creates the index in the migration transaction. This avoids rebuilding referenced tables. The [EF mapping](../src/backend/Data/MmsDbContext.cs) treats versions, review cycle and request status as concurrency tokens. A normal edit, deactivation or decision advances the version once. A credential rehash also advances the account version. Identical submission replay returns the original ID without changing the version.

Back up the target database before applying the migration with the [local setup](../README.md#43-run-mms-locally). Downgrading removes the version, cycle and submission fields, including retry identifiers. The [verification](testing.md#batch-2-reliability-and-security) used isolated SQLite files.
