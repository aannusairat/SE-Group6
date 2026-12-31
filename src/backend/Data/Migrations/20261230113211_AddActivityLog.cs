using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mms.Api.Data.Migrations
{
    // Hand-written so that every step runs in the migration transaction with foreign keys on.
    // EF would rebuild MAINTENANCE_REQUEST outside a transaction. Any failure here rolls back completely.
    /// <inheritdoc />
    public partial class AddActivityLog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Stop on decisions that cannot be migrated faithfully. Before reopening, only cycle 1 can exist.
            Require(migrationBuilder, "CK_LegacyDecisions", """
                NOT EXISTS (SELECT 1 FROM MAINTENANCE_REQUEST r WHERE r.review_cycle <> 1
                    OR julianday(r.submitted_at) IS NULL
                    OR NOT EXISTS (SELECT 1 FROM USERS u WHERE u.user_id = r.submitted_by)
                    OR (r.status = 'Pending' AND (r.reviewed_by IS NOT NULL OR r.responded_at IS NOT NULL OR r.rejection_reason IS NOT NULL))
                    OR (r.status <> 'Pending' AND (r.status NOT IN ('Approved', 'Rejected')
                        OR NOT EXISTS (SELECT 1 FROM USERS u WHERE u.user_id = r.reviewed_by)
                        OR julianday(r.responded_at) IS NULL OR julianday(r.responded_at) < julianday(r.submitted_at)
                        OR (r.status = 'Approved') <> (r.rejection_reason IS NULL)
                        OR (r.status = 'Rejected' AND length(trim(r.rejection_reason)) NOT BETWEEN 1 AND 2000))))
                """);

            CreateRequestTable(migrationBuilder, withDecision: false);
            migrationBuilder.Sql("""
                INSERT INTO REQUEST_NEW (request_id, equipment_id, submitted_by, description, submitted_at, status, version, review_cycle, submission_id)
                SELECT request_id, equipment_id, submitted_by, description, submitted_at, status, version, review_cycle, submission_id
                FROM MAINTENANCE_REQUEST;
                """);

            migrationBuilder.CreateTable(
                name: "ACTIVITY_LOG",
                columns: table => new
                {
                    activity_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    actor_id = table.Column<int>(type: "INTEGER", nullable: false),
                    occurred_at = table.Column<DateTime>(type: "TEXT", nullable: false),
                    event_type = table.Column<string>(type: "TEXT", nullable: false),
                    target_user_id = table.Column<int>(type: "INTEGER", nullable: true),
                    facility_id = table.Column<int>(type: "INTEGER", nullable: true),
                    equipment_id = table.Column<int>(type: "INTEGER", nullable: true),
                    request_id = table.Column<int>(type: "INTEGER", nullable: true),
                    review_cycle = table.Column<int>(type: "INTEGER", nullable: true),
                    reason = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ACTIVITY_LOG", x => x.activity_id);
                    table.CheckConstraint("CK_ACTIVITY_Cycle", "(request_id IS NULL AND review_cycle IS NULL) OR (request_id IS NOT NULL AND review_cycle IS NOT NULL AND review_cycle > 0 AND (event_type <> 'RequestReopened' OR review_cycle > 1))");
                    table.CheckConstraint("CK_ACTIVITY_Reason", "(event_type IN ('RequestRejected', 'RequestReopened') AND reason IS NOT NULL AND length(trim(reason)) BETWEEN 1 AND 2000) OR (event_type NOT IN ('RequestRejected', 'RequestReopened') AND reason IS NULL)");
                    table.CheckConstraint("CK_ACTIVITY_Target", "(event_type IN ('UserCreated', 'UserUpdated', 'RoleChanged', 'UserDeactivated', 'UserReactivated', 'PasswordReset', 'PasswordChanged') AND target_user_id IS NOT NULL AND facility_id IS NULL AND equipment_id IS NULL AND request_id IS NULL) OR (event_type = 'FacilityUpdated' AND target_user_id IS NULL AND facility_id IS NOT NULL AND equipment_id IS NULL AND request_id IS NULL) OR (event_type IN ('EquipmentRegistered', 'EquipmentUpdated') AND target_user_id IS NULL AND facility_id IS NULL AND equipment_id IS NOT NULL AND request_id IS NULL) OR (event_type IN ('RequestApproved', 'RequestRejected', 'RequestReopened') AND target_user_id IS NULL AND facility_id IS NULL AND equipment_id IS NULL AND request_id IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_ACTIVITY_LOG_EQUIPMENT_equipment_id",
                        column: x => x.equipment_id,
                        principalTable: "EQUIPMENT",
                        principalColumn: "equipment_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ACTIVITY_LOG_FACILITY_facility_id",
                        column: x => x.facility_id,
                        principalTable: "FACILITY",
                        principalColumn: "facility_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ACTIVITY_LOG_MAINTENANCE_REQUEST_request_id",
                        column: x => x.request_id,
                        principalTable: "REQUEST_NEW",
                        principalColumn: "request_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ACTIVITY_LOG_USERS_actor_id",
                        column: x => x.actor_id,
                        principalTable: "USERS",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ACTIVITY_LOG_USERS_target_user_id",
                        column: x => x.target_user_id,
                        principalTable: "USERS",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.Sql("""
                INSERT INTO ACTIVITY_LOG (actor_id, occurred_at, event_type, request_id, review_cycle, reason)
                SELECT reviewed_by, responded_at, 'Request' || status, request_id, review_cycle, rejection_reason
                FROM MAINTENANCE_REQUEST WHERE status <> 'Pending' ORDER BY julianday(responded_at), request_id;
                """);

            // Compare every copied value while the original columns still exist.
            Require(migrationBuilder, "CK_MigratedDecisions", """
                (SELECT count(*) FROM REQUEST_NEW) = (SELECT count(*) FROM MAINTENANCE_REQUEST)
                AND NOT EXISTS (
                    SELECT request_id, equipment_id, submitted_by, description, submitted_at, status, version, review_cycle, submission_id FROM MAINTENANCE_REQUEST
                    EXCEPT SELECT request_id, equipment_id, submitted_by, description, submitted_at, status, version, review_cycle, submission_id FROM REQUEST_NEW)
                AND (SELECT count(*) FROM ACTIVITY_LOG) = (SELECT count(*) FROM MAINTENANCE_REQUEST WHERE status <> 'Pending')
                AND NOT EXISTS (
                    SELECT request_id, reviewed_by, responded_at, 'Request' || status, review_cycle, rejection_reason FROM MAINTENANCE_REQUEST WHERE status <> 'Pending'
                    EXCEPT SELECT request_id, actor_id, occurred_at, event_type, review_cycle, reason FROM ACTIVITY_LOG)
                """);

            ReplaceRequestTable(migrationBuilder);

            migrationBuilder.CreateIndex(
                name: "IX_ACTIVITY_LOG_actor_id_occurred_at",
                table: "ACTIVITY_LOG",
                columns: new[] { "actor_id", "occurred_at" });

            migrationBuilder.CreateIndex(
                name: "IX_ACTIVITY_LOG_equipment_id_activity_id",
                table: "ACTIVITY_LOG",
                columns: new[] { "equipment_id", "activity_id" });

            migrationBuilder.CreateIndex(
                name: "IX_ACTIVITY_LOG_facility_id_activity_id",
                table: "ACTIVITY_LOG",
                columns: new[] { "facility_id", "activity_id" });

            migrationBuilder.CreateIndex(
                name: "IX_ACTIVITY_LOG_occurred_at_activity_id",
                table: "ACTIVITY_LOG",
                columns: new[] { "occurred_at", "activity_id" });

            migrationBuilder.CreateIndex(
                name: "IX_ACTIVITY_LOG_request_id_activity_id",
                table: "ACTIVITY_LOG",
                columns: new[] { "request_id", "activity_id" });

            migrationBuilder.CreateIndex(
                name: "IX_ACTIVITY_LOG_target_user_id_activity_id",
                table: "ACTIVITY_LOG",
                columns: new[] { "target_user_id", "activity_id" });

            migrationBuilder.CreateIndex(
                name: "UX_ACTIVITY_LOG_decision",
                table: "ACTIVITY_LOG",
                columns: new[] { "request_id", "review_cycle" },
                unique: true,
                filter: "event_type IN ('RequestApproved', 'RequestRejected')");

            migrationBuilder.CreateIndex(
                name: "UX_ACTIVITY_LOG_reopening",
                table: "ACTIVITY_LOG",
                columns: new[] { "request_id", "review_cycle" },
                unique: true,
                filter: "event_type = 'RequestReopened'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The previous schema holds one decision per request. Never discard other history.
            Require(migrationBuilder, "CK_ActivityWouldBeLost",
                "NOT EXISTS (SELECT 1 FROM ACTIVITY_LOG WHERE request_id IS NULL OR review_cycle > 1)");

            CreateRequestTable(migrationBuilder, withDecision: true);
            migrationBuilder.Sql("""
                INSERT INTO REQUEST_NEW (request_id, equipment_id, submitted_by, reviewed_by, description, submitted_at, responded_at, status, rejection_reason, version, review_cycle, submission_id)
                SELECT r.request_id, r.equipment_id, r.submitted_by, a.actor_id, r.description, r.submitted_at, a.occurred_at, r.status, a.reason, r.version, r.review_cycle, r.submission_id
                FROM MAINTENANCE_REQUEST r LEFT JOIN ACTIVITY_LOG a ON a.request_id = r.request_id;
                DROP TABLE ACTIVITY_LOG;
                """);
            ReplaceRequestTable(migrationBuilder);
            migrationBuilder.CreateIndex(
                name: "IX_MAINTENANCE_REQUEST_reviewed_by",
                table: "MAINTENANCE_REQUEST",
                column: "reviewed_by");
        }

        // A failed condition violates the named constraint, which appears in the error and rolls back the migration.
        private static void Require(MigrationBuilder migrationBuilder, string name, string condition) =>
            migrationBuilder.Sql($"""
                CREATE TEMP TABLE migration_check (valid INTEGER CONSTRAINT {name} CHECK (valid = 1));
                INSERT INTO migration_check SELECT {condition};
                DROP TABLE migration_check;
                """);

        private static void CreateRequestTable(MigrationBuilder migrationBuilder, bool withDecision)
        {
            const string decided =
                "(status = 'Pending' AND reviewed_by IS NULL AND responded_at IS NULL AND rejection_reason IS NULL)\nOR (status IN ('Approved', 'Rejected') AND reviewed_by IS NOT NULL\n    AND responded_at IS NOT NULL AND responded_at >= submitted_at\n    AND ((status = 'Approved' AND rejection_reason IS NULL)\n        OR (status = 'Rejected' AND rejection_reason IS NOT NULL\n            AND length(trim(rejection_reason)) BETWEEN 1 AND 2000)))";
            var columns = withDecision ? "reviewed_by INTEGER NULL, responded_at TEXT NULL, rejection_reason TEXT NULL," : "";
            var checks = withDecision
                ? $"""
                CONSTRAINT CK_REQUEST_State CHECK ({decided}),
                CONSTRAINT FK_MAINTENANCE_REQUEST_USERS_reviewed_by FOREIGN KEY (reviewed_by) REFERENCES USERS (user_id) ON DELETE RESTRICT,
                """
                : "CONSTRAINT CK_REQUEST_Status CHECK (status IN ('Pending', 'Approved', 'Rejected')),";
            migrationBuilder.Sql($"""
                CREATE TABLE REQUEST_NEW (
                    request_id INTEGER NOT NULL CONSTRAINT PK_MAINTENANCE_REQUEST PRIMARY KEY AUTOINCREMENT,
                    equipment_id INTEGER NOT NULL,
                    submitted_by INTEGER NOT NULL,
                    {columns}
                    description TEXT NOT NULL,
                    submitted_at TEXT NOT NULL,
                    status TEXT NOT NULL,
                    version INTEGER NOT NULL DEFAULT 1,
                    review_cycle INTEGER NOT NULL DEFAULT 1,
                    submission_id TEXT NULL,
                    {checks}
                    CONSTRAINT CK_REQUEST_Cycle CHECK (review_cycle > 0),
                    CONSTRAINT CK_REQUEST_Version CHECK (version > 0),
                    CONSTRAINT CK_REQUEST_Description CHECK (length(trim(description)) BETWEEN 1 AND 2000),
                    CONSTRAINT FK_MAINTENANCE_REQUEST_EQUIPMENT_equipment_id FOREIGN KEY (equipment_id) REFERENCES EQUIPMENT (equipment_id) ON DELETE RESTRICT,
                    CONSTRAINT FK_MAINTENANCE_REQUEST_USERS_submitted_by FOREIGN KEY (submitted_by) REFERENCES USERS (user_id) ON DELETE RESTRICT
                );
                """);
        }

        // Nothing references the old table, so SQLite can drop it with foreign keys on.
        // The rename also updates the ACTIVITY_LOG foreign key.
        private static void ReplaceRequestTable(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DELETE FROM sqlite_sequence WHERE name = 'REQUEST_NEW';
                INSERT INTO sqlite_sequence (name, seq) SELECT 'REQUEST_NEW', seq FROM sqlite_sequence WHERE name = 'MAINTENANCE_REQUEST';
                DROP TABLE MAINTENANCE_REQUEST;
                ALTER TABLE REQUEST_NEW RENAME TO MAINTENANCE_REQUEST;
                """);
            migrationBuilder.CreateIndex(
                name: "IX_MAINTENANCE_REQUEST_equipment_id",
                table: "MAINTENANCE_REQUEST",
                column: "equipment_id");
            migrationBuilder.CreateIndex(
                name: "IX_MAINTENANCE_REQUEST_submitted_by_request_id",
                table: "MAINTENANCE_REQUEST",
                columns: new[] { "submitted_by", "request_id" });
            migrationBuilder.CreateIndex(
                name: "IX_MAINTENANCE_REQUEST_submitted_by_submission_id",
                table: "MAINTENANCE_REQUEST",
                columns: new[] { "submitted_by", "submission_id" },
                unique: true,
                filter: "submission_id IS NOT NULL");
        }
    }
}
