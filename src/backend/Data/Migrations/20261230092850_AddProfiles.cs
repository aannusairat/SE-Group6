using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mms.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddProfiles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Check legacy facility values before SQLite begins its table rebuild.
            migrationBuilder.Sql("""
                CREATE TEMP TABLE profile_preflight (
                    valid INTEGER CONSTRAINT CK_LegacyFacilityProfile CHECK (valid = 1)
                );
                INSERT INTO profile_preflight
                SELECT length(trim(name)) BETWEEN 1 AND 150 AND length(trim(location)) BETWEEN 1 AND 200
                FROM FACILITY;
                DROP TABLE profile_preflight;
                """);

            migrationBuilder.DropCheckConstraint(
                name: "CK_USERS_Name",
                table: "USERS");

            migrationBuilder.DropCheckConstraint(
                name: "CK_EQUIPMENT_Name",
                table: "EQUIPMENT");

            migrationBuilder.AddColumn<DateTime>(
                name: "created_at",
                table: "USERS",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "last_login_at",
                table: "USERS",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "phone_number",
                table: "USERS",
                type: "TEXT",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "specialization",
                table: "USERS",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "contact_email",
                table: "FACILITY",
                type: "TEXT",
                maxLength: 254,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "contact_phone",
                table: "FACILITY",
                type: "TEXT",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "description",
                table: "FACILITY",
                type: "TEXT",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "category",
                table: "EQUIPMENT",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "installation_date",
                table: "EQUIPMENT",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "location",
                table: "EQUIPMENT",
                type: "TEXT",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "manufacturer",
                table: "EQUIPMENT",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "model",
                table: "EQUIPMENT",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "registered_at",
                table: "EQUIPMENT",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "serial_number",
                table: "EQUIPMENT",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_USERS_Name",
                table: "USERS",
                sql: "length(trim(full_name)) BETWEEN 1 AND 150");

            migrationBuilder.AddCheckConstraint(
                name: "CK_USERS_PhoneNumber",
                table: "USERS",
                sql: "length(phone_number) <= 30");

            migrationBuilder.AddCheckConstraint(
                name: "CK_USERS_Specialization",
                table: "USERS",
                sql: "length(specialization) <= 100");

            migrationBuilder.AddCheckConstraint(
                name: "CK_FACILITY_ContactEmail",
                table: "FACILITY",
                sql: "length(contact_email) <= 254");

            migrationBuilder.AddCheckConstraint(
                name: "CK_FACILITY_ContactPhone",
                table: "FACILITY",
                sql: "length(contact_phone) <= 30");

            migrationBuilder.AddCheckConstraint(
                name: "CK_FACILITY_Description",
                table: "FACILITY",
                sql: "length(description) <= 2000");

            migrationBuilder.AddCheckConstraint(
                name: "CK_FACILITY_Location",
                table: "FACILITY",
                sql: "length(trim(location)) BETWEEN 1 AND 200");

            migrationBuilder.AddCheckConstraint(
                name: "CK_FACILITY_Name",
                table: "FACILITY",
                sql: "length(trim(name)) BETWEEN 1 AND 150");

            migrationBuilder.AddCheckConstraint(
                name: "CK_EQUIPMENT_Category",
                table: "EQUIPMENT",
                sql: "length(category) <= 100");

            migrationBuilder.AddCheckConstraint(
                name: "CK_EQUIPMENT_Location",
                table: "EQUIPMENT",
                sql: "length(location) <= 200");

            migrationBuilder.AddCheckConstraint(
                name: "CK_EQUIPMENT_Manufacturer",
                table: "EQUIPMENT",
                sql: "length(manufacturer) <= 100");

            migrationBuilder.AddCheckConstraint(
                name: "CK_EQUIPMENT_Model",
                table: "EQUIPMENT",
                sql: "length(model) <= 100");

            migrationBuilder.AddCheckConstraint(
                name: "CK_EQUIPMENT_Name",
                table: "EQUIPMENT",
                sql: "length(trim(name)) BETWEEN 1 AND 150");

            migrationBuilder.AddCheckConstraint(
                name: "CK_EQUIPMENT_Registration",
                table: "EQUIPMENT",
                sql: "registered_at IS NULL OR (category IS NOT NULL AND length(trim(category)) > 0 AND location IS NOT NULL AND length(trim(location)) > 0)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_EQUIPMENT_SerialNumber",
                table: "EQUIPMENT",
                sql: "length(serial_number) <= 100");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_USERS_Name",
                table: "USERS");

            migrationBuilder.DropCheckConstraint(
                name: "CK_USERS_PhoneNumber",
                table: "USERS");

            migrationBuilder.DropCheckConstraint(
                name: "CK_USERS_Specialization",
                table: "USERS");

            migrationBuilder.DropCheckConstraint(
                name: "CK_FACILITY_ContactEmail",
                table: "FACILITY");

            migrationBuilder.DropCheckConstraint(
                name: "CK_FACILITY_ContactPhone",
                table: "FACILITY");

            migrationBuilder.DropCheckConstraint(
                name: "CK_FACILITY_Description",
                table: "FACILITY");

            migrationBuilder.DropCheckConstraint(
                name: "CK_FACILITY_Location",
                table: "FACILITY");

            migrationBuilder.DropCheckConstraint(
                name: "CK_FACILITY_Name",
                table: "FACILITY");

            migrationBuilder.DropCheckConstraint(
                name: "CK_EQUIPMENT_Category",
                table: "EQUIPMENT");

            migrationBuilder.DropCheckConstraint(
                name: "CK_EQUIPMENT_Location",
                table: "EQUIPMENT");

            migrationBuilder.DropCheckConstraint(
                name: "CK_EQUIPMENT_Manufacturer",
                table: "EQUIPMENT");

            migrationBuilder.DropCheckConstraint(
                name: "CK_EQUIPMENT_Model",
                table: "EQUIPMENT");

            migrationBuilder.DropCheckConstraint(
                name: "CK_EQUIPMENT_Name",
                table: "EQUIPMENT");

            migrationBuilder.DropCheckConstraint(
                name: "CK_EQUIPMENT_Registration",
                table: "EQUIPMENT");

            migrationBuilder.DropCheckConstraint(
                name: "CK_EQUIPMENT_SerialNumber",
                table: "EQUIPMENT");

            migrationBuilder.DropColumn(
                name: "created_at",
                table: "USERS");

            migrationBuilder.DropColumn(
                name: "last_login_at",
                table: "USERS");

            migrationBuilder.DropColumn(
                name: "phone_number",
                table: "USERS");

            migrationBuilder.DropColumn(
                name: "specialization",
                table: "USERS");

            migrationBuilder.DropColumn(
                name: "contact_email",
                table: "FACILITY");

            migrationBuilder.DropColumn(
                name: "contact_phone",
                table: "FACILITY");

            migrationBuilder.DropColumn(
                name: "description",
                table: "FACILITY");

            migrationBuilder.DropColumn(
                name: "category",
                table: "EQUIPMENT");

            migrationBuilder.DropColumn(
                name: "installation_date",
                table: "EQUIPMENT");

            migrationBuilder.DropColumn(
                name: "location",
                table: "EQUIPMENT");

            migrationBuilder.DropColumn(
                name: "manufacturer",
                table: "EQUIPMENT");

            migrationBuilder.DropColumn(
                name: "model",
                table: "EQUIPMENT");

            migrationBuilder.DropColumn(
                name: "registered_at",
                table: "EQUIPMENT");

            migrationBuilder.DropColumn(
                name: "serial_number",
                table: "EQUIPMENT");

            migrationBuilder.AddCheckConstraint(
                name: "CK_USERS_Name",
                table: "USERS",
                sql: "length(trim(full_name)) BETWEEN 1 AND 100");

            migrationBuilder.AddCheckConstraint(
                name: "CK_EQUIPMENT_Name",
                table: "EQUIPMENT",
                sql: "length(trim(name)) BETWEEN 1 AND 100");
        }
    }
}
