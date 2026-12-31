using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Mms.Api.Data;
using Mms.Api.Domain;
using Mms.Api.Dtos;
using Mms.Api.Services;
using Xunit;

namespace Mms.Api.Tests;

public sealed class ScheduleTests : MmsApiTest
{
    private const int Technician = 2;
    private const int Other = 4;
    private const string SupervisorEmail = "supervisor@example.invalid";
    private const string Stale = "urn:mms:stale-version";
    private const string Exists = "urn:mms:occurrence-exists";
    private HttpClient technician = null!;
    private HttpClient supervisor = null!;
    private HttpClient other = null!;

    private DateOnly Today => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);

    // Schedule 1 is due in 5 days and repeats every 30 days.
    private async Task Seed(bool withSchedule = true)
    {
        await Login(admin);
        technician = await Staff(StaffEmail, "Technician");
        supervisor = await Staff(SupervisorEmail, "Supervisor");
        other = await Staff("other@example.invalid", "Technician");
        foreach (var name in new[] { "Pump", "Boiler" })
            await Write(admin, "equipment", new { name, status = "Operational", category = "Plant", location = "Amman" });
        if (withSchedule)
            Assert.Equal(1, await Id(Add(), "scheduleId"));
    }

    private Task<HttpResponseMessage> Add(int equipmentId = 1, string task = "Grease bearings", int days = 30, DateOnly? due = null,
        HttpClient? client = null) =>
        Write(client ?? supervisor, "schedules", new { equipmentId, task, intervalDays = days, nextDueDate = due ?? Today.AddDays(5) });

    private Task<HttpResponseMessage> Edit(int version = 1, string task = "Grease bearings", int days = 30, DateOnly? due = null,
        bool isActive = true, HttpClient? client = null, int id = 1) =>
        Write(client ?? supervisor, $"schedules/{id}", new { expectedVersion = version, task, intervalDays = days,
            nextDueDate = due ?? Today.AddDays(5), isActive }, HttpMethod.Put);

    private Task<HttpResponseMessage> Create(int version = 1, DateOnly? due = null, int technicianId = Technician,
        string priority = "High", HttpClient? client = null, int id = 1) =>
        Write(client ?? supervisor, $"schedules/{id}/work-order",
            new { expectedVersion = version, expectedDueDate = due ?? Today.AddDays(5), technicianId, priority });

    private static async Task Ok(Task<HttpResponseMessage> action)
    {
        using var response = await action;
        Assert.True(response.StatusCode == HttpStatusCode.NoContent, await response.Content.ReadAsStringAsync());
    }

    private static async Task<int> Id(Task<HttpResponseMessage> action, string name = "workOrderId")
    {
        using var response = await action;
        Assert.True(response.StatusCode == HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty(name).GetInt32();
    }

    private static async Task Refused(Task<HttpResponseMessage> action, HttpStatusCode status, string type = "")
    {
        using var response = await action;
        Assert.Equal(status, response.StatusCode);
        Assert.Contains(type, await response.Content.ReadAsStringAsync());
    }

    private async Task<ScheduleResponse> Schedule(int id = 1) =>
        (await supervisor.GetFromJsonAsync<ScheduleResponse>($"/api/schedules/{id}"))!;

    private async Task<PageResult<ScheduleSummary>> Schedules(string query = "") =>
        (await supervisor.GetFromJsonAsync<PageResult<ScheduleSummary>>("/api/schedules" + query))!;

    private async Task<T> Read<T>(Func<MmsDbContext, Task<T>> query)
    {
        await using var scope = host.Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<MmsDbContext>());
    }

    [Fact]
    public async Task ASupervisorAddsEditsAndDeactivatesASchedule()
    {
        await Seed(withSchedule: false);
        Assert.Equal(1, await Id(Add(task: "  Grease bearings  "), "scheduleId"));
        Assert.Equal(new ScheduleResponse(1, 1, "EQP-000001", "Pump", "Amman", "Operational", "Grease bearings", 30,
            Today.AddDays(5), true, "Upcoming", 1, null, null), await Schedule());

        await Ok(Edit(1, "Grease and inspect", 14, Today.AddDays(-1)));
        var item = await Schedule();
        Assert.Equal(("Grease and inspect", 14, Today.AddDays(-1), "Overdue", 2, 1),
            (item.Task, item.IntervalDays, item.NextDueDate, item.Status, item.Version, item.EquipmentId));

        // The same normalized values write nothing.
        await Ok(Edit(2, " Grease and inspect ", 14, Today.AddDays(-1)));
        Assert.Equal(2, (await Schedule()).Version);
        await Refused(Edit(1), HttpStatusCode.Conflict, Stale);

        await Ok(Edit(2, "Grease and inspect", 14, Today.AddDays(-1), isActive: false));
        Assert.Equal((false, "Inactive", 3), ((await Schedule()).IsActive, (await Schedule()).Status, (await Schedule()).Version));
        await Refused(Create(3, Today.AddDays(-1)), HttpStatusCode.Conflict, "urn:mms:schedule-inactive");
        await Ok(Edit(3, "Grease and inspect", 14, Today.AddDays(-1)));
        await Id(Create(4, Today.AddDays(-1)));
        // The approved event list has no schedule event.
        Assert.Equal(0, await Read(db => db.ActivityLogs.CountAsync(a => a.ActorId == 3)));
    }

    [Fact]
    public async Task AnOrderTakesTheDueDateAndAdvancesTheScheduleOnce()
    {
        await Seed();
        var due = Today.AddDays(5);
        Assert.Equal(1, await Id(Create()));
        var item = await Schedule();
        Assert.Equal((due.AddDays(30), 2, 1, due), (item.NextDueDate, item.Version, item.LastWorkOrderId, item.LastDueDate));

        await Refused(Create(), HttpStatusCode.Conflict, Stale);
        await Refused(Create(2, due), HttpStatusCode.Conflict, Stale);
        Assert.Equal(1, await Read(db => db.WorkOrders.CountAsync()));
        // Work for the next date may be planned early.
        Assert.Equal(2, await Id(Create(2, due.AddDays(30))));
        Assert.Equal(due.AddDays(60), (await Schedule()).NextDueDate);
    }

    [Fact]
    public async Task AnOverdueScheduleAdvancesFromItsDueDate()
    {
        await Seed(withSchedule: false);
        await Id(Add(days: 30, due: Today.AddDays(-45)), "scheduleId");
        await Id(Create(due: Today.AddDays(-45)));
        // One missed occurrence remains, so the schedule is still overdue.
        Assert.Equal((Today.AddDays(-15), "Overdue"), ((await Schedule()).NextDueDate, (await Schedule()).Status));
        await Id(Create(2, Today.AddDays(-15)));
        Assert.Equal((Today.AddDays(15), "Upcoming"), ((await Schedule()).NextDueDate, (await Schedule()).Status));
    }

    [Fact]
    public async Task ADueDateNeverHasTwoOrders()
    {
        await Seed();
        var due = Today.AddDays(5);
        await Id(Create());
        await Refused(Edit(2, due: due), HttpStatusCode.Conflict, Exists);
        Assert.Equal((due.AddDays(30), 2), ((await Schedule()).NextDueDate, (await Schedule()).Version));

        // An earlier date is free, but advancing from it reaches the date that already has an order.
        await Ok(Edit(2, due: due.AddDays(-30)));
        await Id(Create(3, due.AddDays(-30)));
        await Refused(Create(4, due), HttpStatusCode.Conflict, Exists);
        Assert.Equal(2, await Read(db => db.WorkOrders.CountAsync()));
        // The other details can still be edited, and a free date continues the plan.
        await Ok(Edit(4, "New text", due: due));
        await Ok(Edit(5, "New text", due: due.AddDays(30)));
        await Id(Create(6, due.AddDays(30)));
    }

    [Fact]
    public async Task APreventiveOrderIsExecutedLikeAnyOther()
    {
        await Seed();
        var due = Today.AddDays(5);
        await Id(Create());
        var order = (await technician.GetFromJsonAsync<WorkOrderResponse>("/api/work-orders/1"))!;
        Assert.Equal(("Preventive", null, 1, due, 1, "Pump", "Grease bearings", "High", "Assigned"),
            (order.Source, order.RequestId, order.ScheduleId, order.ScheduledDueDate, order.EquipmentId, order.EquipmentName,
                order.Description, order.Priority, order.Status));

        await Ok(Write(supervisor, "work-orders/1/reassign", new { expectedVersion = 1, technicianId = Other, reason = "On leave", confirmed = true }));
        Assert.Equal(HttpStatusCode.NotFound, (await technician.GetAsync("/api/work-orders/1")).StatusCode);
        var entry = Assert.Single((await admin.GetFromJsonAsync<PageResult<ActivityResponse>>("/api/activity?eventType=WorkOrderReassigned&search=pump"))!.Items);
        Assert.Equal((1, "Pump", "EQP-000001"), (entry.TargetId, entry.TargetName, entry.AssetTag));

        await Ok(Write(other, "work-orders/1/start", new { expectedVersion = 2 }));
        var started = clock.Now.UtcDateTime;
        clock.Now += TimeSpan.FromMinutes(20);
        await Ok(Write(other, "work-orders/1/complete", new { expectedVersion = 3, maintenanceDescription = "Greased", otherCost = 2.5m,
            downtimeStart = started, downtimeEnd = started.AddMinutes(10) }));
        await Ok(Write(supervisor, "work-orders/1/review", new { expectedVersion = 4 }));
        order = (await supervisor.GetFromJsonAsync<WorkOrderResponse>("/api/work-orders/1"))!;
        Assert.Equal(("Reviewed", 600d, 2.5m), (order.Status, order.DowntimeSeconds, order.OtherCost));
        // Finishing the work does not move the plan.
        Assert.Equal(due.AddDays(30), (await Schedule()).NextDueDate);
    }

    [Fact]
    public async Task WorkOrderListsMixBothSources()
    {
        await Seed();
        await Write(technician, "requests", new { submissionId = Guid.NewGuid(), equipmentId = 2, description = "Leak" });
        await Ok(Write(supervisor, "requests/1/approve", new { expectedVersion = 1, expectedCycle = 1 }));
        await Id(Write(supervisor, "requests/1/work-order", new { expectedVersion = 2, expectedCycle = 1, technicianId = Technician, priority = "Low" }));
        await Id(Create());

        async Task<(int, string, string, string)[]> List(HttpClient client, string query = "") =>
            (await client.GetFromJsonAsync<PageResult<WorkOrderSummary>>("/api/work-orders" + query))!.Items
                .Select(o => (o.WorkOrderId, o.Source, o.EquipmentName, o.Description)).ToArray();
        var preventive = (2, "Preventive", "Pump", "Grease bearings");
        var corrective = (1, "Corrective", "Boiler", "Leak");
        foreach (var client in new[] { supervisor, technician })
            Assert.Equal(new[] { preventive, corrective }, await List(client));
        Assert.Empty(await List(other));
        Assert.Equal(new[] { preventive }, await List(supervisor, "?search=GREASE"));
        Assert.Equal(new[] { preventive }, await List(technician, "?search=pump&priority=High"));
        Assert.Equal(new[] { corrective }, await List(supervisor, "?search=leak"));
        Assert.Equal(new[] { corrective }, await List(supervisor, "?pageSize=1&page=2"));
        Assert.Equal(new WorkOrderCounts(2, 2, 0, 0, 0), await supervisor.GetFromJsonAsync<WorkOrderCounts>("/api/work-orders/summary"));
        var order = (await supervisor.GetFromJsonAsync<WorkOrderResponse>("/api/work-orders/1"))!;
        Assert.Equal(("Corrective", 1, null, null), (order.Source, order.RequestId, order.ScheduleId, order.ScheduledDueDate));
    }

    [Fact]
    public async Task ListsSortFilterSearchAndCount()
    {
        await Seed();
        await Id(Add(2, "Clean 50% filter", due: Today.AddDays(-1)), "scheduleId");
        await Id(Add(2, "Check valve", due: Today), "scheduleId");
        await Id(Add(1, "Old plan", due: Today.AddDays(-9)), "scheduleId");
        await Ok(Edit(1, "Old plan", due: Today.AddDays(-9), isActive: false, id: 4));

        async Task<int[]> Ids(string query = "") => (await Schedules(query)).Items.Select(s => s.ScheduleId).ToArray();
        // Most urgent first, inactive last. Work due today is not overdue.
        Assert.Equal(new[] { 2, 3, 1, 4 }, await Ids());
        Assert.Equal(new[] { 2 }, await Ids("?status=Overdue"));
        Assert.Equal(new[] { 3, 1 }, await Ids("?status=Upcoming"));
        Assert.Equal(new[] { 4 }, await Ids("?status=Inactive"));
        Assert.Equal(new[] { "Overdue", "Upcoming", "Upcoming", "Inactive" }, (await Schedules()).Items.Select(s => s.Status));
        Assert.Equal(new[] { 2, 3 }, await Ids("?search=BOILER"));
        Assert.Equal(new[] { 2 }, await Ids("?search=%25"));
        Assert.Equal(new[] { 1, 4 }, await Ids("?search=eqp-000001"));
        var page = await Schedules("?pageSize=1&page=2");
        Assert.Equal((3, 4), (Assert.Single(page.Items).ScheduleId, page.TotalCount));
        Assert.Equal(new ScheduleCounts(4, 1, 2, 1), await supervisor.GetFromJsonAsync<ScheduleCounts>("/api/schedules/summary"));
        foreach (var query in new[] { "?status=Active", "?page=0", "?pageSize=101" })
            Assert.Equal(HttpStatusCode.BadRequest, (await supervisor.GetAsync("/api/schedules" + query)).StatusCode);
    }

    [Fact]
    public async Task OverdueFollowsTheLocalDayOfTheFacility()
    {
        // 22:30 UTC is 01:30 on the next day in Amman.
        clock.Zone = TimeZoneInfo.CreateCustomTimeZone("Test", TimeSpan.FromHours(3), "Test", "Test");
        clock.Now = new DateTimeOffset(2027, 3, 10, 22, 30, 0, TimeSpan.Zero);
        await Seed(withSchedule: false);
        await Id(Add(due: new DateOnly(2027, 3, 10)), "scheduleId");
        await Id(Add(due: new DateOnly(2027, 3, 11)), "scheduleId");
        Assert.Equal(("Overdue", "Upcoming"), ((await Schedule(1)).Status, (await Schedule(2)).Status));
        Assert.Equal(new ScheduleCounts(2, 1, 1, 0), await supervisor.GetFromJsonAsync<ScheduleCounts>("/api/schedules/summary"));
    }

    [Fact]
    public async Task InvalidInputIsRefusedWithoutAChange()
    {
        await Seed();
        foreach (var task in new[] { "", " \t\n", "\u200B", "Bad\0", new string('x', 2001) })
        {
            await Refused(Add(task: task), HttpStatusCode.BadRequest);
            await Refused(Edit(task: task), HttpStatusCode.BadRequest);
        }
        foreach (var days in new[] { 0, -1, 3651 })
        {
            await Refused(Add(days: days), HttpStatusCode.BadRequest);
            await Refused(Edit(days: days), HttpStatusCode.BadRequest);
        }
        foreach (var due in new[] { new DateOnly(1999, 12, 31), new DateOnly(2101, 1, 1) })
        {
            await Refused(Add(due: due), HttpStatusCode.BadRequest);
            await Refused(Edit(due: due), HttpStatusCode.BadRequest);
        }
        await Refused(Add(equipmentId: 99), HttpStatusCode.NotFound);
        await Refused(Edit(id: 9), HttpStatusCode.NotFound);
        await Refused(Create(id: 9), HttpStatusCode.NotFound);
        foreach (var body in new object[] {
            new { equipmentId = 1, task = "Oil", intervalDays = 30 },
            new { equipmentId = 1, task = "Oil", intervalDays = 30, nextDueDate = "2027-02-30" },
            new { equipmentId = 1, task = "Oil", intervalDays = "30", nextDueDate = "2027-02-01" },
            new { equipmentId = 1, task = "Oil", intervalDays = 30, nextDueDate = "2027-02-01", isActive = false } })
            await Refused(Write(supervisor, "schedules", body), HttpStatusCode.BadRequest);
        // The equipment is fixed after creation.
        await Refused(Write(supervisor, "schedules/1", new { expectedVersion = 1, equipmentId = 2, task = "Oil", intervalDays = 30,
            nextDueDate = Today, isActive = true }, HttpMethod.Put), HttpStatusCode.BadRequest);
        foreach (var priority in new[] { "", "Urgent", "high", "1" })
            await Refused(Create(priority: priority), HttpStatusCode.BadRequest);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await Write(supervisor, "schedules/1", method: HttpMethod.Delete)).StatusCode);

        await Ok(Write(admin, $"users/{Other}/deactivate", new { expectedVersion = 1 }));
        foreach (var id in new[] { 1, 3, Other, 99 })
            await Refused(Create(technicianId: id), HttpStatusCode.Conflict, "urn:mms:technician-unavailable");
        Assert.Equal((1, Today.AddDays(5)), ((await Schedule()).Version, (await Schedule()).NextDueDate));
        Assert.Equal((1, 0), (await Read(db => db.Schedules.CountAsync()), await Read(db => db.WorkOrders.CountAsync())));
    }

    [Fact]
    public async Task ADueDatePastTheLimitCanStayButNotBeEntered()
    {
        await Seed(withSchedule: false);
        var last = new DateOnly(2100, 12, 31);
        await Id(Add(due: last), "scheduleId");
        await Id(Create(due: last));
        // BR-07 moved the date past the limit.
        var stored = last.AddDays(30);
        Assert.Equal((stored, 2), ((await Schedule()).NextDueDate, (await Schedule()).Version));

        await Refused(Edit(2, due: stored.AddDays(1)), HttpStatusCode.BadRequest);
        await Refused(Edit(2, due: stored.AddDays(-1)), HttpStatusCode.BadRequest);
        await Refused(Edit(2, due: default(DateOnly)), HttpStatusCode.BadRequest);
        // The unchanged date does not switch off the other rules.
        await Refused(Edit(2, task: " ", due: stored), HttpStatusCode.BadRequest);
        // An old version is reported first, because only the current record knows the stored date.
        await Refused(Edit(1, due: stored.AddDays(1)), HttpStatusCode.Conflict, Stale);
        await Refused(Edit(2, due: last), HttpStatusCode.Conflict, Exists);
        await Ok(Edit(2, due: stored));
        Assert.Equal(2, (await Schedule()).Version);

        await Ok(Edit(2, "Grease and inspect", 14, stored));
        await Ok(Edit(3, "Grease and inspect", 14, stored, isActive: false));
        await Ok(Edit(4, "Grease and inspect", 14, stored));
        // Once a date within the limit is saved, the old one counts as new.
        await Ok(Edit(5, due: last.AddDays(-1)));
        await Refused(Edit(6, due: stored), HttpStatusCode.BadRequest);
        Assert.Equal((last.AddDays(-1), 6, true), ((await Schedule()).NextDueDate, (await Schedule()).Version, (await Schedule()).IsActive));
    }

    [Fact]
    public async Task OnlySupervisorsReachSchedules()
    {
        await Seed();
        using var anonymous = Client();
        foreach (var (client, status) in new[] { (anonymous, HttpStatusCode.Unauthorized), (admin, HttpStatusCode.Forbidden), (technician, HttpStatusCode.Forbidden) })
        {
            foreach (var path in new[] { "schedules", "schedules/summary", "schedules/1" })
                Assert.Equal(status, (await client.GetAsync("/api/" + path)).StatusCode);
            await Refused(Add(client: client), status);
            await Refused(Edit(client: client), status);
            await Refused(Create(client: client), status);
        }
        // A missing antiforgery token is refused.
        Assert.Equal(HttpStatusCode.BadRequest, (await supervisor.PostAsJsonAsync("/api/schedules",
            new { equipmentId = 1, task = "Oil", intervalDays = 30, nextDueDate = Today })).StatusCode);
        Assert.Equal((1, 0), (await Read(db => db.Schedules.CountAsync()), await Read(db => db.WorkOrders.CountAsync())));
    }

    [Fact]
    public async Task ServicesCheckRolesWithoutTheController()
    {
        await Seed();
        await using var scope = host.Services.CreateAsyncScope();
        var auth = scope.ServiceProvider.GetRequiredService<AuthService>();
        var maintenance = scope.ServiceProvider.GetRequiredService<MaintenanceService>();
        var details = new ScheduleDetails("Oil", 30, Today);
        foreach (var email in new[] { AdminEmail, StaffEmail, null })
        {
            var actor = email is null ? new ClaimsPrincipal() : (await auth.LoginAsync(email, password, new ClaimsPrincipal(), default))!;
            Assert.Null(await maintenance.ListSchedulesAsync(actor, new ScheduleQuery(), default));
            Assert.Null(await maintenance.CountSchedulesAsync(actor, default));
            Assert.Null(await maintenance.GetScheduleAsync(actor, 1, default));
            Assert.Equal(ScheduleResult.Unauthorized, (await maintenance.CreateScheduleAsync(actor, 1, details, default)).Result);
            Assert.Equal(ScheduleResult.Unauthorized, await maintenance.UpdateScheduleAsync(actor, 1, 1, details, true, default));
            Assert.Equal(ScheduleResult.Unauthorized,
                (await maintenance.CreatePreventiveOrderAsync(actor, 1, 1, Today.AddDays(5), Technician, Priority.Low, default)).Result);
        }
    }

    [Fact]
    public async Task AFailedAdvanceRollsBackTheOrder()
    {
        await Seed();
        await Read(db => db.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER fail_advance BEFORE UPDATE ON PREVENTIVE_SCHEDULE BEGIN SELECT RAISE(ABORT, 'test'); END
            """));
        await Refused(Create(), HttpStatusCode.InternalServerError);
        Assert.Equal(0, await Read(db => db.WorkOrders.CountAsync()));
        Assert.Equal((Today.AddDays(5), 1), ((await Schedule()).NextDueDate, (await Schedule()).Version));
    }

    [Fact]
    public async Task CompetingCreationsStoreOneOrderAndAdvanceOnce()
    {
        await Seed();
        using var second = await Staff("second@example.invalid", "Supervisor");
        var results = await Task.WhenAll(Create(), Create(client: second), Create(technicianId: Other), Create(technicianId: Other, client: second));
        Assert.Single(results, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Equal(3, results.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(1, await Read(db => db.WorkOrders.CountAsync()));
        Assert.Equal((Today.AddDays(35), 2), ((await Schedule()).NextDueDate, (await Schedule()).Version));
    }

    [Fact]
    public async Task AnEditAndAnOrderNeverBothSucceed()
    {
        await Seed();
        using var second = await Staff("second@example.invalid", "Supervisor");
        var results = await Task.WhenAll(Create(), Edit(isActive: false, client: second));
        Assert.Single(results, r => r.IsSuccessStatusCode);
        Assert.Single(results, r => r.StatusCode == HttpStatusCode.Conflict);
        var created = results[0].IsSuccessStatusCode;
        var item = await Schedule();
        Assert.Equal((created, 2, Today.AddDays(created ? 35 : 5)), (item.IsActive, item.Version, item.NextDueDate));
        Assert.Equal(created ? 1 : 0, await Read(db => db.WorkOrders.CountAsync()));
    }

    [Fact]
    public async Task OpenPreventiveWorkProtectsItsTechnician()
    {
        await Seed();
        await Id(Create());
        await Refused(Write(admin, $"users/{Technician}/deactivate", new { expectedVersion = 1 }), HttpStatusCode.Conflict, "urn:mms:open-assignments");
    }

    [Fact]
    public void DomainRulesHoldWithoutTheServices()
    {
        static ActiveUser User(UserRole role) => new(3, "Staff", SupervisorEmail, role, 1, null, null, null, null);
        var details = new ScheduleDetails(" Oil ", 7, new DateOnly(2027, 1, 28));
        Assert.Throws<InvalidOperationException>(() => PreventiveMaintenanceSchedule.Create(User(UserRole.Technician), 1, details));
        var schedule = PreventiveMaintenanceSchedule.Create(User(UserRole.Supervisor), 1, details);
        var assignee = new User { UserId = 2, FullName = "T", Email = "t@example.invalid", PasswordHash = "x", Role = UserRole.Technician, IsActive = true };
        var order = WorkOrder.CreatePreventive(User(UserRole.Supervisor), schedule, assignee, Priority.Low, DateTime.UtcNow);
        schedule.AdvanceDueDate();
        Assert.Equal(("Oil", new DateOnly(2027, 2, 4), 2), (schedule.Task, schedule.NextDueDate, schedule.Version));
        Assert.Equal((null, new DateOnly(2027, 1, 28)), (order.RequestId, order.ScheduledDueDate));

        Assert.True(schedule.Update(User(UserRole.Supervisor), new("Oil", 7, schedule.NextDueDate), false));
        Assert.Throws<InvalidOperationException>(schedule.AdvanceDueDate);
        Assert.Throws<InvalidOperationException>(() =>
            WorkOrder.CreatePreventive(User(UserRole.Supervisor), schedule, assignee, Priority.Low, DateTime.UtcNow));
        foreach (var date in new[] { default, new DateOnly(1999, 12, 31), new DateOnly(2101, 1, 1) })
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                PreventiveMaintenanceSchedule.Create(User(UserRole.Supervisor), 1, details with { NextDueDate = date }));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                schedule.Update(User(UserRole.Supervisor), details with { NextDueDate = date }, true));
        }
        Assert.Equal((new DateOnly(2027, 2, 4), false), (schedule.NextDueDate, schedule.IsActive));
        Assert.True(PreventiveMaintenanceSchedule.IsValidInterval(3650));
        Assert.False(PreventiveMaintenanceSchedule.IsValidInterval(0));
    }
}
