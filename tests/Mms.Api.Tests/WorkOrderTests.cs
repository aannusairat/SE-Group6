using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Mms.Api.Data;
using Mms.Api.Domain;
using Mms.Api.Dtos;
using Mms.Api.Services;
using Xunit;

namespace Mms.Api.Tests;

public sealed class WorkOrderTests : MmsApiTest
{
    private const int Technician = 2;
    private const int Other = 4;
    private const string OtherEmail = "other@example.invalid";
    private const string Stale = "urn:mms:stale-version";
    private const string WrongStatus = "urn:mms:order-status";
    private const string Unavailable = "urn:mms:technician-unavailable";
    private HttpClient technician = null!;
    private HttpClient supervisor = null!;
    private HttpClient other = null!;

    // Request 1 is approved at version 2 in cycle 1.
    private async Task Seed(bool withOrder = true)
    {
        await Login(admin);
        technician = await Staff(StaffEmail, "Technician");
        supervisor = await Staff("supervisor@example.invalid", "Supervisor");
        other = await Staff(OtherEmail, "Technician");
        await Write(admin, "equipment", new { name = "Pump", status = "Operational", category = "Pumps", location = "Amman" });
        await AddApprovedRequest(1, "Leak");
        if (withOrder)
            Assert.Equal(1, await Created(Create()));
    }

    private async Task AddApprovedRequest(int id, string description)
    {
        await Write(technician, "requests", new { submissionId = Guid.NewGuid(), equipmentId = 1, description });
        await Ok(Write(supervisor, $"requests/{id}/approve", new { expectedVersion = 1, expectedCycle = 1 }));
    }

    private Task<HttpResponseMessage> Create(int technicianId = Technician, string priority = "High", int request = 1,
        int version = 2, int cycle = 1, HttpClient? client = null) =>
        Write(client ?? supervisor, $"requests/{request}/work-order",
            new { expectedVersion = version, expectedCycle = cycle, technicianId, priority });

    private Task<HttpResponseMessage> Reopen(HttpClient? client = null) => Write(client ?? supervisor, "requests/1/reopen",
        new { expectedVersion = 2, expectedCycle = 1, reason = "Wrong asset", confirmed = true });

    private Task<HttpResponseMessage> Start(int version = 1, HttpClient? client = null) =>
        Write(client ?? technician, "work-orders/1/start", new { expectedVersion = version });

    private Task<HttpResponseMessage> Complete(int version = 2, HttpClient? client = null, string details = "Replaced seal",
        decimal cost = 12.5m, DateTime? from = null, DateTime? to = null, object[]? parts = null) =>
        Write(client ?? technician, "work-orders/1/complete", new { expectedVersion = version, maintenanceDescription = details,
            otherCost = cost, downtimeStart = from, downtimeEnd = to, parts });

    private Task<HttpResponseMessage> Review(int version = 3, HttpClient? client = null) =>
        Write(client ?? supervisor, "work-orders/1/review", new { expectedVersion = version });

    private Task<HttpResponseMessage> Reassign(int version = 1, int technicianId = Other, HttpClient? client = null,
        string reason = "On leave", bool confirmed = true) =>
        Write(client ?? supervisor, "work-orders/1/reassign", new { expectedVersion = version, technicianId, reason, confirmed });

    private static async Task Ok(Task<HttpResponseMessage> action)
    {
        using var response = await action;
        Assert.True(response.StatusCode == HttpStatusCode.NoContent, await response.Content.ReadAsStringAsync());
    }

    private static async Task<int> Created(Task<HttpResponseMessage> action)
    {
        using var response = await action;
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("workOrderId").GetInt32();
    }

    private static async Task Refused(Task<HttpResponseMessage> action, HttpStatusCode status, string type = "")
    {
        using var response = await action;
        Assert.Equal(status, response.StatusCode);
        Assert.Contains(type, await response.Content.ReadAsStringAsync());
    }

    private static Task Conflict(Task<HttpResponseMessage> action, string type) => Refused(action, HttpStatusCode.Conflict, type);

    private static async Task<WorkOrderResponse> Order(HttpClient client) =>
        (await client.GetFromJsonAsync<WorkOrderResponse>("/api/work-orders/1"))!;

    private static async Task<PageResult<WorkOrderSummary>> Orders(HttpClient client, string query = "") =>
        (await client.GetFromJsonAsync<PageResult<WorkOrderSummary>>("/api/work-orders" + query))!;

