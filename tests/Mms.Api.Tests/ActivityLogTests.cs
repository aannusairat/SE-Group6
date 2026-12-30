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

public sealed class ActivityLogTests : MmsApiTest
{
    private const string Supervisor = "supervisor@example.invalid";
    private static readonly object Pump = new { name = "Pump", status = "Operational", category = "Pumps", location = "Amman" };
    private static readonly object Submission = new { submissionId = Guid.NewGuid(), equipmentId = 1, description = "Leak" };

    private async Task<T> Read<T>(Func<MmsDbContext, Task<T>> query)
    {
        await using var scope = host.Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<MmsDbContext>());
    }

    private Task<int> Execute(string sql) => Read(db => db.Database.ExecuteSqlRawAsync(sql));

    private Task<List<ActivityLog>> Events() =>
        Read(db => db.ActivityLogs.AsNoTracking().OrderBy(a => a.ActivityId).ToListAsync());

    private async Task<HttpClient> Staff(string email, string role)
    {
        Assert.Equal(HttpStatusCode.NoContent, (await Write(admin, "users", Account(email, role))).StatusCode);
        var client = Client();
        await Login(client, email);
        return client;
    }

    private static object Edit(int version, string name = "Staff", string role = "Technician", string? secret = null) =>
        new { fullName = name, email = StaffEmail, role, password = secret, expectedVersion = version };

    private static object Facility(int version) => new { name = "Plant", location = "Amman", expectedVersion = version };

    private static object PumpEdit(int version) =>
        new { name = "Pump 2", status = "Operational", category = "Pumps", location = "Amman", expectedVersion = version };

    [Fact]
    public async Task EachCatalogedChangeRecordsItsEventsWithoutSecrets()
    {
        await Login(admin);
        Assert.Empty(await Events());
        var id = await AddStaff();
        var reset = Guid.NewGuid().ToString();
        var own = Guid.NewGuid().ToString();
        async Task Saved(string path, object body, HttpMethod? method = null, HttpClient? client = null) =>
            Assert.True((await Write(client ?? admin, path, body, method)).IsSuccessStatusCode, path);

        await Saved($"users/{id}", Edit(1, "Renamed"), HttpMethod.Put);
        await Saved($"users/{id}", Edit(2, "Renamed"), HttpMethod.Put);
        await Saved($"users/{id}", Edit(2, "Again", "Supervisor", reset), HttpMethod.Put);
        await Saved($"users/{id}", Edit(3, "Again", "Technician"), HttpMethod.Put);
        await Saved($"users/{id}/deactivate", new { expectedVersion = 4 });
        await Saved($"users/{id}/reactivate", new { expectedVersion = 5 });
        await Saved("facility", Facility(1), HttpMethod.Put);
        await Saved("equipment", Pump);
        await Saved("equipment/1", PumpEdit(1), HttpMethod.Put);
        using var staff = Client();
        await Login(staff, StaffEmail, reset);
        await Saved("requests", Submission, client: staff);
        await Saved("requests", Submission, client: staff);
        await Saved("auth/change-password",
            new { currentPassword = reset, newPassword = own, confirmation = own, expectedVersion = 6 }, client: staff);

        var events = await Events();
        Assert.Equal(new[] { ActivityType.UserCreated, ActivityType.UserUpdated,
            ActivityType.RoleChanged, ActivityType.PasswordReset, ActivityType.UserUpdated, ActivityType.RoleChanged,
            ActivityType.UserDeactivated, ActivityType.UserReactivated, ActivityType.FacilityUpdated,
            ActivityType.EquipmentRegistered, ActivityType.EquipmentUpdated, ActivityType.PasswordChanged }, events.Select(e => e.EventType));
        Assert.All(events, e =>
        {
            Assert.Equal(clock.Now.UtcDateTime, e.OccurredAt);
            Assert.Equal(DateTimeKind.Utc, e.OccurredAt.Kind);
            Assert.Equal(e.EventType == ActivityType.PasswordChanged ? id : 1, e.ActorId);
            Assert.Null(e.Reason);
            Assert.Null(e.RequestId);
        });
        Assert.All(events.Where(e => e.EventType <= ActivityType.PasswordChanged), e => Assert.Equal(id, e.TargetUserId));
        var json = await admin.GetStringAsync("/api/activity");
        var hash = await Read(db => db.Users.Where(u => u.UserId == id).Select(u => u.PasswordHash).SingleAsync());
        foreach (var secret in new[] { password, reset, own, hash, StaffEmail })
            Assert.DoesNotContain(secret, json);
    }

    [Fact]
    public async Task RejectedChangesRecordNothing()
    {
        await Login(admin);
        var id = await AddStaff();
        using var staff = Client();
        await Login(staff, StaffEmail);
        using var supervisor = await Staff(Supervisor, "Supervisor");
        await Write(admin, "equipment", Pump);
        await Write(staff, "requests", Submission);
        var before = (await Events()).Count;

        async Task Refused(HttpStatusCode status, HttpClient client, string path, object body, HttpMethod? method = null, string? token = null) =>
            Assert.Equal(status, (await Write(client, path, body, method, token)).StatusCode);
        await Refused(HttpStatusCode.Conflict, admin, $"users/{id}", Edit(9), HttpMethod.Put);
        await Refused(HttpStatusCode.Conflict, admin, $"users/{id}/reactivate", new { expectedVersion = 1 });
        await Refused(HttpStatusCode.Conflict, admin, "users", Account());
        await Refused(HttpStatusCode.Conflict, admin, "users/1/deactivate", new { expectedVersion = 1 });
        await Refused(HttpStatusCode.BadRequest, admin, "users/1", new { fullName = "Admin", email = AdminEmail,
            role = "Administrator", password = Guid.NewGuid().ToString(), expectedVersion = 1 }, HttpMethod.Put);
        await Refused(HttpStatusCode.NotFound, admin, "users/99/deactivate", new { expectedVersion = 1 });
        await Refused(HttpStatusCode.Conflict, admin, "facility", Facility(9), HttpMethod.Put);
        await Refused(HttpStatusCode.BadRequest, admin, "facility", Facility(1), HttpMethod.Put, "bad");
        await Refused(HttpStatusCode.Conflict, admin, "equipment/1", PumpEdit(9), HttpMethod.Put);
        await Refused(HttpStatusCode.Forbidden, staff, "equipment", Pump);
        await Refused(HttpStatusCode.Forbidden, staff, $"users/{id}", Edit(1), HttpMethod.Put);
        await Refused(HttpStatusCode.BadRequest, staff, "auth/change-password", new { currentPassword = "wrong password",
            newPassword = "replacement-1", confirmation = "replacement-1", expectedVersion = 1 });
        await Refused(HttpStatusCode.Conflict, supervisor, "requests/1/approve", new { expectedVersion = 9, expectedCycle = 1 });
        await Refused(HttpStatusCode.Forbidden, staff, "requests/1/approve", new { expectedVersion = 1, expectedCycle = 1 });
        Assert.Equal(before, (await Events()).Count);
    }

    [Fact]
    public async Task AFailedEventInsertRollsBackTheWholeChange()
    {
        await Login(admin);
        var id = await AddStaff();
        using var staff = Client();
        await Login(staff, StaffEmail);
        using var supervisor = await Staff(Supervisor, "Supervisor");
        await Write(admin, "equipment", Pump);
        await Write(staff, "requests", Submission);
        await Write(staff, "requests", new { submissionId = Guid.NewGuid(), equipmentId = 1, description = "Noise" });
        Assert.Equal(HttpStatusCode.NoContent, (await Write(supervisor, "requests/2/approve", new { expectedVersion = 1, expectedCycle = 1 })).StatusCode);
        async Task<string> State() => string.Join("\n", await admin.GetStringAsync("/api/users"), await admin.GetStringAsync("/api/facility"),
            await admin.GetStringAsync("/api/equipment"), await staff.GetStringAsync("/api/requests"), (await Events()).Count);
        var before = await State();
        await Execute("CREATE TRIGGER block_events BEFORE INSERT ON ACTIVITY_LOG BEGIN SELECT RAISE(ABORT, 'blocked'); END");

        var next = Guid.NewGuid().ToString();
        foreach (var (client, path, body, method) in new (HttpClient, string, object, HttpMethod)[] {
            (admin, "users", Account("new@example.invalid"), HttpMethod.Post),
            (admin, $"users/{id}", Edit(1, "Changed", "Supervisor", next), HttpMethod.Put),
            (admin, $"users/{id}/deactivate", new { expectedVersion = 1 }, HttpMethod.Post),
            (admin, "facility", Facility(1), HttpMethod.Put),
            (admin, "equipment", Pump, HttpMethod.Post),
            (admin, "equipment/1", PumpEdit(1), HttpMethod.Put),
            (staff, "auth/change-password", new { currentPassword = password, newPassword = next, confirmation = next, expectedVersion = 1 }, HttpMethod.Post),
            (supervisor, "requests/1/approve", new { expectedVersion = 1, expectedCycle = 1 }, HttpMethod.Post),
            (supervisor, "requests/2/reopen", new { expectedVersion = 2, expectedCycle = 1, reason = "Check", confirmed = true }, HttpMethod.Post) })
        {
            using var response = await Write(client, path, body, method);
            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
            Assert.DoesNotContain("blocked", await response.Content.ReadAsStringAsync());
        }
        // The same sessions still work, so no revocation escaped the rollback.
        Assert.Equal(before, await State());
        await Login(staff, StaffEmail);
    }

    [Fact]
    public async Task OnlyAdministratorsReadTheGeneralLog()
    {
        await Login(admin);
        await AddStaff();
        using var staff = Client();
        await Login(staff, StaffEmail);
        using var supervisor = await Staff(Supervisor, "Supervisor");
        using var anonymous = Client();
        await Write(admin, "equipment", Pump);
        await Write(staff, "requests", Submission);
        await Write(supervisor, "requests/1/reject", new { expectedVersion = 1, expectedCycle = 1, reason = "Private reason" });

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/activity")).StatusCode);
        foreach (var client in new[] { staff, supervisor })
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/activity")).StatusCode);
        foreach (var method in new[] { HttpMethod.Post, HttpMethod.Put, HttpMethod.Delete })
            Assert.Equal(HttpStatusCode.MethodNotAllowed, (await Write(admin, "activity", new { }, method)).StatusCode);

        async Task<PageResult<ActivityResponse>> List(string query = "") =>
            (await admin.GetFromJsonAsync<PageResult<ActivityResponse>>("/api/activity" + query))!;
        var all = await List();
        Assert.Equal(new[] { "EquipmentRegistered", "UserCreated", "UserCreated" }, all.Items.Select(a => a.EventType));
        var registered = all.Items[0];
        Assert.Equal(("Admin", 1, "Pump", "EQP-000001"), (registered.ActorName, registered.TargetId, registered.TargetName, registered.AssetTag));
        Assert.Equal(DateTimeKind.Utc, registered.OccurredAt.Kind);
        Assert.DoesNotContain("Private reason", await admin.GetStringAsync("/api/activity"));

        var paged = await List("?pageSize=1&page=2");
        Assert.True(paged.HasNext);
        Assert.Equal(all.Items[1], Assert.Single(paged.Items));
        Assert.Equal(2, (await List("?eventType=UserCreated")).Items.Count);
        Assert.Single((await List("?search=EQP-000001")).Items);
        Assert.Single((await List("?search=supervisor@")).Items);
        Assert.Equal(3, (await List("?actor=admin")).Items.Count);
        Assert.Empty((await List("?actor=Staff")).Items);
        var now = Uri.EscapeDataString(clock.Now.ToString("O"));
        Assert.Equal(3, (await List("?from=" + now)).Items.Count);
        Assert.Empty((await List("?before=" + now)).Items);
        foreach (var bad in new[] { "eventType=RequestRejected", "eventType=Other", "from=x", "page=0", "pageSize=101", "actor=" + new string('a', 201) })
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync("/api/activity?" + bad)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Write(admin, "users/1", new { fullName = "Admin", email = AdminEmail,
            role = "Administrator", expectedVersion = 1 }, HttpMethod.Put)).StatusCode);
    }

    [Fact]
    public async Task TheDatabaseAndContextRejectInvalidOrChangedEvents()
    {
        await Login(admin);
        await AddStaff();
        using var staff = Client();
        await Login(staff, StaffEmail);
        await Write(admin, "equipment", Pump);
        await Write(staff, "requests", Submission);
        foreach (var values in new[] {
            "1, '2026-01-01', 'Other', 1, NULL, NULL, NULL, NULL, NULL",
            "1, '2026-01-01', 'UserUpdated', NULL, NULL, NULL, NULL, NULL, NULL",
            "1, '2026-01-01', 'UserUpdated', 1, 1, NULL, NULL, NULL, NULL",
            "1, '2026-01-01', 'UserUpdated', NULL, NULL, 1, NULL, NULL, NULL",
            "1, '2026-01-01', 'UserUpdated', 1, NULL, NULL, NULL, 1, NULL",
            "1, '2026-01-01', 'UserUpdated', 1, NULL, NULL, NULL, NULL, 'Why'",
            "99, '2026-01-01', 'UserUpdated', 1, NULL, NULL, NULL, NULL, NULL",
            "NULL, '2026-01-01', 'UserUpdated', 1, NULL, NULL, NULL, NULL, NULL",
            "1, '2026-01-01', 'RequestApproved', NULL, NULL, NULL, 1, NULL, NULL",
            "1, '2026-01-01', 'RequestApproved', NULL, NULL, NULL, 1, 1, 'Why'",
            "1, '2026-01-01', 'RequestRejected', NULL, NULL, NULL, 1, 1, NULL",
            "1, '2026-01-01', 'RequestRejected', NULL, NULL, NULL, 1, 1, ' '",
            "1, '2026-01-01', 'RequestReopened', NULL, NULL, NULL, 1, 1, 'Why'",
            "1, '2026-01-01', 'RequestApproved', NULL, NULL, NULL, 99, 1, NULL",
            "1, '2026-01-01', 'WorkOrderReassigned', NULL, NULL, NULL, 1, 1, 'Why'" })
        {
            var error = await Assert.ThrowsAsync<SqliteException>(() => Insert(values));
            Assert.Equal(19, error.SqliteErrorCode);
        }
        await Insert("1, '2026-01-01', 'RequestApproved', NULL, NULL, NULL, 1, 1, NULL");
        await Insert("1, '2026-01-02', 'RequestReopened', NULL, NULL, NULL, 1, 2, 'Why'");
        foreach (var repeat in new[] { "1, '2026-01-03', 'RequestRejected', NULL, NULL, NULL, 1, 1, 'Why'",
            "1, '2026-01-03', 'RequestReopened', NULL, NULL, NULL, 1, 2, 'Why'" })
            Assert.Equal(2067, (await Assert.ThrowsAsync<SqliteException>(() => Insert(repeat))).SqliteExtendedErrorCode);
        Assert.Equal(0, await Read(db => db.Database.SqlQueryRaw<int>("""
            SELECT count(*) AS Value FROM pragma_table_info('ACTIVITY_LOG')
            WHERE name IN ('work_order_id', 'previous_assignee_id', 'new_assignee_id')
            """).SingleAsync()));

        await Assert.ThrowsAsync<InvalidOperationException>(() => Read(async db =>
        {
            var entry = db.Entry(await db.ActivityLogs.FirstAsync());
            entry.Property(a => a.ActorId).CurrentValue = 2;
            return await db.SaveChangesAsync();
        }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Read(async db =>
        {
            db.ActivityLogs.Remove(await db.ActivityLogs.FirstAsync());
            return await db.SaveChangesAsync();
        }));
        Assert.Equal(4, (await Events()).Count);
    }

    private Task<int> Insert(string values) => Execute("INSERT INTO ACTIVITY_LOG (actor_id, occurred_at, event_type, "
        + "target_user_id, facility_id, equipment_id, request_id, review_cycle, reason) VALUES (" + values + ")");
}
