using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mms.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMaintenanceRequests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MAINTENANCE_REQUEST",
                columns: table => new
                {
                    request_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    equipment_id = table.Column<int>(type: "INTEGER", nullable: false),
                    submitted_by = table.Column<int>(type: "INTEGER", nullable: false),
                    reviewed_by = table.Column<int>(type: "INTEGER", nullable: true),
                    description = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: false),
                    submitted_at = table.Column<DateTime>(type: "TEXT", nullable: false),
                    responded_at = table.Column<DateTime>(type: "TEXT", nullable: true),
                    status = table.Column<string>(type: "TEXT", nullable: false),
                    rejection_reason = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MAINTENANCE_REQUEST", x => x.request_id);
                    table.CheckConstraint("CK_REQUEST_Description", "length(trim(description)) BETWEEN 1 AND 2000");
                    table.CheckConstraint("CK_REQUEST_State", "(status = 'Pending' AND reviewed_by IS NULL AND responded_at IS NULL AND rejection_reason IS NULL)\r\nOR (status IN ('Approved', 'Rejected') AND reviewed_by IS NOT NULL\r\n    AND responded_at IS NOT NULL AND responded_at >= submitted_at\r\n    AND ((status = 'Approved' AND rejection_reason IS NULL)\r\n        OR (status = 'Rejected' AND rejection_reason IS NOT NULL\r\n            AND length(trim(rejection_reason)) BETWEEN 1 AND 2000)))");
                    table.ForeignKey(
                        name: "FK_MAINTENANCE_REQUEST_EQUIPMENT_equipment_id",
                        column: x => x.equipment_id,
                        principalTable: "EQUIPMENT",
                        principalColumn: "equipment_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MAINTENANCE_REQUEST_USERS_reviewed_by",
                        column: x => x.reviewed_by,
                        principalTable: "USERS",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MAINTENANCE_REQUEST_USERS_submitted_by",
                        column: x => x.submitted_by,
                        principalTable: "USERS",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MAINTENANCE_REQUEST_equipment_id",
                table: "MAINTENANCE_REQUEST",
                column: "equipment_id");

            migrationBuilder.CreateIndex(
                name: "IX_MAINTENANCE_REQUEST_reviewed_by",
                table: "MAINTENANCE_REQUEST",
                column: "reviewed_by");

            migrationBuilder.CreateIndex(
                name: "IX_MAINTENANCE_REQUEST_submitted_by_request_id",
                table: "MAINTENANCE_REQUEST",
                columns: new[] { "submitted_by", "request_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MAINTENANCE_REQUEST");
        }
    }
}
