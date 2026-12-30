using System.Net;
using System.Net.Http.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Mms.Api.Data;
using Mms.Api.Dtos;
using Xunit;

namespace Mms.Api.Tests;

public sealed class ActivityMigrationTests : MmsApiTest
{
    private const string Rows = """
        SELECT group_concat(request_id || '|' || equipment_id || '|' || submitted_by || '|' || ifnull(reviewed_by, '-') || '|' || description
            || '|' || submitted_at || '|' || ifnull(responded_at, '-') || '|' || status || '|' || ifnull(rejection_reason, '-')
            || '|' || version || '|' || review_cycle || '|' || ifnull(submission_id, '-'), char(10)) AS Value FROM MAINTENANCE_REQUEST
        """;

    private static async Task<string> Legacy(MmsDbContext db)
    {
        await db.Database.MigrateAsync("AddProfiles");
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO USERS (user_id, full_name, email, password_hash, role, is_active)
            SELECT 5, 'Tech', 'staff@example.invalid', password_hash, 'Technician', 1 FROM USERS WHERE user_id = 1;
            INSERT INTO USERS (user_id, full_name, email, password_hash, role, is_active)
            VALUES (6, 'Former مشرف', 'former@example.invalid', 'x', 'Supervisor', 0);
            INSERT INTO EQUIPMENT (equipment_id, facility_id, asset_tag, name, status) VALUES (3, 1, 'P-1', 'Pump', 'Operational');
            INSERT INTO MAINTENANCE_REQUEST (request_id, equipment_id, submitted_by, reviewed_by, description, submitted_at, responded_at, status, rejection_reason, version, submission_id)
            VALUES (4, 3, 5, NULL, 'Waiting', '2026-01-01 08:00:00', NULL, 'Pending', NULL, 1, NULL),
                   (7, 3, 5, 6, 'Leak', '2026-01-01 08:00:00.1234567', '2026-01-01 09:30:00.1234567', 'Approved', NULL, 2, '12345678-1234-1234-1234-123456789012'),
                   (9, 3, 5, 6, 'Noise', '2026-01-02 08:00:00', '2026-01-02 08:00:00', 'Rejected', 'مكرر Duplicate', 2, NULL)
            """);
        return await db.Database.SqlQueryRaw<string>(Rows).SingleAsync();
    }

    [Fact]
    public async Task UpgradeMovesGenuineDecisionsAndDowngradeRestoresThem()
    {
        await using var scope = host.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<MmsDbContext>();
        var before = await Legacy(db);
        await db.Database.MigrateAsync();
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        var events = await db.ActivityLogs.AsNoTracking().OrderBy(a => a.ActivityId).ToListAsync();
        Assert.Equal(new[] { (7, 6, "RequestApproved", (string?)null), (9, 6, "RequestRejected", "مكرر Duplicate") },
            events.Select(e => (e.RequestId!.Value, e.ActorId, e.EventType.ToString(), e.Reason)));
        Assert.All(events, e => Assert.Equal(1, e.ReviewCycle));
        Assert.Equal(DateTime.Parse("2026-01-01T09:30:00.1234567"), events[0].OccurredAt);
        Assert.Equal(0, await db.Database.SqlQueryRaw<int>("SELECT count(*) AS Value FROM pragma_foreign_key_check").SingleAsync());

        await db.Database.MigrateAsync("AddProfiles");
        Assert.Equal(before, await db.Database.SqlQueryRaw<string>(Rows).SingleAsync());
        await db.Database.MigrateAsync();

        using var technician = Client();
        await Login(technician, StaffEmail);
        var item = (await technician.GetFromJsonAsync<RequestResponse>("/api/requests/7"))!;
        Assert.Equal((5400, 6, "Approved"), (item.FirstResponseSeconds, item.ReviewedBy, item.Status));
        var history = await technician.GetFromJsonAsync<PageResult<RequestEvent>>("/api/requests/9/history");
        Assert.Equal(("Former مشرف", 0), (Assert.Single(history!.Items).ActorName, history.Items[0].ResponseSeconds));
        using var saved = await Write(technician, "requests", new { submissionId = Guid.NewGuid(), equipmentId = 3, description = "New" });
        Assert.Contains("10", await saved.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("reviewed_by = NULL")]
    [InlineData("reviewed_by = 99")]
    [InlineData("responded_at = NULL")]
    [InlineData("responded_at = 'yesterday'")]
    [InlineData("responded_at = '2025-01-01'")]
    [InlineData("rejection_reason = NULL")]
    [InlineData("rejection_reason = '  '")]
    [InlineData("review_cycle = 2")]
    [InlineData("status = 'Pending'")]
    [InlineData("status = 'Closed'")]
    public async Task UnfaithfulLegacyDataStopsTheUpgradeUnchanged(string damage)
    {
        await using var scope = host.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<MmsDbContext>();
        await Legacy(db);
        await db.Database.OpenConnectionAsync();
        var update = $"UPDATE MAINTENANCE_REQUEST SET {damage} WHERE request_id = 9;";
        await db.Database.ExecuteSqlRawAsync("PRAGMA foreign_keys = OFF; PRAGMA ignore_check_constraints = ON;");
        await db.Database.ExecuteSqlRawAsync(update);
        await db.Database.ExecuteSqlRawAsync("PRAGMA ignore_check_constraints = OFF; PRAGMA foreign_keys = ON;");
        var before = await db.Database.SqlQueryRaw<string>(Rows).SingleAsync();
        var error = await Assert.ThrowsAsync<SqliteException>(() => db.Database.MigrateAsync());
        Assert.Contains("CK_LegacyDecisions", error.Message);
        await AssertUnchanged(db, before);
    }

    [Fact]
    public async Task AFailureAfterCopyingRollsBackAndTheUpgradeCanBeRepeated()
    {
        await using var scope = host.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<MmsDbContext>();
        var before = await Legacy(db);
        // The name collides with an index that the migration creates in its last step.
        await db.Database.ExecuteSqlRawAsync("CREATE INDEX UX_ACTIVITY_LOG_reopening ON USERS (role)");
        await Assert.ThrowsAsync<SqliteException>(() => db.Database.MigrateAsync());
        await AssertUnchanged(db, before);
        await db.Database.ExecuteSqlRawAsync("DROP INDEX UX_ACTIVITY_LOG_reopening");
        await db.Database.MigrateAsync();
        Assert.Equal(2, await db.ActivityLogs.CountAsync());
    }

    private static async Task AssertUnchanged(MmsDbContext db, string before)
    {
        Assert.Equal(before, await db.Database.SqlQueryRaw<string>(Rows).SingleAsync());
        Assert.Equal(0, await db.Database.SqlQueryRaw<int>(
            "SELECT count(*) AS Value FROM sqlite_master WHERE name IN ('ACTIVITY_LOG', 'REQUEST_NEW')").SingleAsync());
        Assert.EndsWith("AddActivityLog", (await db.Database.GetPendingMigrationsAsync()).First());
    }

    [Fact]
    public async Task DowngradeRefusesToDiscardAuditHistory()
    {
        await Login(admin);
        await AddStaff();
        await using var scope = host.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<MmsDbContext>();
        var error = await Assert.ThrowsAsync<SqliteException>(() => db.Database.MigrateAsync("AddProfiles"));
        Assert.Contains("CK_ActivityWouldBeLost", error.Message);
        Assert.Equal(1, await db.Database.SqlQueryRaw<int>("SELECT count(*) AS Value FROM ACTIVITY_LOG").SingleAsync());
        await db.Database.MigrateAsync();
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/activity")).StatusCode);
    }
}
