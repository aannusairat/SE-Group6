using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mms.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMonitoring : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SENSOR",
                columns: table => new
                {
                    sensor_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    equipment_id = table.Column<int>(type: "INTEGER", nullable: false),
                    sensor_type = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false, collation: "NOCASE"),
                    unit = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    threshold_value = table.Column<decimal>(type: "TEXT", precision: 12, scale: 3, nullable: false),
                    is_active = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SENSOR", x => x.sensor_id);
                    table.CheckConstraint("CK_SENSOR_Active", "is_active IN (0, 1)");
                    table.CheckConstraint("CK_SENSOR_Threshold", "CAST(threshold_value AS REAL) > 0 AND CAST(threshold_value AS REAL) <= 1000000");
                    table.CheckConstraint("CK_SENSOR_Type", "length(trim(sensor_type)) BETWEEN 1 AND 50");
                    table.CheckConstraint("CK_SENSOR_Unit", "length(trim(unit)) BETWEEN 1 AND 20");
                    table.ForeignKey(
                        name: "FK_SENSOR_EQUIPMENT_equipment_id",
                        column: x => x.equipment_id,
                        principalTable: "EQUIPMENT",
                        principalColumn: "equipment_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SENSOR_READING",
                columns: table => new
                {
                    reading_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    sensor_id = table.Column<int>(type: "INTEGER", nullable: false),
                    value = table.Column<decimal>(type: "TEXT", precision: 12, scale: 3, nullable: false),
                    recorded_at = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SENSOR_READING", x => x.reading_id);
                    table.CheckConstraint("CK_READING_Value", "CAST(value AS REAL) BETWEEN -999999999.999 AND 999999999.999");
                    table.ForeignKey(
                        name: "FK_SENSOR_READING_SENSOR_sensor_id",
                        column: x => x.sensor_id,
                        principalTable: "SENSOR",
                        principalColumn: "sensor_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ALERT",
                columns: table => new
                {
                    alert_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    reading_id = table.Column<int>(type: "INTEGER", nullable: false),
                    message = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    generated_at = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ALERT", x => x.alert_id);
                    table.CheckConstraint("CK_ALERT_Message", "length(trim(message)) BETWEEN 1 AND 500");
                    table.ForeignKey(
                        name: "FK_ALERT_SENSOR_READING_reading_id",
                        column: x => x.reading_id,
                        principalTable: "SENSOR_READING",
                        principalColumn: "reading_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ALERT_reading_id",
                table: "ALERT",
                column: "reading_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SENSOR_equipment_id_sensor_type",
                table: "SENSOR",
                columns: new[] { "equipment_id", "sensor_type" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SENSOR_READING_sensor_id_recorded_at",
                table: "SENSOR_READING",
                columns: new[] { "sensor_id", "recorded_at" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The previous schema has no place for sensors, readings or alerts. Never discard them.
            migrationBuilder.Sql("""
                CREATE TEMP TABLE DOWNGRADE_CHECK (valid INTEGER CONSTRAINT CK_SensorDataWouldBeLost CHECK (valid = 1));
                INSERT INTO DOWNGRADE_CHECK SELECT NOT EXISTS (SELECT 1 FROM SENSOR);
                DROP TABLE DOWNGRADE_CHECK;
                """);

            migrationBuilder.DropTable(
                name: "ALERT");

            migrationBuilder.DropTable(
                name: "SENSOR_READING");

            migrationBuilder.DropTable(
                name: "SENSOR");
        }
    }
}