    private async Task<T> Read<T>(Func<MmsDbContext, Task<T>> query)
    {
        await using var scope = host.Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<MmsDbContext>());
    }

    private Task<HttpResponseMessage> Deactivate(int userId = Technician) =>
        Write(admin, $"users/{userId}/deactivate", new { expectedVersion = 1 });

    [Fact]
    public async Task AnApprovedRequestIsCompletedAndReviewed()
    {
        await Seed(withOrder: false);
        var created = clock.Now.UtcDateTime;
        Assert.Equal(1, await Created(Create()));
        var order = await Order(technician);
        Assert.Equal((1, "High", "Assigned", Technician, "Leak", created, 1),
            (order.RequestId, order.Priority, order.Status, order.AssignedTo, order.Description, order.CreatedAt, order.Version));
        Assert.Equal((null, null, null, null, null, null),
            (order.StartedAt, order.CompletedAt, order.ReviewedAt, order.MaintenanceDescription, order.OtherCost, order.DowntimeSeconds));

        clock.Now += TimeSpan.FromMinutes(5);
        await Ok(Start());
        var started = clock.Now.UtcDateTime;
        clock.Now += TimeSpan.FromMinutes(10);
        await Ok(Complete(details: "  Replaced seal  ", from: started.AddHours(-2), to: started.AddMinutes(10)));
        var completed = clock.Now.UtcDateTime;
        order = await Order(supervisor);
        Assert.Equal(("Completed", started, completed, "Replaced seal", 12.5m, 7800d, 3), (order.Status, order.StartedAt,
            order.CompletedAt, order.MaintenanceDescription, order.OtherCost, order.DowntimeSeconds, order.Version));
        Assert.Equal(DateTimeKind.Utc, order.DowntimeStart!.Value.Kind);

        clock.Now += TimeSpan.FromMinutes(5);
        await Ok(Review());
        order = await Order(technician);
        Assert.Equal(("Reviewed", clock.Now.UtcDateTime, "Staff", 4),
            (order.Status, order.ReviewedAt, order.ReviewedByName, order.Version));
        // Orders keep their own actors and times. The equipment and the request are unchanged.
        Assert.Equal("Operational", order.EquipmentStatus);
        Assert.Equal(0, await Read(db => db.ActivityLogs.CountAsync(a => a.WorkOrderId != null)));
        var request = (await supervisor.GetFromJsonAsync<RequestResponse>("/api/requests/1"))!;
        Assert.Equal(("Approved", 2, 1), (request.Status, request.Version, request.WorkOrderId));
    }

    [Fact]
    public async Task WorkWithoutAShutdownHasZeroDowntime()
    {
        await Seed();
        await Ok(Start());
        clock.Now += TimeSpan.FromMinutes(20);
        await Ok(Complete(cost: 0));
        var order = await Order(technician);
        Assert.Equal((null, null, 0d, 0m), (order.DowntimeStart, order.DowntimeEnd, order.DowntimeSeconds, order.OtherCost));
        Assert.Equal(1, await Read(db => db.MaintenanceRecords.CountAsync()));
    }

    [Fact]
    public async Task PartsArePrivateToWorkingTechniciansAndCompletionDeductsStockAtHistoricalPrice()
    {
        await Seed();
        using var created = await Write(admin, "spare-parts", new
        {
            name = "Bearing", description = "Pump bearing", unitPrice = 2.125m, stockQuantity = 5
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var partId = (await created.Content.ReadFromJsonAsync<SparePartResponse>())!.SparePartId;
        var supervisorInventory = (await supervisor.GetFromJsonAsync<PageResult<SparePartResponse>>("/api/spare-parts"))!;
        Assert.Equal(2.125m, Assert.Single(supervisorInventory.Items).UnitPrice);
        Assert.Equal(HttpStatusCode.Forbidden, (await technician.GetAsync("/api/spare-parts")).StatusCode);

        await Ok(Start());
        Assert.Equal(HttpStatusCode.Forbidden, (await other.GetAsync("/api/spare-parts")).StatusCode);
        var options = (await technician.GetFromJsonAsync<PageResult<SparePartResponse>>("/api/spare-parts"))!.Items;
        Assert.Equal(("Bearing", 5, null), (Assert.Single(options).Name, options[0].StockQuantity, options[0].UnitPrice));

        await Refused(Complete(version: 2, parts: [new { sparePartId = partId, quantity = 1, expectedVersion = 1 },
            new { sparePartId = partId, quantity = 1, expectedVersion = 1 }]), HttpStatusCode.BadRequest, "urn:mms:part-quantity");
        foreach (var quantity in new object?[] { null, "", "2-", "2", 1.5m, 0, -2 })
            await Refused(Complete(version: 2, parts: [new { sparePartId = partId, quantity, expectedVersion = 1 }]), HttpStatusCode.BadRequest);
        // A client cannot set the price of a part, or send any other unknown field.
        await Refused(Complete(version: 2, parts: [new { sparePartId = partId, quantity = 1, expectedVersion = 1, unitPrice = 0m }]),
            HttpStatusCode.BadRequest);
        await Conflict(Complete(version: 2, parts: [new { sparePartId = partId, quantity = 6, expectedVersion = 1 }]), "urn:mms:insufficient-stock");
        Assert.Equal((5, 0, 0), await Read(async db =>
        {
            var part = await db.SpareParts.SingleAsync();
            return (part.StockQuantity, await db.WorkOrderSpareParts.CountAsync(), await db.MaintenanceRecords.CountAsync());
        }));

        using var stockEdit = await Write(admin, "spare-parts/" + partId, new
        {
            expectedVersion = 1, name = "Bearing", description = "Pump bearing", unitPrice = 2.125m, stockQuantity = 6
        }, HttpMethod.Put);
        Assert.Equal(HttpStatusCode.NoContent, stockEdit.StatusCode);
        await Conflict(Complete(version: 2, parts: [new { sparePartId = partId, quantity = 2, expectedVersion = 1 }]),
            "urn:mms:stale-part-version");
        Assert.Equal((6, 0, 0), await Read(async db =>
        {
            var part = await db.SpareParts.SingleAsync();
            return (part.StockQuantity, await db.WorkOrderSpareParts.CountAsync(), await db.MaintenanceRecords.CountAsync());
        }));

        await Ok(Complete(version: 2, cost: 1m, parts: [new { sparePartId = partId, quantity = 2, expectedVersion = 2 }]));
        Assert.Equal((4, 2, 2.125m), await Read(async db =>
        {
            var part = await db.SpareParts.SingleAsync();
            var usage = await db.WorkOrderSpareParts.SingleAsync();
            return (part.StockQuantity, usage.Quantity, usage.UnitPrice);
        }));
        var saved = await Order(technician);
        Assert.Equal(("Bearing", 2, null), (Assert.Single(saved.UsedParts).Name, saved.UsedParts[0].Quantity, saved.UsedParts[0].UnitPrice));
        Assert.Null(saved.TotalCost);

        using var update = await Write(admin, "spare-parts/" + partId, new
        {
            expectedVersion = 3, name = "Bearing", description = "Pump bearing", unitPrice = 3.5m, stockQuantity = 4
        }, HttpMethod.Put);
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);
        var priced = await Order(supervisor);
        Assert.Equal((2.125m, 4.25m, 5.25m),
            (Assert.Single(priced.UsedParts).UnitPrice, priced.PartsCost, priced.TotalCost));
    }

    [Theory]
    [InlineData(AdminEmail, true)]
    [InlineData("supervisor@example.invalid", true)]
    [InlineData(StaffEmail, false)]
    public async Task TheServiceKeepsSinglePartsAndTheirPriceFromTechnicians(string email, bool allowed)
    {
        await Seed();
        using var created = await Write(admin, "spare-parts", new { name = "Belt", unitPrice = 4m, stockQuantity = 1 });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        // With work in progress the technician may list parts, but not their prices.
        await Ok(Start());
        await using var scope = host.Services.CreateAsyncScope();
        var actor = await scope.ServiceProvider.GetRequiredService<AuthService>()
            .LoginAsync(email, password, new ClaimsPrincipal(), default);
        var service = scope.ServiceProvider.GetRequiredService<AdministrationService>();
        var part = await service.GetSparePartAsync(actor!, 1, default);
        Assert.Equal(allowed ? 4m : null, part?.UnitPrice);
        Assert.Equal(allowed, part is not null);
    }

    [Fact]
    public async Task ANullPartIsRefusedWithoutAChange()
    {
        await Seed();
        using var created = await Write(admin, "spare-parts", new { name = "Seal", unitPrice = 1m, stockQuantity = 5 });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        await Ok(Start());
        var valid = new { sparePartId = 1, quantity = 2, expectedVersion = 1 };
        foreach (var parts in new object[][] { [null!], [valid, null!], [null!, valid] })
            await Refused(Complete(version: 2, parts: parts), HttpStatusCode.BadRequest, "urn:mms:part-quantity");
        Assert.Equal((5, 1, 0, 0), await Read(async db =>
        {
            var part = await db.SpareParts.SingleAsync();
            return (part.StockQuantity, part.Version, await db.WorkOrderSpareParts.CountAsync(), await db.MaintenanceRecords.CountAsync());
        }));
        var order = await Order(technician);
        Assert.Equal(("InProgress", 2, null), (order.Status, order.Version, order.CompletedAt));

        // The same order can still be completed with valid parts.
        await Ok(Complete(version: 2, parts: [valid]));
        Assert.Equal(3, await Read(db => db.SpareParts.Select(p => p.StockQuantity).SingleAsync()));
    }

    [Fact]
    public async Task InventoryUpdatesRejectStaleVersionsAndInvalidStockOrPrices()
    {
        await Seed();
        using var created = await Write(admin, "spare-parts", new { name = "Filter", unitPrice = 0m, stockQuantity = 2 });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var item = (await created.Content.ReadFromJsonAsync<SparePartResponse>())!;
        using var changed = await Write(admin, $"spare-parts/{item.SparePartId}", new
        {
            expectedVersion = item.Version, name = "Filter", unitPrice = 1.125m, stockQuantity = 4
        }, HttpMethod.Put);
        Assert.Equal(HttpStatusCode.NoContent, changed.StatusCode);
        await Refused(Write(admin, $"spare-parts/{item.SparePartId}", new
        {
            expectedVersion = item.Version, name = "Filter", unitPrice = 1m, stockQuantity = 3
        }, HttpMethod.Put), HttpStatusCode.Conflict, "urn:mms:stale-version");
        await Refused(Write(admin, "spare-parts", new { name = "Bad stock", unitPrice = 1m, stockQuantity = -1 }), HttpStatusCode.BadRequest);
        await Refused(Write(admin, "spare-parts", new { name = "Bad price", unitPrice = 1.0001m, stockQuantity = 1 }), HttpStatusCode.BadRequest);
        Assert.Equal((1.125m, 4, 2), await Read(async db =>
        {
            var part = await db.SpareParts.SingleAsync();
            return (part.UnitPrice, part.StockQuantity, part.Version);
        }));
    }

    [Fact]
    public async Task CompetingCompletionsCannotDeductTheSameStockTwice()
    {
        await Seed();
        using var created = await Write(admin, "spare-parts", new { name = "Fuse", unitPrice = 0.5m, stockQuantity = 1 });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var partId = (await created.Content.ReadFromJsonAsync<SparePartResponse>())!.SparePartId;
        await Write(other, "requests", new { submissionId = Guid.NewGuid(), equipmentId = 1, description = "Fuse replacement" });
        await Ok(Write(supervisor, "requests/2/approve", new { expectedVersion = 1, expectedCycle = 1 }));
        using var secondCreated = await Write(supervisor, "requests/2/work-order", new
        {
            expectedVersion = 2, expectedCycle = 1, technicianId = Other, priority = "Low"
        });
        Assert.Equal(HttpStatusCode.OK, secondCreated.StatusCode);

        await Ok(Start());
        await Ok(Write(other, "work-orders/2/start", new { expectedVersion = 1 }));
        var attempts = await Task.WhenAll(
            Complete(version: 2, cost: 0, parts: [new { sparePartId = partId, quantity = 1, expectedVersion = 1 }]),
            Write(other, "work-orders/2/complete", new
            {
                expectedVersion = 2, maintenanceDescription = "Replaced fuse", otherCost = 0m,
                parts = new[] { new { sparePartId = partId, quantity = 1, expectedVersion = 1 } }
            }));
        Assert.Single(attempts, result => result.StatusCode == HttpStatusCode.NoContent);
        Assert.Single(attempts, result => result.StatusCode == HttpStatusCode.Conflict);
        foreach (var response in attempts)
            response.Dispose();
        Assert.Equal((0, 1, 1), await Read(async db =>
        {
            var part = await db.SpareParts.SingleAsync();
            return (part.StockQuantity, await db.WorkOrderSpareParts.CountAsync(), await db.MaintenanceRecords.CountAsync());
        }));
    }

    [Fact]
    public async Task OnlyApprovedRequestsWithoutAnOrderAndActiveTechniciansAreAccepted()
    {
        await Seed(withOrder: false);
        await Write(technician, "requests", new { submissionId = Guid.NewGuid(), equipmentId = 1, description = "Noise" });
        await Conflict(Create(request: 2, version: 1), "urn:mms:request-not-approved");
        await Ok(Write(supervisor, "requests/2/reject", new { expectedVersion = 1, expectedCycle = 1, reason = "Duplicate" }));
        await Conflict(Create(request: 2), "urn:mms:request-not-approved");
        await Conflict(Create(version: 1), Stale);
        await Conflict(Create(cycle: 2), Stale);
        await Refused(Create(request: 9), HttpStatusCode.NotFound);

        await Ok(Deactivate(Other));
        foreach (var id in new[] { 1, 3, Other, 99 })
            await Conflict(Create(id), Unavailable);
        Assert.Equal(0, await Read(db => db.WorkOrders.CountAsync()));

        await Created(Create());
        await Conflict(Create(), "urn:mms:order-exists");
        Assert.Equal(1, await Read(db => db.WorkOrders.CountAsync()));
    }

    [Fact]
    public async Task RolesAndAssignmentsLimitEveryRoute()
    {
        await Seed();
        using var anonymous = Client();
        string[] reads = ["work-orders", "work-orders/summary", "work-orders/technicians", "work-orders/1"];
        foreach (var path in reads)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/" + path)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await admin.GetAsync("/api/" + path)).StatusCode);
        }
        Assert.Equal(HttpStatusCode.Forbidden, (await technician.GetAsync("/api/work-orders/technicians")).StatusCode);
        foreach (var client in new[] { admin, technician })
        {
            await Refused(Create(client: client), HttpStatusCode.Forbidden);
            await Refused(Review(client: client), HttpStatusCode.Forbidden);
            await Refused(Reassign(client: client), HttpStatusCode.Forbidden);
        }
        foreach (var client in new[] { admin, supervisor })
        {
            await Refused(Start(client: client), HttpStatusCode.Forbidden);
            await Refused(Complete(client: client), HttpStatusCode.Forbidden);
        }

        // Another technician cannot tell the order from a missing one.
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync("/api/work-orders/1")).StatusCode);
        await Refused(Start(client: other), HttpStatusCode.NotFound);
        await Refused(Complete(client: other), HttpStatusCode.NotFound);
        Assert.Equal((0, 1, 1), ((await Orders(other)).TotalCount, (await Orders(technician)).TotalCount, (await Orders(supervisor)).TotalCount));
        Assert.Equal(new WorkOrderCounts(0, 0, 0, 0, 0), await other.GetFromJsonAsync<WorkOrderCounts>("/api/work-orders/summary"));

        // A technician sees the order of the request only through the assignment.
        Assert.Null((await technician.GetFromJsonAsync<RequestResponse>("/api/requests/1"))!.WorkOrderId);
        Assert.Null(Assert.Single((await technician.GetFromJsonAsync<PageResult<RequestSummary>>("/api/requests"))!.Items).WorkOrderId);
        Assert.Equal(1, Assert.Single((await supervisor.GetFromJsonAsync<PageResult<RequestSummary>>("/api/requests"))!.Items).WorkOrderId);

        foreach (var action in new[] { "start", "complete", "review", "reassign" })
            Assert.Equal(HttpStatusCode.BadRequest, (await (action is "start" or "complete" ? technician : supervisor)
                .PostAsJsonAsync($"/api/work-orders/1/{action}", new { expectedVersion = 1 })).StatusCode);
        Assert.Equal("Assigned", (await Order(supervisor)).Status);
    }

    [Fact]
    public async Task ServicesCheckRolesWithoutTheController()
    {
        await Seed();
        await using var scope = host.Services.CreateAsyncScope();
        var auth = scope.ServiceProvider.GetRequiredService<AuthService>();
        var orders = scope.ServiceProvider.GetRequiredService<WorkOrderService>();
        var requests = scope.ServiceProvider.GetRequiredService<MaintenanceService>();
        var actors = new List<ClaimsPrincipal>();
        foreach (var email in new[] { AdminEmail, StaffEmail, "supervisor@example.invalid" })
            actors.Add((await auth.LoginAsync(email, password, new ClaimsPrincipal(), default))!);
        Assert.Empty((await orders.ListAsync(actors[0], new WorkOrderQuery(), default))!.Items);
        Assert.Null(await orders.GetAsync(actors[0], 1, default));
        var work = new CompleteRequest { ExpectedVersion = 1, MaintenanceDescription = "Done", OtherCost = 0 };
        foreach (var actor in new[] { actors[0], actors[2], new ClaimsPrincipal() })
        {
            Assert.Equal(WorkOrderResult.Unauthorized, await orders.StartAsync(actor, 1, 1, default));
            Assert.Equal(WorkOrderResult.Unauthorized, await orders.CompleteAsync(actor, 1, work, default));
        }
        foreach (var actor in new[] { actors[0], actors[1], new ClaimsPrincipal() })
        {
            Assert.Null(await orders.ListActiveTechniciansAsync(actor, default));
            Assert.Equal(WorkOrderResult.Unauthorized, await orders.ReviewAsync(actor, 1, 1, default));
            Assert.Equal(WorkOrderResult.Unauthorized, await orders.ReassignAsync(actor, 1, 1, Other, "Why", default));
            Assert.Equal(RequestResult.Unauthorized,
                (await requests.CreateCorrectiveOrderAsync(actor, 1, 2, 1, Technician, Priority.Low, default)).Result);
        }
    }

    [Fact]
    public async Task EachTransitionRequiresItsStatusAndVersion()
    {
        await Seed();
        await Conflict(Complete(1), WrongStatus);
        await Conflict(Review(1), WrongStatus);
        await Conflict(Start(2), Stale);
        await Ok(Start());
        await Conflict(Start(), Stale);
        await Conflict(Start(2), WrongStatus);
        await Conflict(Review(2), WrongStatus);
        await Ok(Complete());
        await Conflict(Complete(3), WrongStatus);
        await Conflict(Reassign(3), WrongStatus);
        await Ok(Review());
        foreach (var action in new[] { Start(4), Complete(4), Review(4), Reassign(4) })
            await Conflict(action, WrongStatus);
        Assert.Equal(("Reviewed", 4), ((await Order(supervisor)).Status, (await Order(supervisor)).Version));
    }

    [Fact]
    public async Task InvalidInputIsRefusedWithoutAChange()
    {
        await Seed();
        await Ok(Start());
        clock.Now += TimeSpan.FromMinutes(12);
        var now = clock.Now.UtcDateTime;
        foreach (var details in new[] { "", " \t\n", "\u200B", "Bad\0", new string('x', 2001) })
            await Refused(Complete(details: details), HttpStatusCode.BadRequest);
        foreach (var cost in new[] { -0.001m, 0.0001m, 1_000_000_000m })
            await Refused(Complete(cost: cost), HttpStatusCode.BadRequest);
        var local = DateTime.SpecifyKind(now.AddMinutes(-10), DateTimeKind.Unspecified);
        foreach (var (from, to) in new (DateTime?, DateTime?)[] { (now.AddMinutes(-5), null), (null, now.AddMinutes(-5)),
            (now.AddMinutes(-5), now.AddMinutes(-6)), (now.AddMinutes(-5), now.AddSeconds(1)), (local, now), (local, local) })
            await Refused(Complete(from: from, to: to), HttpStatusCode.BadRequest, "urn:mms:downtime");
        foreach (var body in new object[] {
            new { expectedVersion = 2, maintenanceDescription = "Done" },
            new { expectedVersion = 2, otherCost = 1 },
            new { expectedVersion = 2, maintenanceDescription = "Done", otherCost = "1" },
            new { expectedVersion = 2, maintenanceDescription = "Done", otherCost = 1, status = "Reviewed" },
            new { expectedVersion = 2, maintenanceDescription = "Done", otherCost = 1, completedAt = now } })
            await Refused(Write(technician, "work-orders/1/complete", body), HttpStatusCode.BadRequest);
        foreach (var reason in new[] { "", " \t\n", "\u200B", new string('x', 2001) })
            await Refused(Reassign(2, reason: reason), HttpStatusCode.BadRequest);
        await Refused(Reassign(2, confirmed: false), HttpStatusCode.BadRequest);
        await Refused(Reassign(2, 0), HttpStatusCode.BadRequest);
        await Refused(Write(supervisor, "work-orders/1/reassign", new { expectedVersion = 2, technicianId = Other,
            reason = "Leave", confirmed = true, assignedTo = Other }), HttpStatusCode.BadRequest);

        await AddApprovedRequest(2, "Noise");
        foreach (var priority in new[] { "", "Urgent", "high", "1" })
            await Refused(Create(priority: priority, request: 2), HttpStatusCode.BadRequest);
        await Refused(Write(supervisor, "requests/2/work-order", new { expectedVersion = 2, expectedCycle = 1,
            technicianId = Technician, priority = "Low", createdBy = 1 }), HttpStatusCode.BadRequest);

        Assert.Equal(("InProgress", 2, Technician), ((await Order(supervisor)).Status, (await Order(supervisor)).Version, (await Order(supervisor)).AssignedTo));
        Assert.Equal((0, 1), (await Read(db => db.MaintenanceRecords.CountAsync()), await Read(db => db.WorkOrders.CountAsync())));
        // A shutdown may start and end at the same moment and end now.
        await Ok(Complete(from: now, to: now, cost: WorkOrder.MaximumCost));
        Assert.Equal((0d, WorkOrder.MaximumCost), ((await Order(technician)).DowntimeSeconds, (await Order(technician)).OtherCost));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ReassignmentMovesAccessAndKeepsTheWork(bool started)
    {
        await Seed();
        if (started)
            await Ok(Start());
        var before = await Order(supervisor);
        clock.Now += TimeSpan.FromMinutes(5);
        await Conflict(Reassign(before.Version, Technician), Unavailable);
        await Conflict(Reassign(before.Version, 3), Unavailable);
        await Conflict(Reassign(before.Version, 99), Unavailable);
        await Conflict(Reassign(before.Version + 1), Stale);
        await Ok(Reassign(before.Version, reason: "  On leave  "));

        var after = await Order(other);
        Assert.Equal((before.WorkOrderId, Other, before.Status, before.StartedAt, before.Version + 1),
            (after.WorkOrderId, after.AssignedTo, after.Status, after.StartedAt, after.Version));
        Assert.Equal(HttpStatusCode.NotFound, (await technician.GetAsync("/api/work-orders/1")).StatusCode);
        Assert.Empty((await Orders(technician)).Items);
        await Refused(started ? Complete(3) : Start(2), HttpStatusCode.NotFound);

        var entry = await Read(db => db.ActivityLogs.SingleAsync(a => a.EventType == ActivityType.WorkOrderReassigned));
        Assert.Equal((3, 1, Technician, Other, "On leave", clock.Now.UtcDateTime),
            (entry.ActorId, entry.WorkOrderId, entry.PreviousAssigneeId, entry.NewAssigneeId, entry.Reason, entry.OccurredAt));
        // The new assignee continues from the same status, and the work cannot precede the handoff.
        clock.Now -= TimeSpan.FromMinutes(1);
        await Conflict(started ? Complete(3, other) : Start(2, other), "urn:mms:server-clock");
        clock.Now += TimeSpan.FromMinutes(2);
        await Ok(started ? Complete(3, other) : Start(2, other));
    }

    [Fact]
    public async Task AdministratorsReadReassignmentsInTheGeneralLog()
    {
        await Seed();
        await Ok(Reassign());
        foreach (var query in new[] { "?eventType=WorkOrderReassigned", "?search=pump&eventType=WorkOrderReassigned" })
        {
            var entry = Assert.Single((await admin.GetFromJsonAsync<PageResult<ActivityResponse>>("/api/activity" + query))!.Items);
            Assert.Equal((1, "Pump", "On leave", "Staff", "Staff"),
                (entry.TargetId, entry.TargetName, entry.Reason, entry.PreviousAssigneeName, entry.NewAssigneeName));
            Assert.NotNull(entry.AssetTag);
        }
        Assert.Equal(HttpStatusCode.Forbidden, (await supervisor.GetAsync("/api/activity")).StatusCode);
    }

    [Fact]
    public async Task AFailedEventRollsBackTheReassignment()
    {
        await Seed();
        await Read(db => db.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER fail_event BEFORE INSERT ON ACTIVITY_LOG WHEN NEW.event_type = 'WorkOrderReassigned'
            BEGIN SELECT RAISE(ABORT, 'test'); END
            """));
        await Refused(Reassign(), HttpStatusCode.InternalServerError);
        Assert.Equal((Technician, 1), ((await Order(supervisor)).AssignedTo, (await Order(supervisor)).Version));
    }

    [Fact]
    public async Task ALinkedRequestCannotBeReopened()
    {
        await Seed();
        await Conflict(Reopen(), "urn:mms:order-exists");
        await Ok(Start());
        await Ok(Complete());
        await Ok(Review());
        await Conflict(Reopen(), "urn:mms:order-exists");
        var request = (await supervisor.GetFromJsonAsync<RequestResponse>("/api/requests/1"))!;
        Assert.Equal(("Approved", 2, 1), (request.Status, request.Version, request.ReviewCycle));
        Assert.Equal(0, await Read(db => db.ActivityLogs.CountAsync(a => a.EventType == ActivityType.RequestReopened)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ATechnicianWithOpenWorkKeepsTheAccountUntilItMoves(bool changeRole)
    {
        await Seed();
        Task<HttpResponseMessage> Remove() => changeRole
            ? Write(admin, "users/2", new { fullName = "Staff", email = StaffEmail, role = "Supervisor", expectedVersion = 1 }, HttpMethod.Put)
            : Deactivate();
        await Conflict(Remove(), "urn:mms:open-assignments");
        await Ok(Start());
        await Conflict(Remove(), "urn:mms:open-assignments");
        Assert.Equal(HttpStatusCode.OK, (await technician.GetAsync("/api/work-orders/1")).StatusCode);
        await Ok(Complete());
        await Ok(Remove());
        // Completed work keeps its technician and can still be reviewed.
        await Ok(Review());
        Assert.Equal(Technician, (await Order(supervisor)).AssignedTo);
    }

    [Fact]
    public async Task TechnicianChoicesHoldActiveTechniciansWithoutContactDetails()
    {
        await Seed();
        var choices = await supervisor.GetStringAsync("/api/work-orders/technicians");
        Assert.DoesNotContain("@", choices);
        Assert.Equal([Technician, Other], JsonSerializer.Deserialize<TechnicianSummary[]>(choices, JsonSerializerOptions.Web)!.Select(t => t.UserId));
        await Ok(Deactivate(Other));
        Assert.Equal(Technician, Assert.Single((await supervisor.GetFromJsonAsync<TechnicianSummary[]>("/api/work-orders/technicians"))!).UserId);
    }

    [Fact]
    public async Task ListsFilterSearchAndCountVisibleOrders()
    {
        await Seed();
        await AddApprovedRequest(2, "Noise 50%");
        await AddApprovedRequest(3, "Smell");
        await Created(Create(Other, "Low", 2));
        await Created(Create(priority: "Low", request: 3));
        await Ok(Start());

        async Task<int[]> Ids(HttpClient client, string query = "") => (await Orders(client, query)).Items.Select(o => o.WorkOrderId).ToArray();
        Assert.Equal(new[] { 3, 2, 1 }, await Ids(supervisor));
        Assert.Equal(new[] { 3, 1 }, await Ids(technician));
        Assert.Equal(new[] { 3, 2 }, await Ids(supervisor, "?priority=Low"));
        Assert.Equal(new[] { 1 }, await Ids(supervisor, "?status=InProgress"));
        Assert.Equal(new[] { 3 }, await Ids(technician, "?status=Assigned&priority=Low"));
        Assert.Equal(new[] { 2 }, await Ids(supervisor, "?search=NOISE"));
        Assert.Equal(new[] { 2 }, await Ids(supervisor, "?search=%25"));
        Assert.Empty(await Ids(technician, "?search=noise"));
        var page = await Orders(supervisor, "?pageSize=1&page=2");
        Assert.Equal((2, 3), (Assert.Single(page.Items).WorkOrderId, page.TotalCount));
        Assert.Equal(new WorkOrderCounts(3, 2, 1, 0, 0), await supervisor.GetFromJsonAsync<WorkOrderCounts>("/api/work-orders/summary"));
        Assert.Equal(new WorkOrderCounts(2, 1, 1, 0, 0), await technician.GetFromJsonAsync<WorkOrderCounts>("/api/work-orders/summary"));
        foreach (var query in new[] { "?status=Open", "?priority=low", "?pageSize=101", "?page=0" })
            Assert.Equal(HttpStatusCode.BadRequest, (await supervisor.GetAsync("/api/work-orders" + query)).StatusCode);
    }

    // Each attempt repeats a race with two outcomes and checks that exactly one side wins.
    [Fact]
    public async Task CreationAndReopeningNeverBothSucceed()
    {
        await Seed(withOrder: false);
        using var second = await Staff("second@example.invalid", "Supervisor");
        for (var id = 1; id <= 8; id++)
        {
            if (id > 1)
                await AddApprovedRequest(id, "Leak");
            var reopen = new { expectedVersion = 2, expectedCycle = 1, reason = "Wrong asset", confirmed = true };
            var results = id % 2 == 0
                ? await Task.WhenAll(Create(request: id), Write(second, $"requests/{id}/reopen", reopen))
                : (await Task.WhenAll(Write(second, $"requests/{id}/reopen", reopen), Create(request: id))).Reverse().ToArray();
            var created = results[0].StatusCode == HttpStatusCode.OK;
            Assert.Equal(created ? HttpStatusCode.Conflict : HttpStatusCode.NoContent, results[1].StatusCode);
            Assert.Equal(created, results[0].StatusCode != HttpStatusCode.Conflict);
            var request = (await supervisor.GetFromJsonAsync<RequestResponse>($"/api/requests/{id}"))!;
            Assert.Equal(created ? ("Approved", 1) : ("Pending", 2), (request.Status, request.ReviewCycle));
            Assert.Equal(created, request.WorkOrderId != null);
        }
        Assert.Equal(0, await Read(db => db.WorkOrders.CountAsync(o =>
            db.MaintenanceRequests.Any(r => r.RequestId == o.RequestId && r.Status != RequestStatus.Approved))));
    }

    [Fact]
    public async Task CompetingCreationsStoreOneOrder()
    {
        await Seed(withOrder: false);
        using var second = await Staff("second@example.invalid", "Supervisor");
        var results = await Task.WhenAll(Create(), Create(Other, client: second), Create(Other), Create(client: second));
        Assert.Single(results, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Equal(3, results.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(1, await Read(db => db.WorkOrders.CountAsync()));
    }

    [Theory]
    [InlineData("complete")]
    [InlineData("reassign")]
    [InlineData("start")]
    public async Task CompetingChangesStoreOneResult(string rival)
    {
        await Seed();
        using var second = await Staff("second@example.invalid", "Supervisor");
        var third = await Read(db => db.Users.MaxAsync(u => u.UserId)) + 1;
        using var spare = await Staff("spare@example.invalid", "Technician");
        var version = 1;
        if (rival == "complete")
        {
            await Ok(Start());
            version = 2;
        }
        var results = await Task.WhenAll(Reassign(version), rival switch
        {
            "complete" => Complete(),
            "start" => Start(),
            _ => Reassign(version, third, second)
        });
        Assert.Single(results, r => r.StatusCode == HttpStatusCode.NoContent);
        // A technician who lost the assignment sees no order. Everyone else sees a conflict.
        Assert.Contains(results.Single(r => r.StatusCode != HttpStatusCode.NoContent).StatusCode,
            new[] { HttpStatusCode.Conflict, HttpStatusCode.NotFound });
        var order = await Order(supervisor);
        Assert.Equal(version + 1, order.Version);
        var events = await Read(db => db.ActivityLogs.CountAsync(a => a.WorkOrderId == 1));
        Assert.Equal(order.AssignedTo == Technician ? 0 : 1, events);
        Assert.Equal(order.Status == "Completed" ? 1 : 0, await Read(db => db.MaintenanceRecords.CountAsync()));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task OpenWorkNeverBelongsToAnIneligibleAccount(bool reassign)
    {
        await Seed(withOrder: reassign);
        for (var attempt = 0; attempt < 4; attempt++)
        {
            var version = (await Read(db => db.Users.SingleAsync(u => u.UserId == Other))).Version;
            var results = await Task.WhenAll(
                Write(admin, $"users/{Other}/deactivate", new { expectedVersion = version }),
                reassign ? Reassign() : Create(Other));
            Assert.Single(results, r => r.IsSuccessStatusCode);
            Assert.Single(results, r => r.StatusCode == HttpStatusCode.Conflict);
            Assert.Equal(0, await Read(db => db.WorkOrders.CountAsync(o => db.Users.Any(u => u.UserId == o.AssignedTo && !u.IsActive))));
            if (results[1].IsSuccessStatusCode)
                break;
            await Ok(Write(admin, $"users/{Other}/reactivate", new { expectedVersion = version + 1 }));
        }
    }

    [Fact]
    public async Task TheDatabaseRejectsInvalidRows()
    {
        await Seed();
        // A real schedule proves the source rule. Without it, the foreign key would refuse the row first.
        await Read(db => db.Database.ExecuteSqlRawAsync(
            "INSERT INTO PREVENTIVE_SCHEDULE (equipment_id, task, interval_days, next_due_date, is_active) VALUES (1, 'Oil', 30, '2026-01-01', 1)"));
        (string Rule, string Sql)[] changes =
        [
            ("UNIQUE constraint failed: WORK_ORDER.request_id", "INSERT INTO WORK_ORDER (request_id, created_by, assigned_to, priority, status, created_at) VALUES (1, 3, 2, 'Low', 'Assigned', '2026-01-01')"),
            ("CK_ORDER_Source", "INSERT INTO WORK_ORDER (created_by, assigned_to, priority, status, created_at) VALUES (3, 2, 'Low', 'Assigned', '2026-01-01')"),
            ("CK_ORDER_Source", "UPDATE WORK_ORDER SET request_id = NULL, schedule_id = 1"),
            ("CK_ORDER_Source", "UPDATE WORK_ORDER SET schedule_id = 1, scheduled_due_date = '2026-01-01'"),
            ("CK_ORDER_State", "UPDATE WORK_ORDER SET status = 'Closed'"),
            ("CK_ORDER_State", "UPDATE WORK_ORDER SET status = 'InProgress'"),
            ("CK_ORDER_Times", "UPDATE WORK_ORDER SET status = 'InProgress', started_at = '2000-01-01'"),
            ("CK_ORDER_Priority", "UPDATE WORK_ORDER SET priority = 'Urgent'"),
            ("CK_ORDER_Cost", "UPDATE WORK_ORDER SET other_cost = '-1'"),
            ("CK_ORDER_Version", "UPDATE WORK_ORDER SET version = 0"),
            ("FOREIGN KEY", "UPDATE WORK_ORDER SET assigned_to = 99"),
            ("CK_RECORD_Downtime", "INSERT INTO MAINTENANCE_RECORD (work_order_id, downtime_start) VALUES (1, '2026-01-01')"),
            ("CK_RECORD_Downtime", "INSERT INTO MAINTENANCE_RECORD (work_order_id, downtime_start, downtime_end) VALUES (1, '2026-01-02', '2026-01-01')"),
            ("FOREIGN KEY", "INSERT INTO MAINTENANCE_RECORD (work_order_id) VALUES (9)"),
            ("CK_ACTIVITY_Assignees", "INSERT INTO ACTIVITY_LOG (actor_id, occurred_at, event_type, work_order_id, reason, previous_assignee_id, new_assignee_id) VALUES (3, '2026-01-01', 'WorkOrderReassigned', 1, 'Leave', 2, 2)"),
            ("CK_ACTIVITY_Assignees", "INSERT INTO ACTIVITY_LOG (actor_id, occurred_at, event_type, work_order_id, reason) VALUES (3, '2026-01-01', 'WorkOrderReassigned', 1, 'Leave')"),
            ("CK_ACTIVITY_Reason", "INSERT INTO ACTIVITY_LOG (actor_id, occurred_at, event_type, work_order_id, previous_assignee_id, new_assignee_id) VALUES (3, '2026-01-01', 'WorkOrderReassigned', 1, 2, 4)"),
            ("CK_ACTIVITY_Target", "INSERT INTO ACTIVITY_LOG (actor_id, occurred_at, event_type, target_user_id, work_order_id) VALUES (3, '2026-01-01', 'UserUpdated', 2, 1)"),
            ("FOREIGN KEY", "DELETE FROM MAINTENANCE_REQUEST")
        ];
        foreach (var (rule, sql) in changes)
        {
            var error = await Assert.ThrowsAsync<SqliteException>(() => Read(db => db.Database.ExecuteSqlRawAsync(sql)));
            Assert.Contains(rule, error.Message);
        }
        Assert.Equal("Assigned", (await Order(technician)).Status);
    }

    [Fact]
    public void DomainRulesHoldWithoutTheServices()
    {
        static ActiveUser User(int id, UserRole role) => new(id, "Staff", StaffEmail, role, 1, null, null, null, null);
        var now = DateTime.UtcNow;
        Assert.True(MaintenanceRecord.IsValidDowntime(null, null, now));
        Assert.True(MaintenanceRecord.IsValidDowntime(now, now, now));
        Assert.False(MaintenanceRecord.IsValidDowntime(now, null, now));
        Assert.False(MaintenanceRecord.IsValidDowntime(now.ToLocalTime(), now, now));
        Assert.True(WorkOrder.IsValidCost(1.250m));
        Assert.False(WorkOrder.IsValidCost(1.2501m));
        Assert.False(WorkOrder.IsValidCost(-1));

        var request = MaintenanceRequest.Submit(User(2, UserRole.Technician), 1, Guid.NewGuid(), "Leak", now);
        var assignee = new User { UserId = 2, FullName = "T", Email = "t@example.invalid", PasswordHash = "x", Role = UserRole.Technician };
        Assert.Throws<InvalidOperationException>(() => WorkOrder.CreateCorrective(User(3, UserRole.Supervisor), request, assignee, Priority.Low, now));
    }
}
