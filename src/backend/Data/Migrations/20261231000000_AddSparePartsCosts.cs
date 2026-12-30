using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mms.Api.Data.Migrations;

public partial class AddSparePartsCosts : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "SPARE_PART",
            columns: table => new
            {
                spare_part_id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                version = table.Column<int>(type: "INTEGER", nullable: false, defaultValue: 1),
                name = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                description = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                unit_price = table.Column<decimal>(type: "TEXT", precision: 12, scale: 3, nullable: false),
                stock_quantity = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SPARE_PART", x => x.spare_part_id);
                table.CheckConstraint("CK_PART_Description", "length(description) <= 2000");
                table.CheckConstraint("CK_PART_Name", "length(trim(name)) BETWEEN 1 AND 150");
                table.CheckConstraint("CK_PART_Price", "CAST(unit_price AS REAL) BETWEEN 0 AND 999999999.999");
                table.CheckConstraint("CK_PART_Stock", "stock_quantity >= 0");
                table.CheckConstraint("CK_PART_Version", "version > 0");
            });

        migrationBuilder.CreateTable(
            name: "WORK_ORDER_SPARE_PART",
            columns: table => new
            {
                work_order_id = table.Column<int>(type: "INTEGER", nullable: false),
                spare_part_id = table.Column<int>(type: "INTEGER", nullable: false),
                quantity = table.Column<int>(type: "INTEGER", nullable: false),
                unit_price = table.Column<decimal>(type: "TEXT", precision: 12, scale: 3, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_WORK_ORDER_SPARE_PART", x => new { x.work_order_id, x.spare_part_id });
                table.CheckConstraint("CK_ORDER_PART_Price", "CAST(unit_price AS REAL) BETWEEN 0 AND 999999999.999");
                table.CheckConstraint("CK_ORDER_PART_Quantity", "quantity > 0");
                table.ForeignKey("FK_WORK_ORDER_SPARE_PART_SPARE_PART_spare_part_id", x => x.spare_part_id,
                    "SPARE_PART", "spare_part_id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_WORK_ORDER_SPARE_PART_WORK_ORDER_work_order_id", x => x.work_order_id,
                    "WORK_ORDER", "work_order_id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex("IX_SPARE_PART_name_spare_part_id", "SPARE_PART", new[] { "name", "spare_part_id" });
        migrationBuilder.CreateIndex("IX_WORK_ORDER_SPARE_PART_spare_part_id", "WORK_ORDER_SPARE_PART", "spare_part_id");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("WORK_ORDER_SPARE_PART");
        migrationBuilder.DropTable("SPARE_PART");
    }
}
