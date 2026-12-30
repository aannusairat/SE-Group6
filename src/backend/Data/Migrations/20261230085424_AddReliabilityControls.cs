using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mms.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddReliabilityControls : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Inline checks let SQLite add the columns atomically without rebuilding referenced tables.
            foreach (var table in new[] { "USERS", "FACILITY", "EQUIPMENT", "MAINTENANCE_REQUEST" })
            {
                var prefix = table == "MAINTENANCE_REQUEST" ? "REQUEST" : table;
                migrationBuilder.Sql($"""
                    ALTER TABLE {table} ADD COLUMN version INTEGER NOT NULL DEFAULT 1
                    CONSTRAINT CK_{prefix}_Version CHECK (version > 0)
                    """);
            }

            migrationBuilder.Sql("""
                ALTER TABLE MAINTENANCE_REQUEST ADD COLUMN review_cycle INTEGER NOT NULL DEFAULT 1
                CONSTRAINT CK_REQUEST_Cycle CHECK (review_cycle > 0)
                """);

            migrationBuilder.AddColumn<Guid>(
                name: "submission_id",
                table: "MAINTENANCE_REQUEST",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_MAINTENANCE_REQUEST_submitted_by_submission_id",
                table: "MAINTENANCE_REQUEST",
                columns: new[] { "submitted_by", "submission_id" },
                unique: true,
                filter: "submission_id IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_USERS_Version",
                table: "USERS");

            migrationBuilder.DropIndex(
                name: "IX_MAINTENANCE_REQUEST_submitted_by_submission_id",
                table: "MAINTENANCE_REQUEST");

            migrationBuilder.DropCheckConstraint(
                name: "CK_REQUEST_Cycle",
                table: "MAINTENANCE_REQUEST");

            migrationBuilder.DropCheckConstraint(
                name: "CK_REQUEST_Version",
                table: "MAINTENANCE_REQUEST");

            migrationBuilder.DropCheckConstraint(
                name: "CK_FACILITY_Version",
                table: "FACILITY");

            migrationBuilder.DropCheckConstraint(
                name: "CK_EQUIPMENT_Version",
                table: "EQUIPMENT");

            migrationBuilder.DropColumn(
                name: "version",
                table: "USERS");

            migrationBuilder.DropColumn(
                name: "review_cycle",
                table: "MAINTENANCE_REQUEST");

            migrationBuilder.DropColumn(
                name: "submission_id",
                table: "MAINTENANCE_REQUEST");

            migrationBuilder.DropColumn(
                name: "version",
                table: "MAINTENANCE_REQUEST");

            migrationBuilder.DropColumn(
                name: "version",
                table: "FACILITY");

            migrationBuilder.DropColumn(
                name: "version",
                table: "EQUIPMENT");
        }
    }
}
