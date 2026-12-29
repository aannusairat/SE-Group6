using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mms.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialFacility : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FACILITY",
                columns: table => new
                {
                    facility_id = table.Column<int>(type: "INTEGER", nullable: false),
                    name = table.Column<string>(type: "TEXT", nullable: false),
                    location = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FACILITY", x => x.facility_id);
                    table.CheckConstraint("CK_FACILITY_Single", "facility_id = 1");
                });

            migrationBuilder.InsertData(
                table: "FACILITY",
                columns: new[] { "facility_id", "location", "name" },
                values: new object[] { 1, "Amman", "Sample Facility" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FACILITY");
        }
    }
}
