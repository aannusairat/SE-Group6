using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mms.Api.Data.Migrations
{
    // The ACTIVITY_LOG rebuild is hand-written so that every step runs in the migration transaction with
    // foreign keys on. EF would rebuild the table outside a transaction. Any failure here rolls back completely.
    /// <inheritdoc />
    public partial class AddWorkOrders : Migration
    {
        private const string ActivityColumns =
            "activity_id, actor_id, occurred_at, event_type, target_user_id, facility_id, equipment_id, request_id, review_cycle, reason";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PREVENTIVE_SCHEDULE",
                columns: table => new
                {
                    schedule_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    equipment_id = table.Column<int>(type: "INTEGER", nullable: false),
                    task = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: false),
                    interval_days = table.Column<int>(type: "INTEGER", nullable: false),
                    next_due_date = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    is_active = table.Column<bool>(type: "INTEGER", nullable: false),
                    version = table.Column<int>(type: "INTEGER", nullable: false, defaultValue: 1)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PREVENTIVE_SCHEDULE", x => x.schedule_id);
                    table.CheckConstraint("CK_SCHEDULE_Active", "is_active IN (0, 1)");
                    table.CheckConstraint("CK_SCHEDULE_Interval", "interval_days > 0");
                    table.CheckConstraint("CK_SCHEDULE_Task", "length(trim(task)) BETWEEN 1 AND 2000");
                    table.CheckConstraint("CK_SCHEDULE_Version", "version > 0");
                    table.ForeignKey(
                        name: "FK_PREVENTIVE_SCHEDULE_EQUIPMENT_equipment_id",
                        column: x => x.equipment_id,
                        principalTable: "EQUIPMENT",
                        principalColumn: "equipment_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WORK_ORDER",
                columns: table => new
                {
                    work_order_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    version = table.Column<int>(type: "INTEGER", nullable: false, defaultValue: 1),
                    request_id = table.Column<int>(type: "INTEGER", nullable: true),
                    schedule_id = table.Column<int>(type: "INTEGER", nullable: true),
                    scheduled_due_date = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    created_by = table.Column<int>(type: "INTEGER", nullable: false),
                    assigned_to = table.Column<int>(type: "INTEGER", nullable: false),
                    reviewed_by = table.Column<int>(type: "INTEGER", nullable: true),
                    priority = table.Column<string>(type: "TEXT", nullable: false),
                    status = table.Column<string>(type: "TEXT", nullable: false),
                    created_at = table.Column<DateTime>(type: "TEXT", nullable: false),
                    started_at = table.Column<DateTime>(type: "TEXT", nullable: true),
                    completed_at = table.Column<DateTime>(type: "TEXT", nullable: true),
                    reviewed_at = table.Column<DateTime>(type: "TEXT", nullable: true),
                    maintenance_description = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    other_cost = table.Column<decimal>(type: "TEXT", precision: 12, scale: 3, nullable: false, defaultValue: 0m)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WORK_ORDER", x => x.work_order_id);
                    table.CheckConstraint("CK_ORDER_Cost", "CAST(other_cost AS REAL) >= 0");
                    table.CheckConstraint("CK_ORDER_Description", "length(trim(maintenance_description)) BETWEEN 1 AND 2000");
                    table.CheckConstraint("CK_ORDER_Priority", "priority IN ('Low', 'Medium', 'High')");
                    table.CheckConstraint("CK_ORDER_Source", "(request_id IS NOT NULL AND schedule_id IS NULL AND scheduled_due_date IS NULL) OR (request_id IS NULL AND schedule_id IS NOT NULL AND scheduled_due_date IS NOT NULL)");
                    table.CheckConstraint("CK_ORDER_State", "(status = 'Assigned' AND started_at IS NULL AND completed_at IS NULL AND maintenance_description IS NULL AND reviewed_at IS NULL AND reviewed_by IS NULL) OR (status = 'InProgress' AND started_at IS NOT NULL AND completed_at IS NULL AND maintenance_description IS NULL AND reviewed_at IS NULL AND reviewed_by IS NULL) OR (status = 'Completed' AND started_at IS NOT NULL AND completed_at IS NOT NULL AND maintenance_description IS NOT NULL AND reviewed_at IS NULL AND reviewed_by IS NULL) OR (status = 'Reviewed' AND started_at IS NOT NULL AND completed_at IS NOT NULL AND maintenance_description IS NOT NULL AND reviewed_at IS NOT NULL AND reviewed_by IS NOT NULL)");
                    table.CheckConstraint("CK_ORDER_Times", "started_at >= created_at AND completed_at >= started_at AND reviewed_at >= completed_at");
                    table.CheckConstraint("CK_ORDER_Version", "version > 0");
                    table.ForeignKey(
                        name: "FK_WORK_ORDER_MAINTENANCE_REQUEST_request_id",
                        column: x => x.request_id,
                        principalTable: "MAINTENANCE_REQUEST",
                        principalColumn: "request_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WORK_ORDER_PREVENTIVE_SCHEDULE_schedule_id",
                        column: x => x.schedule_id,
                        principalTable: "PREVENTIVE_SCHEDULE",
                        principalColumn: "schedule_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WORK_ORDER_USERS_assigned_to",
                        column: x => x.assigned_to,
                        principalTable: "USERS",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WORK_ORDER_USERS_created_by",
                        column: x => x.created_by,
                        principalTable: "USERS",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WORK_ORDER_USERS_reviewed_by",
                        column: x => x.reviewed_by,
                        principalTable: "USERS",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MAINTENANCE_RECORD",
                columns: table => new
                {
                    work_order_id = table.Column<int>(type: "INTEGER", nullable: false),
                    downtime_start = table.Column<DateTime>(type: "TEXT", nullable: true),
                    downtime_end = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MAINTENANCE_RECORD", x => x.work_order_id);
                    table.CheckConstraint("CK_RECORD_Downtime", "(downtime_start IS NULL AND downtime_end IS NULL) OR (downtime_start IS NOT NULL AND downtime_end IS NOT NULL AND downtime_end >= downtime_start)");
                    table.ForeignKey(
                        name: "FK_MAINTENANCE_RECORD_WORK_ORDER_work_order_id",
                        column: x => x.work_order_id,
                        principalTable: "WORK_ORDER",
                        principalColumn: "work_order_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PREVENTIVE_SCHEDULE_equipment_id",
                table: "PREVENTIVE_SCHEDULE",
                column: "equipment_id");

            migrationBuilder.CreateIndex(
                name: "IX_WORK_ORDER_assigned_to_work_order_id",
                table: "WORK_ORDER",
                columns: new[] { "assigned_to", "work_order_id" });

            migrationBuilder.CreateIndex(
                name: "IX_WORK_ORDER_created_by",
                table: "WORK_ORDER",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "IX_WORK_ORDER_request_id",
                table: "WORK_ORDER",
                column: "request_id",
                unique: true,
                filter: "request_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_WORK_ORDER_reviewed_by",
                table: "WORK_ORDER",
                column: "reviewed_by");

            migrationBuilder.CreateIndex(
                name: "IX_WORK_ORDER_schedule_id_scheduled_due_date",
                table: "WORK_ORDER",
                columns: new[] { "schedule_id", "scheduled_due_date" },
                unique: true,
                filter: "schedule_id IS NOT NULL");

            RebuildActivityLog(migrationBuilder, withWorkOrders: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The previous schema has no place for work orders or their events. Never discard them.
            Require(migrationBuilder, "CK_WorkOrdersWouldBeLost", """
                NOT EXISTS (SELECT 1 FROM WORK_ORDER) AND NOT EXISTS (SELECT 1 FROM PREVENTIVE_SCHEDULE)
                AND NOT EXISTS (SELECT 1 FROM ACTIVITY_LOG WHERE event_type = 'WorkOrderReassigned')
                """);

            RebuildActivityLog(migrationBuilder, withWorkOrders: false);
            migrationBuilder.DropTable(name: "MAINTENANCE_RECORD");
            migrationBuilder.DropTable(name: "WORK_ORDER");
            migrationBuilder.DropTable(name: "PREVENTIVE_SCHEDULE");
        }

        // SQLite cannot alter a CHECK constraint. Copy the log into a new table, compare every value, then replace
        // the old one. No table references ACTIVITY_LOG, so it can be dropped with foreign keys on.
        private static void RebuildActivityLog(MigrationBuilder migrationBuilder, bool withWorkOrders)
        {
            var columns = withWorkOrders
                ? "work_order_id INTEGER NULL, previous_assignee_id INTEGER NULL, new_assignee_id INTEGER NULL,"
                : "";
            var checks = withWorkOrders
                ? """
                CONSTRAINT CK_ACTIVITY_Target CHECK ((event_type IN ('UserCreated', 'UserUpdated', 'RoleChanged', 'UserDeactivated', 'UserReactivated', 'PasswordReset', 'PasswordChanged') AND target_user_id IS NOT NULL AND facility_id IS NULL AND equipment_id IS NULL AND request_id IS NULL AND work_order_id IS NULL) OR (event_type = 'FacilityUpdated' AND target_user_id IS NULL AND facility_id IS NOT NULL AND equipment_id IS NULL AND request_id IS NULL AND work_order_id IS NULL) OR (event_type IN ('EquipmentRegistered', 'EquipmentUpdated') AND target_user_id IS NULL AND facility_id IS NULL AND equipment_id IS NOT NULL AND request_id IS NULL AND work_order_id IS NULL) OR (event_type IN ('RequestApproved', 'RequestRejected', 'RequestReopened') AND target_user_id IS NULL AND facility_id IS NULL AND equipment_id IS NULL AND request_id IS NOT NULL AND work_order_id IS NULL) OR (event_type = 'WorkOrderReassigned' AND target_user_id IS NULL AND facility_id IS NULL AND equipment_id IS NULL AND request_id IS NULL AND work_order_id IS NOT NULL)),
                CONSTRAINT CK_ACTIVITY_Reason CHECK ((event_type IN ('RequestRejected', 'RequestReopened', 'WorkOrderReassigned') AND reason IS NOT NULL AND length(trim(reason)) BETWEEN 1 AND 2000) OR (event_type NOT IN ('RequestRejected', 'RequestReopened', 'WorkOrderReassigned') AND reason IS NULL)),
                CONSTRAINT CK_ACTIVITY_Assignees CHECK ((event_type = 'WorkOrderReassigned' AND previous_assignee_id IS NOT NULL AND new_assignee_id IS NOT NULL AND previous_assignee_id <> new_assignee_id) OR (event_type <> 'WorkOrderReassigned' AND previous_assignee_id IS NULL AND new_assignee_id IS NULL)),
                CONSTRAINT FK_ACTIVITY_LOG_WORK_ORDER_work_order_id FOREIGN KEY (work_order_id) REFERENCES WORK_ORDER (work_order_id) ON DELETE RESTRICT,
                CONSTRAINT FK_ACTIVITY_LOG_USERS_previous_assignee_id FOREIGN KEY (previous_assignee_id) REFERENCES USERS (user_id) ON DELETE RESTRICT,
                CONSTRAINT FK_ACTIVITY_LOG_USERS_new_assignee_id FOREIGN KEY (new_assignee_id) REFERENCES USERS (user_id) ON DELETE RESTRICT,
                """
                : """
                CONSTRAINT CK_ACTIVITY_Target CHECK ((event_type IN ('UserCreated', 'UserUpdated', 'RoleChanged', 'UserDeactivated', 'UserReactivated', 'PasswordReset', 'PasswordChanged') AND target_user_id IS NOT NULL AND facility_id IS NULL AND equipment_id IS NULL AND request_id IS NULL) OR (event_type = 'FacilityUpdated' AND target_user_id IS NULL AND facility_id IS NOT NULL AND equipment_id IS NULL AND request_id IS NULL) OR (event_type IN ('EquipmentRegistered', 'EquipmentUpdated') AND target_user_id IS NULL AND facility_id IS NULL AND equipment_id IS NOT NULL AND request_id IS NULL) OR (event_type IN ('RequestApproved', 'RequestRejected', 'RequestReopened') AND target_user_id IS NULL AND facility_id IS NULL AND equipment_id IS NULL AND request_id IS NOT NULL)),
                CONSTRAINT CK_ACTIVITY_Reason CHECK ((event_type IN ('RequestRejected', 'RequestReopened') AND reason IS NOT NULL AND length(trim(reason)) BETWEEN 1 AND 2000) OR (event_type NOT IN ('RequestRejected', 'RequestReopened') AND reason IS NULL)),
                """;
            migrationBuilder.Sql($"""
                CREATE TABLE ACTIVITY_NEW (
                    activity_id INTEGER NOT NULL CONSTRAINT PK_ACTIVITY_LOG PRIMARY KEY AUTOINCREMENT,
                    actor_id INTEGER NOT NULL,
                    occurred_at TEXT NOT NULL,
                    event_type TEXT NOT NULL,
                    target_user_id INTEGER NULL,
                    facility_id INTEGER NULL,
                    equipment_id INTEGER NULL,
                    request_id INTEGER NULL,
                    review_cycle INTEGER NULL,
                    reason TEXT NULL,
                    {columns}
                    {checks}
                    CONSTRAINT CK_ACTIVITY_Cycle CHECK ((request_id IS NULL AND review_cycle IS NULL) OR (request_id IS NOT NULL AND review_cycle IS NOT NULL AND review_cycle > 0 AND (event_type <> 'RequestReopened' OR review_cycle > 1))),
                    CONSTRAINT FK_ACTIVITY_LOG_EQUIPMENT_equipment_id FOREIGN KEY (equipment_id) REFERENCES EQUIPMENT (equipment_id) ON DELETE RESTRICT,
                    CONSTRAINT FK_ACTIVITY_LOG_FACILITY_facility_id FOREIGN KEY (facility_id) REFERENCES FACILITY (facility_id) ON DELETE RESTRICT,
                    CONSTRAINT FK_ACTIVITY_LOG_MAINTENANCE_REQUEST_request_id FOREIGN KEY (request_id) REFERENCES MAINTENANCE_REQUEST (request_id) ON DELETE RESTRICT,
                    CONSTRAINT FK_ACTIVITY_LOG_USERS_actor_id FOREIGN KEY (actor_id) REFERENCES USERS (user_id) ON DELETE RESTRICT,
                    CONSTRAINT FK_ACTIVITY_LOG_USERS_target_user_id FOREIGN KEY (target_user_id) REFERENCES USERS (user_id) ON DELETE RESTRICT
                );
                INSERT INTO ACTIVITY_NEW ({ActivityColumns}) SELECT {ActivityColumns} FROM ACTIVITY_LOG ORDER BY activity_id;
                """);

            // Compare every copied value while the original table still exists.
            Require(migrationBuilder, "CK_CopiedActivity", $"""
                (SELECT count(*) FROM ACTIVITY_NEW) = (SELECT count(*) FROM ACTIVITY_LOG)
                AND NOT EXISTS (SELECT {ActivityColumns} FROM ACTIVITY_LOG EXCEPT SELECT {ActivityColumns} FROM ACTIVITY_NEW)
                """);

            migrationBuilder.Sql("""
                DELETE FROM sqlite_sequence WHERE name = 'ACTIVITY_NEW';
                INSERT INTO sqlite_sequence (name, seq) SELECT 'ACTIVITY_NEW', seq FROM sqlite_sequence WHERE name = 'ACTIVITY_LOG';
                DROP TABLE ACTIVITY_LOG;
                ALTER TABLE ACTIVITY_NEW RENAME TO ACTIVITY_LOG;
                CREATE INDEX IX_ACTIVITY_LOG_actor_id_occurred_at ON ACTIVITY_LOG (actor_id, occurred_at);
                CREATE INDEX IX_ACTIVITY_LOG_equipment_id_activity_id ON ACTIVITY_LOG (equipment_id, activity_id);
                CREATE INDEX IX_ACTIVITY_LOG_facility_id_activity_id ON ACTIVITY_LOG (facility_id, activity_id);
                CREATE INDEX IX_ACTIVITY_LOG_occurred_at_activity_id ON ACTIVITY_LOG (occurred_at, activity_id);
                CREATE INDEX IX_ACTIVITY_LOG_request_id_activity_id ON ACTIVITY_LOG (request_id, activity_id);
                CREATE INDEX IX_ACTIVITY_LOG_target_user_id_activity_id ON ACTIVITY_LOG (target_user_id, activity_id);
                CREATE UNIQUE INDEX UX_ACTIVITY_LOG_decision ON ACTIVITY_LOG (request_id, review_cycle) WHERE event_type IN ('RequestApproved', 'RequestRejected');
                CREATE UNIQUE INDEX UX_ACTIVITY_LOG_reopening ON ACTIVITY_LOG (request_id, review_cycle) WHERE event_type = 'RequestReopened';
                """);
            if (withWorkOrders)
                migrationBuilder.Sql("""
                    CREATE INDEX IX_ACTIVITY_LOG_new_assignee_id ON ACTIVITY_LOG (new_assignee_id);
                    CREATE INDEX IX_ACTIVITY_LOG_previous_assignee_id ON ACTIVITY_LOG (previous_assignee_id);
                    CREATE INDEX IX_ACTIVITY_LOG_work_order_id_activity_id ON ACTIVITY_LOG (work_order_id, activity_id);
                    """);
        }

        // A failed condition violates the named constraint, which appears in the error and rolls back the migration.
        private static void Require(MigrationBuilder migrationBuilder, string name, string condition) =>
            migrationBuilder.Sql($"""
                CREATE TEMP TABLE migration_check (valid INTEGER CONSTRAINT {name} CHECK (valid = 1));
                INSERT INTO migration_check SELECT {condition};
                DROP TABLE migration_check;
                """);
    }
}
