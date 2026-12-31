using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mms.Api.Data.Migrations
{
    // Written by hand so that every step runs in the migration transaction with foreign keys on. EF would rebuild
    // WORK_ORDER outside a transaction.
    /// <inheritdoc />
    public partial class AddScheduledTask : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE WORK_ORDER ADD COLUMN scheduled_task TEXT NULL
                CONSTRAINT CK_ORDER_ScheduledTask CHECK (scheduled_task IS NULL OR (schedule_id IS NOT NULL AND length(trim(scheduled_task)) BETWEEN 1 AND 2000))
                """);

            // A schedule starts at version 1. Each order and each real edit adds exactly 1. Without any edit, the
            // current task is the one every order was created with. Otherwise the original is unknown and stays NULL.
            migrationBuilder.Sql("""
                UPDATE WORK_ORDER
                SET scheduled_task = (SELECT s.task FROM PREVENTIVE_SCHEDULE s WHERE s.schedule_id = WORK_ORDER.schedule_id)
                WHERE schedule_id IN (
                    SELECT s.schedule_id FROM PREVENTIVE_SCHEDULE s
                    WHERE s.version - 1 = (SELECT count(*) FROM WORK_ORDER o WHERE o.schedule_id = s.schedule_id))
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The previous schema has no place for the saved tasks. Never discard them.
            migrationBuilder.Sql("""
                CREATE TEMP TABLE migration_check (valid INTEGER CONSTRAINT CK_ScheduledTasksWouldBeLost CHECK (valid = 1));
                INSERT INTO migration_check SELECT NOT EXISTS (SELECT 1 FROM WORK_ORDER WHERE scheduled_task IS NOT NULL);
                DROP TABLE migration_check;
                """);
            migrationBuilder.Sql("ALTER TABLE WORK_ORDER DROP COLUMN scheduled_task");
        }
    }
}
