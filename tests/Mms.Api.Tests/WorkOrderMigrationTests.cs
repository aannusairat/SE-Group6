using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Mms.Api.Data;
using Xunit;

namespace Mms.Api.Tests;

public sealed class WorkOrderMigrationTests : MmsApiTest
{
    private const string Previous = "AddActivityLog";
    private const string Log = """
        SELECT group_concat(activity_id || '|' || actor_id || '|' || occurred_at || '|' || event_type || '|' || ifnull(target_user_id, '-')
            || '|' || ifnull(facility_id, '-') || '|' || ifnull(equipment_id, '-') || '|' || ifnull(request_id, '-')
            || '|' || ifnull(review_cycle, '-') || '|' || ifnull(reason, '-'), char(10)) AS Value FROM ACTIVITY_LOG
        """;
    private const string Schema = """
        SELECT group_concat(name || ':' || sql, char(10)) AS Value FROM
            (SELECT name, sql FROM sqlite_master WHERE type = 'index' AND tbl_name = 'ACTIVITY_LOG' AND sql IS NOT NULL ORDER BY name)
        """;

    // A populated v0.4.1 log with every kind of target, gaps, repeated cycles, Arabic text and a used sequence number.
    private static async Task<string> Populate(MmsDbContext db)
    {
        await db.Database.MigrateAsync(Previous);
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO EQUIPMENT (equipment_id, facility_id, asset_tag, name, status) VALUES (3, 1, 'P-1', 'Pump', 'Operational');
            INSERT INTO MAINTENANCE_REQUEST (request_id, equipment_id, submitted_by, description, submitted_at, status, version, review_cycle)
            VALUES (7, 3, 1, 'Leak', '2026-01-01 08:00:00', 'Approved', 4, 2);
            INSERT INTO ACTIVITY_LOG (activity_id, actor_id, occurred_at, event_type, target_user_id, facility_id, equipment_id, request_id, review_cycle, reason)
            VALUES (2, 1, '2026-01-01 08:00:00.1234567', 'UserUpdated', 1, NULL, NULL, NULL, NULL, NULL),
                   (3, 1, '2026-01-01 08:00:00', 'FacilityUpdated', NULL, 1, NULL, NULL, NULL, NULL),
                   (5, 1, '2026-01-01 08:00:00', 'EquipmentRegistered', NULL, NULL, 3, NULL, NULL, NULL),
                   (8, 1, '2026-01-01 09:00:00', 'RequestRejected', NULL, NULL, NULL, 7, 1, 'مكرر | Duplicate'),
                   (9, 1, '2026-01-01 10:00:00', 'RequestReopened', NULL, NULL, NULL, 7, 2, 'New evidence'),
                   (10, 1, '2026-01-01 11:00:00', 'RequestApproved', NULL, NULL, NULL, 7, 2, NULL);
            UPDATE sqlite_sequence SET seq = 40 WHERE name = 'ACTIVITY_LOG';
            """);
        return await Text(db, Log);
    }

    private static Task<string> Text(MmsDbContext db, string sql) => db.Database.SqlQueryRaw<string>(sql).SingleAsync();

    private static Task<int> Count(MmsDbContext db, string sql) =>
        db.Database.SqlQueryRaw<int>(sql).SingleAsync();

    private async Task Run(Func<MmsDbContext, Task> test)
    {
        await using var scope = host.Services.CreateAsyncScope();
        await test(scope.ServiceProvider.GetRequiredService<MmsDbContext>());
    }

    [Fact]
    public Task UpgradeAndDowngradeKeepEveryEvent() => Run(async db =>
    {
        var before = await Populate(db);
        var indexes = await Text(db, Schema);
        await db.Database.MigrateAsync();
        Assert.Equal(before, await Text(db, Log));
        Assert.Equal(0, await Count(db, "SELECT count(*) AS Value FROM pragma_foreign_key_check"));
        Assert.Equal("ok", await Text(db, "SELECT integrity_check AS Value FROM pragma_integrity_check"));
        Assert.Equal(0, await Count(db, "SELECT count(*) AS Value FROM ACTIVITY_LOG WHERE work_order_id IS NOT NULL OR previous_assignee_id IS NOT NULL OR new_assignee_id IS NOT NULL"));
        Assert.Equal(0, await Count(db, "SELECT count(*) AS Value FROM PREVENTIVE_SCHEDULE"));
        // A number that was already used is never given to another event.
        Assert.Equal(1, await Count(db, "SELECT count(*) AS Value FROM sqlite_sequence WHERE name = 'ACTIVITY_LOG' AND seq = 40"));

        await db.Database.MigrateAsync(Previous);
        Assert.Equal((before, indexes), (await Text(db, Log), await Text(db, Schema)));
        Assert.Equal(1, await Count(db, "SELECT count(*) AS Value FROM sqlite_sequence WHERE name = 'ACTIVITY_LOG' AND seq = 40"));
        await db.Database.MigrateAsync();
        Assert.Equal(before, await Text(db, Log));
    });

    [Fact]
    public Task AFailedUpgradeRollsBackAndCanBeRepeated() => Run(async db =>
    {
        var before = await Populate(db);
        // The name collides with the last index of the migration.
        await db.Database.ExecuteSqlRawAsync("CREATE INDEX IX_ACTIVITY_LOG_work_order_id_activity_id ON USERS (role)");
        await Assert.ThrowsAsync<SqliteException>(() => db.Database.MigrateAsync());
        Assert.Equal(before, await Text(db, Log));
        Assert.Equal(0, await Count(db, "SELECT count(*) AS Value FROM sqlite_master WHERE name IN ('WORK_ORDER', 'PREVENTIVE_SCHEDULE', 'MAINTENANCE_RECORD', 'ACTIVITY_NEW')"));
        Assert.Equal(new[] { "20261230143015_AddWorkOrders", "20261231000000_AddSparePartsCosts", "20261231110240_AddMonitoring",
            "20261231140202_AddScheduledTask" },
            await db.Database.GetPendingMigrationsAsync());
        await db.Database.ExecuteSqlRawAsync("DROP INDEX IX_ACTIVITY_LOG_work_order_id_activity_id");
        await db.Database.MigrateAsync();
        Assert.Equal(before, await Text(db, Log));
    });

    [Theory]
    [InlineData("INSERT INTO WORK_ORDER (request_id, created_by, assigned_to, priority, status, created_at) VALUES (7, 1, 1, 'Low', 'Assigned', '2026-01-02')")]
    [InlineData("INSERT INTO PREVENTIVE_SCHEDULE (equipment_id, task, interval_days, next_due_date, is_active) VALUES (3, 'Inspect', 30, '2026-02-01', 1)")]
    public Task DowngradeRefusesToDiscardWorkOrders(string row) => Run(async db =>
    {
        var before = await Populate(db);
        await db.Database.MigrateAsync();
        await db.Database.ExecuteSqlRawAsync(row);
        var error = await Assert.ThrowsAsync<SqliteException>(() => db.Database.MigrateAsync(Previous));
        Assert.Contains("CK_WorkOrdersWouldBeLost", error.Message);
        Assert.Equal(before, await Text(db, Log));
        Assert.Equal(1, await Count(db, "SELECT count(*) AS Value FROM WORK_ORDER") + await Count(db, "SELECT count(*) AS Value FROM PREVENTIVE_SCHEDULE"));
        Assert.Equal(new[] { "20261231000000_AddSparePartsCosts", "20261231110240_AddMonitoring",
            "20261231140202_AddScheduledTask" }, await db.Database.GetPendingMigrationsAsync());
    });
}
