using System.Net;
using System.Net.Http.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Mms.Api.Data;
using Mms.Api.Dtos;
using Xunit;

namespace Mms.Api.Tests;

public sealed class ProfileTests : MmsApiTest
{
    private static readonly string[] Tags = ["EQP-999999", "eqp-1000000", "EQP-00000001", "Old-1"];

    [Theory]
    [InlineData(100)]
    [InlineData(101)]
    [InlineData(150)]
    [InlineData(151)]
    public async Task ProfileNamesShareTrimmedLimits(int size)
    {
        await Login(admin);
        var name = " " + new string('م', size) + " ";
        var facility = new { name, location = "Amman", expectedVersion = 1 };
        var user = new { fullName = name, email = StaffEmail, password, role = "Technician" };
        var equipment = new { name, location = "Amman", category = "Pump", status = "Operational" };
        var expected = size <= 150 ? HttpStatusCode.NoContent : HttpStatusCode.BadRequest;
        Assert.Equal(expected, (await Write(admin, "facility", facility, HttpMethod.Put)).StatusCode);
        Assert.Equal(expected, (await Write(admin, "users", user)).StatusCode);
        Assert.Equal(size <= 150 ? HttpStatusCode.OK : expected, (await Write(admin, "equipment", equipment)).StatusCode);
    }

    [Fact]
    public async Task FacilityProfileRoundTripsAndRejectsInvalidFields()
    {
        await Login(admin);
        var profile = new
        {
            name = "Plant", location = "Amman", description = " Line 1\nمصنع ",
            contactEmail = " plant@example.invalid ", contactPhone = " +962 12345 ", expectedVersion = 1
        };
        Assert.Equal(HttpStatusCode.NoContent, (await Write(admin, "facility", profile, HttpMethod.Put)).StatusCode);
        var saved = await admin.GetFromJsonAsync<FacilityResponse>("/api/facility");
        Assert.Equal(new FacilityResponse(1, "Plant", "Amman", 2, "Line 1\nمصنع",
            "plant@example.invalid", "+962 12345"), saved);
        Assert.Equal(HttpStatusCode.Conflict, (await Write(admin, "facility", profile, HttpMethod.Put)).StatusCode);
        var current = profile with { expectedVersion = 2 };
        foreach (var invalid in new[] { current with { contactEmail = "invalid" }, current with { contactEmail = new string('x', 243) + "@example.com" },
            current with { contactPhone = new string('x', 31) }, current with { description = new string('x', 2001) },
            current with { description = "\u200B" }, current with { contactPhone = "\u200B" } })
            Assert.Equal(HttpStatusCode.BadRequest, (await Write(admin, "facility", invalid, HttpMethod.Put)).StatusCode);
        Assert.Equal(saved, await admin.GetFromJsonAsync<FacilityResponse>("/api/facility"));
    }

    [Fact]
    public async Task UserProfileRoundTripsWithoutGrantingPermissions()
    {
        await Login(admin);
        var account = new { fullName = "Staff", email = StaffEmail, role = "Technician", password,
            phoneNumber = " +962 ", specialization = " Administrator " };
        Assert.Equal(HttpStatusCode.NoContent, (await Write(admin, "users", account)).StatusCode);
        var saved = await admin.GetFromJsonAsync<UserResponse>("/api/users/2");
        Assert.Equal("+962", saved!.PhoneNumber);
        Assert.Equal(clock.Now.UtcDateTime, saved.CreatedAt);
        Assert.Equal(DateTimeKind.Utc, saved.CreatedAt!.Value.Kind);
        Assert.Null(saved.LastLoginAt);
        using var staff = Client();
        clock.Now += TimeSpan.FromMinutes(1);
        await Login(staff, StaffEmail);
        var current = await staff.GetFromJsonAsync<UserResponse>("/api/auth/me");
        Assert.Equal(clock.Now.UtcDateTime, current!.LastLoginAt);
        Assert.Equal(DateTimeKind.Utc, current.LastLoginAt!.Value.Kind);
        Assert.Equal("Administrator", current.Specialization);
        Assert.Equal("Technician", current.Role);
        Assert.Equal(HttpStatusCode.Forbidden, (await staff.GetAsync("/api/users")).StatusCode);
        var other = account with { email = "other@example.invalid" };
        foreach (var invalid in new[] { other with { specialization = new string('a', 101) },
            other with { specialization = "\u200B" }, other with { phoneNumber = new string('a', 31) } })
            Assert.Equal(HttpStatusCode.BadRequest, (await Write(admin, "users", invalid)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Write(admin, "users", other with { phoneNumber = " " })).StatusCode);
        Assert.Null((await admin.GetFromJsonAsync<UserResponse>("/api/users/3"))!.PhoneNumber);
    }

