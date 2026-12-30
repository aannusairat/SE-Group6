using System.Net;
using System.Net.Http.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Mms.Api.Data;
using Mms.Api.Dtos;
using Xunit;

namespace Mms.Api.Tests;

public sealed class MaintenanceRequestTests : MmsApiTest
{
    private const string Route = "requests";
    private const string Supervisor = "supervisor@example.invalid";
    private static readonly object Submission = new { submissionId = Guid.NewGuid(), equipmentId = 1, description = "  Pump leaking  " };
    private static readonly object Rejection = new { expectedVersion = 1, expectedCycle = 1, reason = "  Duplicate report  " };

    private async Task<HttpClient> Staff(string email, string role)
    {
        Assert.Equal(HttpStatusCode.NoContent, (await Write(admin, "users", Account(email, role))).StatusCode);
        var client = Client();
        await Login(client, email);
        return client;
    }

    private async Task RegisterEquipment()
    {
        await Login(admin);
        var item = new { assetTag = "P-01", name = "Pump", status = "OutOfService" };
        Assert.Equal(HttpStatusCode.NoContent, (await Write(admin, "equipment", item)).StatusCode);
    }

    private static async Task<RequestSummary[]> List(HttpClient client) =>
        (await client.GetFromJsonAsync<PageResult<RequestSummary>>("/api/requests"))!.Items.ToArray();

    private static async Task<RequestResponse> Detail(HttpClient client, int id) =>
        (await client.GetFromJsonAsync<RequestResponse>($"/api/requests/{id}"))!;

    private static Task<HttpResponseMessage> Decide(HttpClient client, int id, string action) =>
        Write(client, $"requests/{id}/{action}", action == "reject" ? Rejection : new { expectedVersion = 1, expectedCycle = 1 });

