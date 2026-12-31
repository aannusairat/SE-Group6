using System.Net;
using System.Net.Http.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Mms.Api.Data;
using Mms.Api.Domain;
using Mms.Api.Dtos;
using Xunit;

namespace Mms.Api.Tests;

// A preventive order keeps the task it was created with (D18, D20).
public sealed class ScheduledTaskTests : MmsApiTest
{
    private const int Technician = 2;
    private const string Previous = "AddMonitoring";
    private const string Orders = """
        SELECT group_concat(work_order_id || '|' || version || '|' || ifnull(request_id, '-') || '|' || ifnull(schedule_id, '-')
            || '|' || ifnull(scheduled_due_date, '-') || '|' || created_by || '|' || assigned_to || '|' || ifnull(reviewed_by, '-')
            || '|' || priority || '|' || status || '|' || created_at || '|' || ifnull(started_at, '-') || '|' || ifnull(completed_at, '-')
            || '|' || ifnull(reviewed_at, '-') || '|' || ifnull(maintenance_description, '-') || '|' || other_cost, char(10)) AS Value
        FROM (SELECT * FROM WORK_ORDER ORDER BY work_order_id)
        """;
    private const string Tasks = """
        SELECT group_concat(work_order_id || ':' || ifnull(scheduled_task, 'NULL'), ', ') AS Value
        FROM (SELECT * FROM WORK_ORDER ORDER BY work_order_id)
        """;
    private HttpClient technician = null!;
    private HttpClient supervisor = null!;

    private DateOnly Due => DateOnly.FromDateTime(clock.GetLocalNow().DateTime).AddDays(5);

    private async Task Seed()
    {
        await Login(admin);
        technician = await Staff(StaffEmail, "Technician");
        supervisor = await Staff("supervisor@example.invalid", "Supervisor");
        await Write(admin, "equipment", new { name = "Pump", status = "Operational", category = "Plant", location = "Amman" });
    }

    private static async Task Ok(Task<HttpResponseMessage> action)
    {
        using var response = await action;
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
    }

    private Task Add(string task) =>
        Ok(Write(supervisor, "schedules", new { equipmentId = 1, task, intervalDays = 30, nextDueDate = Due }));

    private Task Edit(int version, string task, DateOnly due, int days = 30, bool isActive = true) => Ok(Write(supervisor, "schedules/1",
        new { expectedVersion = version, task, intervalDays = days, nextDueDate = due, isActive }, HttpMethod.Put));

    private Task Create(int version, DateOnly due) => Ok(Write(supervisor, "schedules/1/work-order",
        new { expectedVersion = version, expectedDueDate = due, technicianId = Technician, priority = "Low" }));

    private Task Start(int id) => Ok(Write(technician, $"work-orders/{id}/start", new { expectedVersion = 1 }));

    private Task Complete(int id) => Ok(Write(technician, $"work-orders/{id}/complete",
        new { expectedVersion = 2, maintenanceDescription = "Done", otherCost = 0 }));

    private static async Task<WorkOrderResponse> Order(HttpClient client, int id) =>
        (await client.GetFromJsonAsync<WorkOrderResponse>($"/api/work-orders/{id}"))!;

    private static async Task<(int, string, bool)[]> List(HttpClient client, string search = "") =>
        (await client.GetFromJsonAsync<PageResult<WorkOrderSummary>>("/api/work-orders?search=" + search))!.Items
            .Select(o => (o.WorkOrderId, o.Description, o.OriginalTaskMissing)).ToArray();

    private async Task Run(Func<MmsDbContext, Task> test)
    {
        await using var scope = host.Services.CreateAsyncScope();
        await test(scope.ServiceProvider.GetRequiredService<MmsDbContext>());
    }

    private static Task<string> Text(MmsDbContext db, string sql) => db.Database.SqlQueryRaw<string>(sql).SingleAsync();

    [Fact]
    public async Task EveryOrderKeepsTheTaskItWasCreatedWith()
    {
        await Seed();
        await Add("Grease bearings");
        // One order in each status: 1 reviewed, 2 completed, 3 in progress, 4 assigned.
        for (var index = 0; index < 4; index++)
            await Create(index + 1, Due.AddDays(30 * index));
        foreach (var id in new[] { 1, 2, 3 })
            await Start(id);
        foreach (var id in new[] { 1, 2 })
            await Complete(id);
        await Ok(Write(supervisor, "work-orders/1/review", new { expectedVersion = 3 }));

        await Edit(5, "Replace filter", Due.AddDays(120));
        await Create(6, Due.AddDays(120));

        foreach (var client in new[] { supervisor, technician })
        {
            for (var id = 1; id <= 4; id++)
            {
                var order = await Order(client, id);
                Assert.Equal(("Grease bearings", false), (order.Description, order.OriginalTaskMissing));
            }
            Assert.Equal("Replace filter", (await Order(client, 5)).Description);
            Assert.Equal([4, 3, 2, 1], (await List(client, "grease")).Select(o => o.Item1));
            Assert.Equal([(5, "Replace filter", false)], await List(client, "filter"));
        }
    }

