# MMS Data Model

The [ERD](../uml/ERD/erd_diagram.drawio) is derived from the [domain class diagram](../uml/Class%20Diagram/CD01_domain_model.drawio). It contains 12 tables. Services, enumerations and transient session state are not separate domain tables. Enum values are constrained during implementation.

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