    [Theory]
    [InlineData("employeeId")]
    [InlineData("jobTitle")]
    [InlineData("facilityType")]
    [InlineData("address")]
    public async Task RemovedProfileFieldsAreRejected(string field)
    {
        await Login(admin);
        var isUser = field is "employeeId" or "jobTitle";
        var path = isUser ? "users/1" : "facility";
        var body = isUser
            ? new Dictionary<string, object> { ["fullName"] = "Changed", ["email"] = AdminEmail, ["role"] = "Administrator" }
            : new Dictionary<string, object> { ["name"] = "Changed", ["location"] = "Amman" };
        body["expectedVersion"] = 1;
        body[field] = "A-1";
        Assert.Equal(HttpStatusCode.BadRequest, (await Write(admin, path, body, HttpMethod.Put)).StatusCode);
        if (isUser)
        {
            body.Remove("expectedVersion");
            body["email"] = StaffEmail;
            body["password"] = password;
            Assert.Equal(HttpStatusCode.BadRequest, (await Write(admin, "users", body)).StatusCode);
            Assert.Single((await admin.GetFromJsonAsync<PageResult<UserResponse>>("/api/users"))!.Items);
        }
        var saved = await admin.GetStringAsync("/api/" + path);
        Assert.Contains("\"version\":1", saved);
        Assert.DoesNotContain($"\"{field}\"", saved);
        await using var scope = host.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<MmsDbContext>();
        Assert.Equal(0, await db.Database.SqlQueryRaw<int>("""
            SELECT (SELECT count(*) FROM pragma_table_info('USERS') WHERE name IN ('employee_id', 'job_title'))
                + (SELECT count(*) FROM pragma_table_info('FACILITY') WHERE name IN ('facility_type', 'address')) AS Value
            """).SingleAsync());
    }

    [Fact]
    public async Task EquipmentRequiresNewFieldsAndKeepsCalendarDate()
    {
        await Login(admin);
        var item = new { name = "Pump", status = "Operational", category = "مُضخّة", location = "Amman",
            manufacturer = "M", model = "X", serialNumber = "123", installationDate = "2024-02-29" };
        foreach (var invalid in new[] { item with { category = "" }, item with { location = " " },
            item with { manufacturer = new string('a', 101) }, item with { model = new string('a', 101) },
            item with { serialNumber = new string('a', 101) }, item with { installationDate = "2025-02-29" } })
            Assert.Equal(HttpStatusCode.BadRequest, (await Write(admin, "equipment", invalid)).StatusCode);
        var response = await Write(admin, "equipment", item);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var saved = await response.Content.ReadFromJsonAsync<EquipmentResponse>();
        Assert.Equal("EQP-000001", saved!.AssetTag);
        Assert.Equal(clock.Now.UtcDateTime, saved.RegisteredAt);
        Assert.Equal(DateTimeKind.Utc, saved.RegisteredAt!.Value.Kind);
        Assert.Equal(new DateOnly(2024, 2, 29), saved.InstallationDate);
        Assert.Equal(saved, await admin.GetFromJsonAsync<EquipmentResponse>("/api/equipment/1"));
        Assert.Equal(HttpStatusCode.BadRequest, (await Write(admin, "equipment/1",
            new { name = "Pump", status = "Operational", expectedVersion = 1 }, HttpMethod.Put)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Write(admin, "equipment",
            new { name = "Pump", status = "Operational", category = "Pumps", location = "Amman", registeredAt = clock.Now })).StatusCode);
    }