    [Fact]
    public async Task ASavedTaskCannotBeChanged()
    {
        await Seed();
        await Add("Grease bearings");
        await Create(1, Due);
        await Run(async db =>
        {
            var order = await db.WorkOrders.SingleAsync();
            db.Entry(order).Property(o => o.ScheduledTask).CurrentValue = "Other";
            await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
        });
        await Run(async db => Assert.Equal("Grease bearings", (await db.WorkOrders.AsNoTracking().SingleAsync()).ScheduledTask));
    }

    [Fact]
    public async Task AnOrderWithoutASavedTaskShowsTheCurrentOneAndSaysSo()
    {
        await Seed();
        await Add("Grease bearings");
        await Create(1, Due);
        await Ok(Write(technician, "requests", new { submissionId = Guid.NewGuid(), equipmentId = 1, description = "Leak" }));
        await Ok(Write(supervisor, "requests/1/approve", new { expectedVersion = 1, expectedCycle = 1 }));
        await Ok(Write(supervisor, "requests/1/work-order", new { expectedVersion = 2, expectedCycle = 1, technicianId = Technician, priority = "Low" }));
        await Run(db => db.Database.ExecuteSqlRawAsync("UPDATE WORK_ORDER SET scheduled_task = NULL"));
        await Edit(2, "Replace filter", Due.AddDays(30));

        foreach (var client in new[] { supervisor, technician })
        {
            Assert.Equal([(2, "Leak", false), (1, "Replace filter", true)], await List(client));
            Assert.Equal(("Replace filter", true), ((await Order(client, 1)).Description, (await Order(client, 1)).OriginalTaskMissing));
            Assert.False((await Order(client, 2)).OriginalTaskMissing);
        }
    }

    // The proof behind the upgrade: version - 1 - orders is the number of edits, on every path that writes a schedule.
    [Fact]
    public async Task TheVersionCountsEveryOrderAndEveryEdit()
    {
        await Seed();
        await Add("Grease");
        async Task Edits(int expected)
        {
            await Run(async db => Assert.Equal(expected,
                (await db.Schedules.AsNoTracking().SingleAsync()).Version - 1 - await db.WorkOrders.CountAsync()));
        }
        await Edits(0);
        await Create(1, Due);
        await Create(2, Due.AddDays(30));
        // Nothing changes, so neither an unchanged save nor a refused write counts.
        await Edit(3, " Grease ", Due.AddDays(60));
        foreach (var (version, due) in new[] { (1, Due), (3, Due) })
            Assert.Equal(HttpStatusCode.Conflict, (await Write(supervisor, "schedules/1/work-order",
                new { expectedVersion = version, expectedDueDate = due, technicianId = Technician, priority = "Low" })).StatusCode);
        await Edits(0);
        await Edit(3, "Oil", Due.AddDays(60));
        await Edits(1);
        // Returning to the first text is still an edit, so the text is never proved by accident.
        await Edit(4, "Grease", Due.AddDays(60));
        await Edits(2);
        await Edit(5, "Grease", Due.AddDays(60), days: 60);
        await Edit(6, "Grease", Due.AddDays(90), days: 60);
        await Edit(7, "Grease", Due.AddDays(90), days: 60, isActive: false);
        await Edit(8, "Grease", Due.AddDays(90), days: 60);
        await Edits(6);
        await Create(9, Due.AddDays(90));
        await Edits(6);
    }

