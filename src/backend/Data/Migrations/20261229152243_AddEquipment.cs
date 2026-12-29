using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mms.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddEquipment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EQUIPMENT",
                columns: table => new
                {
                    equipment_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    facility_id = table.Column<int>(type: "INTEGER", nullable: false),
                    asset_tag = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false, collation: "NOCASE"),
                    name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    description = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    status = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EQUIPMENT", x => x.equipment_id);
                    table.CheckConstraint("CK_EQUIPMENT_Description", "length(description) <= 2000");
                    table.CheckConstraint("CK_EQUIPMENT_Name", "length(trim(name)) BETWEEN 1 AND 100");
                    table.CheckConstraint("CK_EQUIPMENT_Status", "status IN ('Operational', 'UnderMaintenance', 'OutOfService')");
                    table.CheckConstraint("CK_EQUIPMENT_Tag", "length(trim(asset_tag)) BETWEEN 1 AND 64 AND asset_tag = trim(asset_tag)");
                    table.ForeignKey(
                        name: "FK_EQUIPMENT_FACILITY_facility_id",
                        column: x => x.facility_id,
                        principalTable: "FACILITY",
                        principalColumn: "facility_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EQUIPMENT_asset_tag",
                table: "EQUIPMENT",
                column: "asset_tag",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EQUIPMENT_facility_id",
                table: "EQUIPMENT",
                column: "facility_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EQUIPMENT");
        }
    }
}