    [Fact]
    public async Task UpgradePreservesLegacyLinksAndSkipsTagCollisions()
    {
        await using var scope = host.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<MmsDbContext>();
        await db.Database.MigrateAsync("AddReliabilityControls");
        await db.Database.ExecuteSqlRawAsync("""
            UPDATE FACILITY SET name = 'Original', version = 3;
            UPDATE USERS SET version = 2;
            INSERT INTO USERS (user_id, full_name, email, password_hash, role, is_active)
            SELECT 7, 'Tech', 'staff@example.invalid', password_hash, 'Technician', 0 FROM USERS WHERE user_id = 1;
            INSERT INTO EQUIPMENT (equipment_id, facility_id, asset_tag, name, status, version)
            VALUES (11, 1, 'EQP-999999', 'Pump', 'Operational', 4), (12, 1, 'eqp-1000000', 'Pump', 'Operational', 1),
                   (13, 1, 'EQP-00000001', 'Pump', 'Operational', 1), (14, 1, 'Old-1', 'Pump', 'Operational', 1);
            INSERT INTO MAINTENANCE_REQUEST (equipment_id, submitted_by, reviewed_by, description, submitted_at, responded_at, status, version, submission_id)
            VALUES (11, 7, 1, 'Leak', '2026-01-01', '2026-01-02', 'Approved', 2, '12345678-1234-1234-1234-123456789012')
            """);
        await db.Database.MigrateAsync();
        await db.Database.MigrateAsync();
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        var facility = await db.Facilities.SingleAsync();
        Assert.Equal("Original", facility.Name);
        Assert.Equal(3, facility.Version);
        var users = await db.Users.AsNoTracking().ToListAsync();
        Assert.All(users, u => { Assert.Null(u.CreatedAt); Assert.Null(u.LastLoginAt); Assert.Null(u.PhoneNumber); Assert.Null(u.Specialization); });
        Assert.False(users.Single(u => u.UserId == 7).IsActive);
        var equipment = await db.Equipment.AsNoTracking().OrderBy(e => e.EquipmentId).ToListAsync();
        Assert.Equal(Tags, equipment.Select(e => e.AssetTag));
        Assert.All(equipment, e => { Assert.Null(e.Category); Assert.Null(e.Location); Assert.Null(e.RegisteredAt); });
        var request = await db.MaintenanceRequests.SingleAsync();
        Assert.Equal(11, request.EquipmentId);
        Assert.Equal(7, request.SubmittedBy);
        var decision = await db.ActivityLogs.SingleAsync();
        Assert.Equal(1, decision.ActorId);
        Assert.Equal(new DateTime(2026, 1, 2), decision.OccurredAt);
        Assert.Equal(2, request.Version);
        Assert.NotNull(request.SubmissionId);
        await Login(admin);
        var change = new { name = "Updated", status = "UnderMaintenance", expectedVersion = 4 };
        Assert.Equal(HttpStatusCode.NoContent, (await Write(admin, "equipment/11", change, HttpMethod.Put)).StatusCode);
        var updated = await admin.GetFromJsonAsync<EquipmentResponse>("/api/equipment/11");
        Assert.Null(updated!.Category);
        Assert.Null(updated.Location);
        Assert.Null(updated.RegisteredAt);
        var response = await Write(admin, "equipment", new { name = "Pump", category = "Pumps", location = "Amman", status = "Operational" });
        Assert.Equal("EQP-1000001", (await response.Content.ReadFromJsonAsync<EquipmentResponse>())!.AssetTag);
        Assert.Equal(HttpStatusCode.NoContent, (await Write(admin, "users/7/reactivate", new { expectedVersion = 1 })).StatusCode);
        using var tech = Client();
        await Login(tech, StaffEmail);
        Assert.Equal("Approved", (await tech.GetFromJsonAsync<RequestResponse>("/api/requests/1"))!.Status);
    }

    [Fact]
    public async Task LegacyConflictStopsUpgradeBeforeChangingRows()
    {
        await using var scope = host.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<MmsDbContext>();
        await db.Database.MigrateAsync("AddReliabilityControls");
        await db.Database.ExecuteSqlRawAsync("UPDATE FACILITY SET location = ' '");
        var error = await Assert.ThrowsAsync<SqliteException>(() => db.Database.MigrateAsync());
        Assert.Contains("CK_LegacyFacilityProfile", error.Message);
        Assert.Equal(" ", await db.Database.SqlQueryRaw<string>("SELECT location AS Value FROM FACILITY").SingleAsync());
        Assert.Equal(0, await db.Database.SqlQueryRaw<int>("SELECT count(*) AS Value FROM pragma_table_info('USERS') WHERE name = 'created_at'").SingleAsync());
    }
}
