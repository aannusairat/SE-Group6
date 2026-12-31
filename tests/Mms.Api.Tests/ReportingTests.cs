using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Mms.Api.Data;
using Mms.Api.Domain;
using Mms.Api.Dtos;
using Mms.Api.Services;
using Xunit;

namespace Mms.Api.Tests;

public sealed class ReportingTests : MmsApiTest
{
    private const int Technician = 2;
    private HttpClient technician = null!;
    private HttpClient supervisor = null!;
    private HttpClient other = null!;

    private DateOnly Today => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);

    private async Task Seed()
    {
        await Login(admin);
        technician = await Staff(StaffEmail, "Technician");
        supervisor = await Staff("supervisor@example.invalid", "Supervisor");
        other = await Staff("other@example.invalid", "Technician");
        foreach (var name in new[] { "Pump", "Boiler" })
            await Write(admin, "equipment", new { name, status = "Operational", category = "Plant", location = "Amman" });
    }

    private void Wait(double minutes) => clock.Now += TimeSpan.FromMinutes(minutes);

    private static async Task Ok(Task<HttpResponseMessage> action)
    {
        using var response = await action;
        Assert.True(response.StatusCode == HttpStatusCode.NoContent, await response.Content.ReadAsStringAsync());
    }

    private static async Task<int> Id(Task<HttpResponseMessage> action, string name)
    {
        using var response = await action;
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty(name).GetInt32();
    }

    private Task<int> Submit(int equipmentId = 1, string description = "Private fault text") =>
        Id(Write(technician, "requests", new { submissionId = Guid.NewGuid(), equipmentId, description }), "requestId");

    private Task Approve(int request, int version = 1, int cycle = 1) =>
        Ok(Write(supervisor, $"requests/{request}/approve", new { expectedVersion = version, expectedCycle = cycle }));

    private Task Reject(int request, int version = 1, int cycle = 1) =>
        Ok(Write(supervisor, $"requests/{request}/reject", new { expectedVersion = version, expectedCycle = cycle, reason = "Duplicate" }));

    private Task Reopen(int request, int version = 2, int cycle = 1) => Ok(Write(supervisor, $"requests/{request}/reopen",
        new { expectedVersion = version, expectedCycle = cycle, reason = "It returned", confirmed = true }));

    private async Task<int> CorrectiveOrder(int equipmentId = 1)
    {
        var request = await Submit(equipmentId);
        await Approve(request);
        return await Id(Write(supervisor, $"requests/{request}/work-order",
            new { expectedVersion = 2, expectedCycle = 1, technicianId = Technician, priority = "High" }), "workOrderId");
    }

    private Task<int> AddSchedule(int equipmentId, string task, int dueInDays) => Id(Write(supervisor, "schedules",
        new { equipmentId, task, intervalDays = 30, nextDueDate = Today.AddDays(dueInDays) }), "scheduleId");

    private async Task<int> PreventiveOrder(int equipmentId = 1)
    {
        var schedule = await AddSchedule(equipmentId, "Grease bearings", 5);
        return await Id(Write(supervisor, $"schedules/{schedule}/work-order", new
        {
            expectedVersion = 1, expectedDueDate = Today.AddDays(5), technicianId = Technician, priority = "Low"
        }), "workOrderId");
    }

    private Task<HttpResponseMessage> TryComplete(int order, string details, decimal cost, DateTime? from, DateTime? to,
        object[]? parts = null) =>
        Write(technician, $"work-orders/{order}/complete", new
        {
            expectedVersion = 2, maintenanceDescription = details, otherCost = cost, downtimeStart = from, downtimeEnd = to, parts
        });

    // The work always takes 4 minutes, so a downtime taken from the work duration would show.
    // Each test stays within the 30-minute session.
    private async Task Finish(int order, double? downtimeMinutes = null, decimal cost = 0, string details = "Done",
        object[]? parts = null)
    {
        await Ok(Write(technician, $"work-orders/{order}/start", new { expectedVersion = 1 }));
        Wait(4);
        var end = clock.Now.UtcDateTime.AddMinutes(-1);
        DateTime? start = downtimeMinutes is { } minutes ? end.AddMinutes(-minutes) : null;
        await Ok(TryComplete(order, details, cost, start, start is null ? null : end, parts));
    }

    private static async Task<PageResult<MaintenanceSummary>> History(HttpClient client, int equipmentId = 1, string query = "") =>
        (await client.GetFromJsonAsync<PageResult<MaintenanceSummary>>($"/api/equipment/{equipmentId}/history{query}"))!;

    private static async Task<OperationalReport> Report(HttpClient client) =>
        (await client.GetFromJsonAsync<OperationalReport>("/api/reports"))!;

    private static async Task<DashboardSummary> Dashboard(HttpClient client) =>
        (await client.GetFromJsonAsync<DashboardSummary>("/api/dashboard"))!;

    [Fact]
    public async Task HistoryShowsCompletedWorkFromBothSourcesNewestFirst()
    {
        await Seed();
        Assert.Empty((await History(supervisor)).Items);

        var corrective = await CorrectiveOrder();
        // Open work is not history.
        Assert.Empty((await History(supervisor)).Items);
        await Finish(corrective, downtimeMinutes: 90, cost: 12.5m, details: "Replaced seal");
        var firstCompleted = clock.Now.UtcDateTime;
        Wait(5);
        var preventive = await PreventiveOrder();
        await Finish(preventive, details: "Greased bearings");
        await Finish(await CorrectiveOrder(equipmentId: 2));

        var history = await History(supervisor);
        Assert.Equal(2, history.TotalCount);
        Assert.Equal(new MaintenanceSummary("Preventive", clock.Now.UtcDateTime.AddMinutes(-4), "Greased bearings", 0, preventive, "Staff", 0m),
            history.Items[0]);
        Assert.Equal(new MaintenanceSummary("Corrective", firstCompleted, "Replaced seal", 5400, corrective, "Staff", 12.5m),
            history.Items[1]);

        // Review closes the order and keeps it in the history.
        await Ok(Write(supervisor, $"work-orders/{corrective}/review", new { expectedVersion = 3 }));
        Assert.Equal(2, (await History(supervisor)).TotalCount);

        var second = await History(supervisor, query: "?page=2&pageSize=1");
        Assert.Equal((2, 2, false, corrective), (second.Page, second.TotalCount, second.HasNext, second.Items.Single().WorkOrderId!.Value));
        Assert.Equal(HttpStatusCode.NotFound, (await supervisor.GetAsync("/api/equipment/99/history")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await supervisor.GetAsync("/api/equipment/1/history?page=0")).StatusCode);
    }

    [Fact]
    public async Task TechniciansReadSummariesWithoutPrivateDetails()
    {
        await Seed();
        await Finish(await CorrectiveOrder(), downtimeMinutes: 30, cost: 7, details: "Replaced seal");

        foreach (var client in new[] { technician, other })
        {
            var item = Assert.Single((await History(client)).Items);
            Assert.Equal(("Corrective", "Replaced seal", 1800d), (item.Source, item.MaintenanceDescription, item.DowntimeSeconds));
            Assert.Null(item.WorkOrderId);
            Assert.Null(item.TechnicianName);
            Assert.Null(item.TotalCost);
        }
        // The text of the request stays private for every role on this route.
        foreach (var client in new[] { other, supervisor, admin })
            Assert.DoesNotContain("Private fault text", await client.GetStringAsync("/api/equipment/1/history"));
        Assert.Equal(7m, Assert.Single((await History(admin)).Items).TotalCost);
    }

    [Fact]
    public async Task OnlyAdministratorsAndSupervisorsReadDashboardAndReports()
    {
        await Seed();
        using var guest = Client();
        foreach (var path in new[] { "/api/dashboard", "/api/reports" })
        {
            Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(path)).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await supervisor.GetAsync(path)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await technician.GetAsync(path)).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await guest.GetAsync(path)).StatusCode);
        }
        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.GetAsync("/api/equipment/1/history")).StatusCode);

        // The service refuses a caller without a live session, even without the controller.
        await using var scope = host.Services.CreateAsyncScope();
        var reporting = scope.ServiceProvider.GetRequiredService<ReportingService>();
        var forged = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "1"),
            new Claim(ClaimTypes.Role, "Administrator")], "test"));
        Assert.Null(await reporting.GetDashboardAsync(forged, default));
        Assert.Null(await reporting.GetOperationalReportAsync(forged, default));
        Assert.Null(await reporting.GetMaintenanceHistoryAsync(forged, 1, new PageQuery(), default));
    }

    [Theory]
    [InlineData("Technician", false)]
    [InlineData("Supervisor", true)]
    [InlineData("Administrator", true)]
    public async Task TheServiceChecksTheRoleItself(string role, bool allowed)
    {
        await Login(admin);
        await AddStaff(role);
        await using var scope = host.Services.CreateAsyncScope();
        var actor = await scope.ServiceProvider.GetRequiredService<AuthService>()
            .LoginAsync(StaffEmail, password, new ClaimsPrincipal(), default);
        Assert.NotNull(actor);
        var reporting = scope.ServiceProvider.GetRequiredService<ReportingService>();
        Assert.Equal(allowed, await reporting.GetDashboardAsync(actor, default) is not null);
        Assert.Equal(allowed, await reporting.GetOperationalReportAsync(actor, default) is not null);
    }

    [Fact]
    public async Task CompletedWorkIsOrderedByCompletionTime()
    {
        await Seed();
        int[] orders = [await CorrectiveOrder(), await CorrectiveOrder(), await CorrectiveOrder()];
        // No order of the numbers matches this one, in either direction.
        foreach (var index in new[] { 1, 0, 2 })
            await Finish(orders[index]);

        int[] newestFirst = [orders[2], orders[0], orders[1]];
        Assert.Equal(newestFirst, (await History(supervisor)).Items.Select(w => w.WorkOrderId!.Value));
        Assert.Equal(newestFirst, (await Dashboard(supervisor)).RecentWork.Select(w => w.WorkOrderId));
    }

    [Fact]
    public async Task TheDashboardFollowsTheLocalDayOfTheFacility()
    {
        // 22:30 UTC is 01:30 on the next day in Amman.
        clock.Zone = TimeZoneInfo.CreateCustomTimeZone("Test", TimeSpan.FromHours(3), "Test", "Test");
        clock.Now = new DateTimeOffset(2027, 3, 10, 22, 30, 0, TimeSpan.Zero);
        await Seed();
        await AddSchedule(1, "Due yesterday", -1);
        await AddSchedule(1, "Due today", 0);

        var dashboard = await Dashboard(supervisor);
        Assert.Equal(new ScheduleCounts(2, 1, 1, 0), dashboard.Schedules);
        Assert.Equal(new[] { (new DateOnly(2027, 3, 10), "Overdue"), (new DateOnly(2027, 3, 11), "Upcoming") },
            dashboard.DueSchedules.Select(s => (s.NextDueDate, s.Status)));
    }

    [Fact]
    public async Task ReportsStartEmpty()
    {
        await Seed();
        var report = await Report(admin);
        Assert.Equal(new DurationSummary(0, null, null), report.FirstResponse);
        Assert.Equal(new DurationSummary(0, null, null), report.ReviewCycles);
        Assert.Equal(new SourceTotals(0, 0, 0, 0, 0), report.Corrective);
        Assert.Equal(new SourceTotals(0, 0, 0, 0, 0), report.Preventive);
        Assert.Equal(0, report.UnansweredRequests);
        Assert.Empty(report.MostDowntime);
    }

    [Fact]
    public async Task FirstResponseSurvivesReopeningAndEachCycleHasItsOwnTime()
    {
        await Seed();
        var request = await Submit();
        Wait(2);
        await Reject(request);
        Wait(12);
        await Reopen(request);
        Wait(4);

        // The open second cycle has no duration yet.
        var report = await Report(supervisor);
        Assert.Equal(new DurationSummary(1, 120, 120), report.FirstResponse);
        Assert.Equal(new DurationSummary(1, 120, 120), report.ReviewCycles);
        Assert.Equal(1, report.UnansweredRequests);

        Wait(2);
        await Approve(request, version: 3, cycle: 2);
        report = await Report(supervisor);
        Assert.Equal(new DurationSummary(1, 120, 120), report.FirstResponse);
        Assert.Equal(new DurationSummary(2, 240, 360), report.ReviewCycles);
        Assert.Equal(0, report.UnansweredRequests);
    }

    [Fact]
    public async Task DowntimeAndCostsAreSeparateForEachSource()
    {
        await Seed();
        await Finish(await CorrectiveOrder(), downtimeMinutes: 90, cost: 10.125m);
        await Finish(await CorrectiveOrder(equipmentId: 2), downtimeMinutes: 30, cost: 1);
        await Finish(await CorrectiveOrder());
        await Finish(await PreventiveOrder(), downtimeMinutes: 15, cost: 2.5m);
        // Equal endpoints are a recorded shutdown of zero length.
        await Finish(await PreventiveOrder(equipmentId: 2), downtimeMinutes: 0, cost: 0.001m);

        var report = await Report(admin);
        Assert.Equal(new SourceTotals(3, 2, 7200, 0, 11.125m), report.Corrective);
        Assert.Equal(new SourceTotals(2, 2, 900, 0, 2.501m), report.Preventive);
        Assert.Equal(new[]
        {
            new EquipmentDowntime(1, "EQP-000001", "Pump", 5400, 900),
            new EquipmentDowntime(2, "EQP-000002", "Boiler", 1800, 0)
        }, report.MostDowntime);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ARefusedDowntimeNeverReachesTheReport(bool corrective)
    {
        await Seed();
        var order = corrective ? await CorrectiveOrder() : await PreventiveOrder();
        await Ok(Write(technician, $"work-orders/{order}/start", new { expectedVersion = 1 }));
        Wait(5);
        var now = clock.Now.UtcDateTime;
        foreach (var (from, to) in new (DateTime?, DateTime?)[] { (now.AddHours(-1), null), (null, now), (now, now.AddHours(-1)) })
        {
            using var response = await TryComplete(order, "Done", 5, from, to);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
        var report = await Report(supervisor);
        Assert.Equal((0, 0), (report.Corrective.CompletedOrders, report.Preventive.CompletedOrders));
        Assert.Empty((await History(supervisor)).Items);
    }

    [Fact]
    public async Task PartsKeepTheirPriceAtUse()
    {
        await Seed();
        var part = await Id(Write(admin, "spare-parts",
            new { name = "Bearing", description = "Pump bearing", unitPrice = 2.125m, stockQuantity = 5 }), "sparePartId");
        await Finish(await CorrectiveOrder(), cost: 1, parts: [new { sparePartId = part, quantity = 2, expectedVersion = 1 }]);
        await Ok(Write(admin, $"spare-parts/{part}", new
        {
            expectedVersion = 2, name = "Bearing", description = "Pump bearing", unitPrice = 9.5m, stockQuantity = 3
        }, HttpMethod.Put));

        var corrective = (await Report(supervisor)).Corrective;
        Assert.Equal((4.25m, 1m, 5.25m), (corrective.PartsCost, corrective.OtherCost, corrective.TotalCost));
        Assert.Equal(5.25m, Assert.Single((await History(supervisor)).Items).TotalCost);
    }

    [Fact]
    public async Task TheDashboardShowsWhatNeedsAttention()
    {
        await Seed();
        var first = await Submit();
        Wait(5);
        var second = await Submit(equipmentId: 2);
        var secondSubmitted = clock.Now.UtcDateTime;
        Wait(5);
        // Reopening starts a new wait, so the later request now waits longest.
        await Reject(first);
        await Reopen(first);
        var firstReopened = clock.Now.UtcDateTime;
        await AddSchedule(1, "Later", 20);
        var due = await AddSchedule(2, "Due today", 0);
        var overdue = await AddSchedule(1, "Overdue", -3);
        var order = await CorrectiveOrder();
        await Finish(order);

        var dashboard = await Dashboard(admin);
        Assert.Equal(new EquipmentCounts(2, 2, 0, 0), dashboard.Equipment);
        Assert.Equal(new RequestCounts(3, 2, 1, 0), dashboard.Requests);
        Assert.Equal(new WorkOrderCounts(1, 0, 0, 1, 0), dashboard.WorkOrders);
        Assert.Equal(new ScheduleCounts(3, 1, 2, 0), dashboard.Schedules);
        Assert.Equal(new[]
        {
            new PendingRequest(second, "EQP-000002", "Boiler", secondSubmitted),
            new PendingRequest(first, "EQP-000001", "Pump", firstReopened)
        }, dashboard.PendingRequests);
        Assert.Equal(new[] { (overdue, "Overdue"), (due, "Upcoming") },
            dashboard.DueSchedules.Take(2).Select(s => (s.ScheduleId, s.Status)));
        Assert.Equal(new RecentWork(order, "EQP-000001", "Pump", "Corrective", clock.Now.UtcDateTime), Assert.Single(dashboard.RecentWork));
        // Request text needs its own access rule, so the dashboard leaves it out.
        Assert.DoesNotContain("Private fault text", await admin.GetStringAsync("/api/dashboard"));
    }

    [Fact]
    public async Task TheDashboardShowsTheNewestSensorAlerts()
    {
        await Seed();
        Assert.Empty((await Dashboard(admin)).RecentAlerts);
        var start = clock.Now.UtcDateTime;
        await using (var scope = host.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MmsDbContext>();
            var pump = Sensor.Register(1, "Temperature", "°C", 80);
            var boiler = Sensor.Register(2, "Pressure", "bar", 10);
            db.Sensors.AddRange(pump, boiler);
            await db.SaveChangesAsync();
            for (var minute = 0; minute < 6; minute++)
            {
                db.SensorReadings.Add(pump.RecordReading(81 + minute, start.AddMinutes(minute)));
                await db.SaveChangesAsync();
            }
            // The clock moved back before the newest alert. The last reading is on the threshold, so it has no alert.
            db.SensorReadings.Add(boiler.RecordReading(11, start.AddMinutes(-1)));
            await db.SaveChangesAsync();
            db.SensorReadings.Add(boiler.RecordReading(10, start.AddMinutes(7)));
            await db.SaveChangesAsync();
        }

        foreach (var client in new[] { admin, supervisor })
        {
            var alerts = (await Dashboard(client)).RecentAlerts;
            Assert.Equal([7, 6, 5, 4, 3], alerts.Select(a => a.AlertId));
            Assert.Equal(new RecentAlert(7, "EQP-000002", "Boiler", "Pressure 11 bar exceeded the threshold of 10 bar.", start.AddMinutes(-1)), alerts[0]);
            Assert.Equal(new RecentAlert(6, "EQP-000001", "Pump", "Temperature 86 °C exceeded the threshold of 80 °C.", start.AddMinutes(5)), alerts[1]);
        }
    }

    [Fact]
    public async Task DashboardListsStayShort()
    {
        await Seed();
        for (var index = 0; index < 7; index++)
        {
            await Submit();
            await AddSchedule(1, "Task " + index, index);
        }
        var dashboard = await Dashboard(supervisor);
        Assert.Equal((7, 5, 7, 5), (dashboard.Requests.Pending, dashboard.PendingRequests.Count, dashboard.Schedules.Total,
            dashboard.DueSchedules.Count));
    }
}