    // Schedule 1 was never edited, 2 was edited after its order, 3 was only deactivated, 4 has no order and
    // 5 has a version below its number of orders. Order 7 is corrective.
    private static async Task<string> Populate(MmsDbContext db)
    {
        await db.Database.MigrateAsync(Previous);
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO EQUIPMENT (equipment_id, facility_id, asset_tag, name, status) VALUES (3, 1, 'P-1', 'Pump', 'Operational');
            INSERT INTO MAINTENANCE_REQUEST (request_id, equipment_id, submitted_by, description, submitted_at, status, version, review_cycle)
            VALUES (7, 3, 1, 'Leak', '2026-01-01 08:00:00', 'Approved', 2, 1);
            INSERT INTO PREVENTIVE_SCHEDULE (schedule_id, equipment_id, task, interval_days, next_due_date, is_active, version)
            VALUES (1, 3, 'تشحيم | Grease', 30, '2026-04-01', 1, 3), (2, 3, 'New text', 30, '2026-03-01', 1, 3),
                   (3, 3, 'Oil', 30, '2026-03-01', 0, 3), (4, 3, 'Clean', 30, '2026-03-01', 1, 1), (5, 3, 'Odd', 30, '2026-03-01', 1, 1);
            INSERT INTO WORK_ORDER (work_order_id, version, schedule_id, scheduled_due_date, created_by, assigned_to, priority, status, created_at,
                started_at, completed_at, reviewed_by, reviewed_at, maintenance_description, other_cost)
            VALUES (1, 4, 1, '2026-02-01', 1, 1, 'Low', 'Reviewed', '2026-01-02 08:00:00.1234567', '2026-01-03 08:00:00', '2026-01-03 09:00:00', 1, '2026-01-04 08:00:00', 'Greased', '2.125'),
                   (2, 1, 1, '2026-03-01', 1, 1, 'High', 'Assigned', '2026-01-02 08:00:00', NULL, NULL, NULL, NULL, NULL, '0.0'),
                   (3, 1, 2, '2026-02-01', 1, 1, 'Low', 'Assigned', '2026-01-02 08:00:00', NULL, NULL, NULL, NULL, NULL, '0.0'),
                   (4, 1, 3, '2026-02-01', 1, 1, 'Low', 'Assigned', '2026-01-02 08:00:00', NULL, NULL, NULL, NULL, NULL, '0.0'),
                   (5, 1, 5, '2026-02-01', 1, 1, 'Low', 'Assigned', '2026-01-02 08:00:00', NULL, NULL, NULL, NULL, NULL, '0.0');
            INSERT INTO WORK_ORDER (work_order_id, request_id, created_by, assigned_to, priority, status, created_at)
            VALUES (7, 7, 1, 1, 'Medium', 'Assigned', '2026-01-02 08:00:00');
            INSERT INTO MAINTENANCE_RECORD (work_order_id) VALUES (1);
            UPDATE sqlite_sequence SET seq = 40 WHERE name = 'WORK_ORDER';
            """);
        return await Text(db, Orders);
    }

    [Fact]
    public Task TheUpgradeSavesProvedTasksOnlyAndKeepsEveryValue() => Run(async db =>
    {
        var before = await Populate(db);
        await db.Database.MigrateAsync();
        Assert.Equal(before, await Text(db, Orders));
        Assert.Equal("1:تشحيم | Grease, 2:تشحيم | Grease, 3:NULL, 4:NULL, 5:NULL, 7:NULL", await Text(db, Tasks));
        Assert.Equal("1|40|0|ok", await Text(db, """
            SELECT (SELECT count(*) FROM MAINTENANCE_RECORD) || '|' || (SELECT seq FROM sqlite_sequence WHERE name = 'WORK_ORDER')
                || '|' || (SELECT count(*) FROM pragma_foreign_key_check) || '|' || (SELECT integrity_check FROM pragma_integrity_check) AS Value
            """));

        // Only a preventive order can have a task, and it is never blank.
        foreach (var (task, id) in new[] { ("Oil", 7), (" ", 1) })
            Assert.Contains("CK_ORDER_ScheduledTask", (await Assert.ThrowsAsync<SqliteException>(() =>
                db.Database.ExecuteSqlAsync($"UPDATE WORK_ORDER SET scheduled_task = {task} WHERE work_order_id = {id}"))).Message);
    });

    [Fact]
    public Task ADowngradeNeverDiscardsASavedTask() => Run(async db =>
    {
        var before = await Populate(db);
        await db.Database.MigrateAsync();
        var tasks = await Text(db, Tasks);
        var error = await Assert.ThrowsAsync<SqliteException>(() => db.Database.MigrateAsync(Previous));
        Assert.Contains("CK_ScheduledTasksWouldBeLost", error.Message);
        Assert.Equal((before, tasks), (await Text(db, Orders), await Text(db, Tasks)));
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());

        // Without a saved task the downgrade loses nothing.
        await db.Database.ExecuteSqlRawAsync("UPDATE WORK_ORDER SET scheduled_task = NULL");
        await db.Database.MigrateAsync(Previous);
        Assert.Equal(before, await Text(db, Orders));
        await db.Database.MigrateAsync();
        Assert.Equal((before, tasks), (await Text(db, Orders), await Text(db, Tasks)));
    });

    [Fact]
    public Task AFailedUpgradeRollsBackAndCanBeRepeated() => Run(async db =>
    {
        var before = await Populate(db);
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER fail_backfill BEFORE UPDATE ON WORK_ORDER WHEN NEW.work_order_id = 2 BEGIN SELECT RAISE(ABORT, 'Blocked'); END
            """);
        await Assert.ThrowsAsync<SqliteException>(() => db.Database.MigrateAsync());
        Assert.Equal(before, await Text(db, Orders));
        Assert.Equal("0", await Text(db, "SELECT CAST(count(*) AS TEXT) AS Value FROM pragma_table_info('WORK_ORDER') WHERE name = 'scheduled_task'"));
        await db.Database.ExecuteSqlRawAsync("DROP TRIGGER fail_backfill");
        await db.Database.MigrateAsync();
        Assert.Equal(before, await Text(db, Orders));
    });
}