    [Fact]
    public async Task TechnicianOwnsPendingRequestAndSupervisorSeesBothOwners()
    {
        await RegisterEquipment();
        var ownerId = await AddStaff();
        using var owner = Client();
        await Login(owner, StaffEmail);
        using var other = await Staff("other@example.invalid", "Technician");
        using var supervisor = await Staff(Supervisor, "Supervisor");
        Assert.Empty(await List(owner));
        Assert.Equal(HttpStatusCode.OK, (await Write(owner, Route, Submission)).StatusCode);
        var item = await Detail(owner, Assert.Single(await List(owner)).RequestId);
        Assert.Equal(ownerId, item.SubmittedBy);
        Assert.Equal("Pump leaking", item.Description);
        Assert.Equal("Pending", item.Status);
        Assert.Equal(clock.Now.UtcDateTime, item.SubmittedAt);
        Assert.Equal(DateTimeKind.Utc, item.SubmittedAt.Kind);
        Assert.Null(item.ReviewedBy);
        Assert.Null(item.RejectionReason);
        Assert.Null(item.RespondedAt);
        Assert.Equal("P-01", item.AssetTag);
        Assert.Equal("OutOfService", item.EquipmentStatus);
        Assert.Equal(item, await Detail(owner, item.RequestId));
        Assert.Empty(await List(other));
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/api/requests/{item.RequestId}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Write(other, Route, Submission)).StatusCode);
        Assert.Single(await List(other));
        Assert.Single(await List(owner));
        Assert.Equal(2, (await List(supervisor)).Length);
        Assert.Equal(item, await Detail(supervisor, item.RequestId));
        Assert.Equal(HttpStatusCode.NotFound, (await supervisor.GetAsync("/api/requests/999")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Decide(supervisor, 999, "approve")).StatusCode);
    }

    [Theory]
    [InlineData("a", 2000)]
    [InlineData("😀", 1000)]
    [InlineData("مضخة آب Pump 🔧", 1)]
    public async Task RequestTextIsTrimmedBeforeUtf16Validation(string unit, int count)
    {
        await RegisterEquipment();
        using var technician = await Staff(StaffEmail, "Technician");
        using var supervisor = await Staff(Supervisor, "Supervisor");
        var text = string.Concat(Enumerable.Repeat(unit, count));
        var padded = " \t" + text + "\u00A0\n";
        Assert.Equal(HttpStatusCode.OK,
            (await Write(technician, Route, new { submissionId = Guid.NewGuid(), equipmentId = 1, description = padded })).StatusCode);
        var pending = Assert.Single(await List(technician));
        Assert.Equal(text, pending.Description);

        foreach (var invalid in new[] { " \t\r\n\u00A0", new string('a', 2001),
            string.Concat(Enumerable.Repeat("😀", 1001)) })
        {
            Assert.Equal(HttpStatusCode.BadRequest,
                (await Write(technician, Route, new { submissionId = Guid.NewGuid(), equipmentId = 1, description = invalid })).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest,
                (await Write(supervisor, "requests/1/reject", new { expectedVersion = 1, expectedCycle = 1, reason = invalid })).StatusCode);
            Assert.Equal(pending, Assert.Single(await List(technician)));
        }

        Assert.Equal(HttpStatusCode.NoContent,
            (await Write(supervisor, "requests/1/reject", new { expectedVersion = 1, expectedCycle = 1, reason = padded })).StatusCode);
        Assert.Equal(text, (await Detail(technician, 1)).RejectionReason);
    }

    [Fact]
    public async Task RejectsInvalidSubmissionAndOverposting()
    {
        await RegisterEquipment();
        using var technician = await Staff(StaffEmail, "Technician");
        foreach (var body in new object[] {
            new { description = "Leak" }, new { equipmentId = 1 },
            new { equipmentId = 0, description = "Leak" }, new { equipmentId = -1, description = "Leak" },
            new { equipmentId = "1", description = "Leak" }, new { submissionId = Guid.NewGuid(), equipmentId = 1, description = 4 },
            new { submissionId = Guid.NewGuid(), equipmentId = 1, description = " \t\n" }, new { submissionId = Guid.NewGuid(), equipmentId = 1, description = "\u200B" },
            new { submissionId = Guid.NewGuid(), equipmentId = 1, description = "Leak\0" }, new { submissionId = Guid.NewGuid(), equipmentId = 1, description = new string('A', 2001) },
            new { submissionId = Guid.NewGuid(), equipmentId = 1, description = "Leak", submittedBy = 1 },
            new { submissionId = Guid.NewGuid(), equipmentId = 1, description = "Leak", status = "Approved" },
            new { submissionId = Guid.NewGuid(), equipmentId = 1, description = "Leak", submittedAt = clock.Now },
            new { submissionId = Guid.NewGuid(), equipmentId = 1, description = "Leak", reviewedBy = 2 }
        })
            Assert.Equal(HttpStatusCode.BadRequest, (await Write(technician, Route, body)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await Write(technician, Route, new { submissionId = Guid.NewGuid(), equipmentId = 999, description = "Leak" })).StatusCode);
        Assert.Empty(await List(technician));
    }

    [Fact]
    public async Task RejectsInvalidReviewPayloadsAndUnsupportedMutations()
    {
        await RegisterEquipment();
        using var technician = await Staff(StaffEmail, "Technician");
        using var supervisor = await Staff(Supervisor, "Supervisor");
        await Write(technician, Route, Submission);
        foreach (var body in new object[] {
            new { }, new { expectedVersion = 1, expectedCycle = 1, reason = (string?)null }, new { expectedVersion = 1, expectedCycle = 1, reason = " \r\n" }, new { expectedVersion = 1, expectedCycle = 1, reason = "\u200B\u00A0" },
            new { expectedVersion = 1, expectedCycle = 1, reason = "\u0301" }, new { expectedVersion = 1, expectedCycle = 1, reason = "\u2800" }, new { expectedVersion = 1, expectedCycle = 1, reason = "Bad\0" },
            new { expectedVersion = 1, expectedCycle = 1, reason = new string('x', 2001) }, new { expectedVersion = 1, expectedCycle = 1, reason = "Duplicate", reviewedBy = 1 },
            new { expectedVersion = 1, expectedCycle = 1, reason = "Duplicate", respondedAt = clock.Now }
        })
            Assert.Equal(HttpStatusCode.BadRequest, (await Write(supervisor, "requests/1/reject", body)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await Write(supervisor, "requests/1/approve", new { status = "Rejected" })).StatusCode);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await Write(technician, "requests/1", Submission, HttpMethod.Put)).StatusCode);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await technician.DeleteAsync("/api/requests/1")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Write(supervisor, "requests/1/reopen")).StatusCode);
        Assert.Equal("Pending", (await Detail(technician, 1)).Status);
    }

    [Theory]
    [InlineData("approve", "Approved", null)]
    [InlineData("reject", "Rejected", "Duplicate report")]
    public async Task DecisionPersistsOnceWithUtcResponse(string action, string status, string? reason)
    {
        await RegisterEquipment();
        using var technician = await Staff(StaffEmail, "Technician");
        using var supervisor = await Staff(Supervisor, "Supervisor");
        await Write(technician, Route, Submission);
        clock.Now = clock.Now.AddMinutes(12).ToOffset(TimeSpan.FromHours(3));
        Assert.Equal(HttpStatusCode.NoContent, (await Decide(supervisor, 1, action)).StatusCode);
        var item = await Detail(technician, 1);
        Assert.Equal(status, item.Status);
        Assert.Equal(reason, item.RejectionReason);
        Assert.Equal(clock.Now.UtcDateTime, item.RespondedAt);
        Assert.Equal(DateTimeKind.Utc, item.RespondedAt!.Value.Kind);
        var reviewer = await supervisor.GetFromJsonAsync<UserResponse>("/api/auth/me");
        Assert.Equal(reviewer!.UserId, item.ReviewedBy);
        clock.Now = clock.Now.AddMinutes(1);
        foreach (var repeat in new[] { "approve", "reject" })
            Assert.Equal(HttpStatusCode.Conflict, (await Decide(supervisor, 1, repeat)).StatusCode);
        Assert.Equal(item, await Detail(supervisor, 1));
        await using var scope = host.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<MmsDbContext>();
        Assert.Equal(TimeSpan.FromMinutes(12), (await db.MaintenanceRequests.SingleAsync()).ResponseTime);
        Assert.Equal(HttpStatusCode.NoContent, (await Write(admin, $"users/{reviewer.UserId}/deactivate", new { expectedVersion = 1 })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await supervisor.GetAsync("/api/requests")).StatusCode);
        Assert.Equal(item, await Detail(technician, 1));
    }

    [Theory]
    [InlineData("approve", "approve")]
    [InlineData("reject", "reject")]
    [InlineData("approve", "reject")]
    public async Task CompetingSupervisorsStoreOnlyTheWinner(string first, string second)
    {
        await RegisterEquipment();
        using var technician = await Staff(StaffEmail, "Technician");
        using var a = await Staff(Supervisor, "Supervisor");
        using var b = await Staff("second@example.invalid", "Supervisor");
        await Write(technician, Route, Submission);
        var clients = new[] { a, b };
        var actions = new[] { first, second };
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var attempts = clients.Select(async (client, index) =>
        {
            await start.Task;
            return await Decide(client, 1, actions[index]);
        }).ToArray();
        start.SetResult();
        var results = await Task.WhenAll(attempts);
        var winner = Array.FindIndex(results, r => r.StatusCode == HttpStatusCode.NoContent);
        Assert.InRange(winner, 0, 1);
        Assert.Equal(HttpStatusCode.Conflict, results[1 - winner].StatusCode);
        var user = await clients[winner].GetFromJsonAsync<UserResponse>("/api/auth/me");
        var item = await Detail(technician, Assert.Single(await List(technician)).RequestId);
        Assert.Equal(user!.UserId, item.ReviewedBy);
        Assert.Equal(clock.Now.UtcDateTime, item.RespondedAt);
        Assert.Equal(actions[winner] == "approve" ? "Approved" : "Rejected", item.Status);
        Assert.Equal(actions[winner] == "approve" ? null : "Duplicate report", item.RejectionReason);
    }

    private static async Task Denied(HttpClient client, HttpStatusCode status)
    {
        foreach (var path in new[] { "/api/requests", "/api/requests/1" })
            Assert.Equal(status, (await client.GetAsync(path)).StatusCode);
        Assert.Equal(status, (await Write(client, Route, Submission)).StatusCode);
        foreach (var action in new[] { "approve", "reject" })
            Assert.Equal(status, (await Decide(client, 1, action)).StatusCode);
    }

    [Fact]
    public async Task RolesSessionsAndCsrfProtectEveryOperation()
    {
        await RegisterEquipment();
        using var technician = await Staff(StaffEmail, "Technician");
        using var supervisor = await Staff(Supervisor, "Supervisor");
        using var anonymous = Client();
        await Write(technician, Route, Submission);
        await Denied(anonymous, HttpStatusCode.Unauthorized);
        await Denied(admin, HttpStatusCode.Forbidden);
        Assert.Equal(HttpStatusCode.Forbidden, (await Write(supervisor, Route, Submission)).StatusCode);
        foreach (var action in new[] { "approve", "reject" })
            Assert.Equal(HttpStatusCode.Forbidden, (await Decide(technician, 1, action)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await technician.PostAsJsonAsync("/api/requests", Submission)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await supervisor.PostAsJsonAsync("/api/requests/1/approve", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await supervisor.PostAsJsonAsync("/api/requests/1/reject", Rejection)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Write(supervisor, "requests/1/reject", Rejection, token: "bad")).StatusCode);
        Assert.Equal("Pending", Assert.Single(await List(technician)).Status);
        foreach (var client in new[] { technician, supervisor })
        {
            var user = await client.GetFromJsonAsync<UserResponse>("/api/auth/me");
            Assert.Equal(HttpStatusCode.NoContent, (await Write(admin, $"users/{user!.UserId}/deactivate", new { expectedVersion = 1 })).StatusCode);
            await Denied(client, HttpStatusCode.Unauthorized);
        }
    }

    [Fact]
    public async Task UpgradeRetainsPriorDataAndEnforcesRequestConstraints()
    {
        await using var scope = host.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<MmsDbContext>();
        await db.Database.MigrateAsync("AddMaintenanceRequests");
        await db.Database.ExecuteSqlRawAsync("""
            UPDATE FACILITY SET name = 'Original';
            INSERT INTO EQUIPMENT (facility_id, asset_tag, name, status) VALUES (1, 'P-01', 'Pump', 'Operational');
            INSERT INTO USERS (full_name, email, password_hash, role, is_active)
            SELECT 'Staff', 'staff@example.invalid', password_hash, 'Technician', 1 FROM USERS WHERE user_id = 1;
            INSERT INTO MAINTENANCE_REQUEST (equipment_id, submitted_by, description, submitted_at, status)
            VALUES (1, 2, 'Legacy', '2026-01-01', 'Pending')
            """);
        await db.Database.MigrateAsync();
        await db.Database.MigrateAsync();
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        Assert.Equal("Original", (await db.Facilities.SingleAsync()).Name);
        Assert.Equal(2, await db.Users.CountAsync());
        Assert.Equal("P-01", (await db.Equipment.SingleAsync()).AssetTag);
        var legacy = await db.MaintenanceRequests.SingleAsync();
        Assert.Null(legacy.SubmissionId);
        Assert.Equal(1, legacy.Version);
        Assert.Equal(1, legacy.ReviewCycle);
        Assert.Equal(2, legacy.SubmittedBy);
        Assert.Equal(1, legacy.EquipmentId);
        Assert.Equal("Legacy", legacy.Description);
        Assert.Equal("Pending", legacy.Status.ToString());
        using var technician = Client();
        await Login(technician, StaffEmail);
        Assert.Equal(HttpStatusCode.OK, (await Write(technician, Route, Submission)).StatusCode);
        foreach (var sql in new[] {
            "UPDATE MAINTENANCE_REQUEST SET version = 0",
            "UPDATE MAINTENANCE_REQUEST SET review_cycle = 0",
            "UPDATE FACILITY SET version = 0", "UPDATE USERS SET version = 0", "UPDATE EQUIPMENT SET version = 0",
            "UPDATE MAINTENANCE_REQUEST SET status = 'Closed'",
            "UPDATE MAINTENANCE_REQUEST SET status = 'Approved'",
            "UPDATE MAINTENANCE_REQUEST SET status = 'Rejected', reviewed_by = 1, responded_at = submitted_at",
            "UPDATE MAINTENANCE_REQUEST SET status = 'Approved', reviewed_by = 1, responded_at = '2000-01-01'",
            "UPDATE MAINTENANCE_REQUEST SET rejection_reason = 'Pending'",
            "UPDATE MAINTENANCE_REQUEST SET description = ' '",
            "UPDATE MAINTENANCE_REQUEST SET equipment_id = 999",
            "UPDATE MAINTENANCE_REQUEST SET submitted_by = 999",
            "DELETE FROM EQUIPMENT", "DELETE FROM USERS WHERE role = 'Technician'"
        })
        {
            var error = await Assert.ThrowsAsync<SqliteException>(() => db.Database.ExecuteSqlRawAsync(sql));
            Assert.Equal(19, error.SqliteErrorCode);
        }
        Assert.All(await db.MaintenanceRequests.ToListAsync(), r => Assert.Null(r.ResponseTime));
    }

    [Fact]
    public async Task ReplayAfterLostResponseAndReviewPreservesTheOriginalId()
    {
        await RegisterEquipment();
        using var owner = await Staff(StaffEmail, "Technician");
        using var other = await Staff("other@example.invalid", "Technician");
        using var supervisor = await Staff(Supervisor, "Supervisor");
        var submissionId = Guid.NewGuid();
        var body = new { equipmentId = 1, submissionId, description = "Leak" };
        using var lost = await Write(owner, Route, body);
        Assert.Equal(HttpStatusCode.OK, lost.StatusCode);
        var saved = Assert.Single(await List(owner));
        Assert.Equal(HttpStatusCode.BadRequest, (await Write(supervisor, "requests/1/approve",
            new { expectedVersion = 1 })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Write(supervisor, "requests/1/approve",
            new { expectedVersion = 1, expectedCycle = 2 })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Decide(supervisor, 1, "approve")).StatusCode);
        using var replay = await Write(owner, Route, body with { description = "  Leak " });
        Assert.Equal(HttpStatusCode.OK, replay.StatusCode);
        Assert.Equal(await lost.Content.ReadAsStringAsync(), await replay.Content.ReadAsStringAsync());
        Assert.Equal(saved.RequestId, Assert.Single(await List(owner)).RequestId);
        Assert.Equal(2, (await Detail(owner, saved.RequestId)).Version);
        foreach (var changed in new[] { body with { description = "Other" }, body with { equipmentId = 99 } })
            Assert.Equal(HttpStatusCode.Conflict, (await Write(owner, Route, changed)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Write(other, Route, body)).StatusCode);
        Assert.NotEqual(saved.RequestId, Assert.Single(await List(other)).RequestId);
        Assert.Equal(HttpStatusCode.OK, (await Write(owner, Route, body with { submissionId = Guid.NewGuid() })).StatusCode);
        var filtered = await owner.GetFromJsonAsync<PageResult<RequestSummary>>("/api/requests?search=Leak&status=Pending&pageSize=1");
        Assert.False(filtered!.HasNext);
        Assert.Equal("Pending", Assert.Single(filtered.Items).Status);
        Assert.Equal(HttpStatusCode.BadRequest, (await Write(owner, Route, body with { submissionId = Guid.Empty })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Write(owner, Route, new { equipmentId = 1, description = "Leak" })).StatusCode);
    }

    [Fact]
    public async Task ConcurrentDuplicatesShareOneIdAndDatabaseEnforcesUniqueness()
    {
        await RegisterEquipment();
        using var first = await Staff(StaffEmail, "Technician");
        using var second = Client();
        await Login(second, StaffEmail);
        var results = await Task.WhenAll(Write(first, Route, Submission), Write(second, Route, Submission));
        Assert.All(results, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        Assert.Equal(await results[0].Content.ReadAsStringAsync(), await results[1].Content.ReadAsStringAsync());
        Assert.Single(await List(first));
        await using var scope = host.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<MmsDbContext>();
        var error = await Assert.ThrowsAsync<SqliteException>(() => db.Database.ExecuteSqlRawAsync("""
            INSERT INTO MAINTENANCE_REQUEST (equipment_id, submitted_by, description, submitted_at, status, submission_id)
            SELECT equipment_id, submitted_by, description, submitted_at, status, submission_id FROM MAINTENANCE_REQUEST
            """));
        Assert.Equal(2067, error.SqliteExtendedErrorCode);
    }
}
