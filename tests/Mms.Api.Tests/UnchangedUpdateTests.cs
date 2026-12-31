using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Mms.Api.Data;
using Mms.Api.Domain;
using Xunit;

namespace Mms.Api.Tests;

public sealed class UnchangedUpdateTests : MmsApiTest
{
    private async Task<T> Read<T>(Func<MmsDbContext, Task<T>> query)
    {
        await using var scope = host.Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<MmsDbContext>());
    }

    private Task<int> Execute(string sql) => Read(db => db.Database.ExecuteSqlRawAsync(sql));

    private Task<List<ActivityType>> Events() =>
        Read(db => db.ActivityLogs.OrderBy(a => a.ActivityId).Select(a => a.EventType).ToListAsync());

    private Task<int> Version(string table, int id)
    {
        var sql = $"SELECT version AS Value FROM {table} WHERE rowid = {id}";
        return Read(db => db.Database.SqlQueryRaw<int>(sql).SingleAsync());
    }

    private async Task Put(HttpStatusCode expected, string path, object body, HttpClient? client = null, string? token = null) =>
        Assert.Equal(expected, (await Write(client ?? admin, path, body, HttpMethod.Put, token)).StatusCode);

    // Any write to the edited tables or the activity log fails while the block is in place.
    private async Task BlockWrites()
    {
        foreach (var table in new[] { "USERS", "FACILITY", "EQUIPMENT" })
            await Execute("CREATE TRIGGER block_" + table + " BEFORE UPDATE ON " + table + " BEGIN SELECT RAISE(ABORT, 'write'); END");
        await Execute("CREATE TRIGGER block_events BEFORE INSERT ON ACTIVITY_LOG BEGIN SELECT RAISE(ABORT, 'write'); END");
    }

    private static object User(int version, string name = "Staff", string email = StaffEmail, string role = "Technician",
        string? phone = null, string? specialization = null, string? secret = null) => new
        {
            fullName = name, email, role, phoneNumber = phone, specialization, password = secret, expectedVersion = version
        };

    private static object Facility(int version, string name = "Plant", string? description = "Line 1\nLine 2", string? email = "plant@example.com",
        string? phone = null, string location = "Amman") =>
        new { name, location, description, contactEmail = email, contactPhone = phone, expectedVersion = version };

    private static object Equipment(int version, string name = "Pump", string? model = null, string? date = "2026-01-02",
        string status = "Operational", string? category = "Pumps") => new
        {
            name, status, category, location = "Hall", model, installationDate = date, expectedVersion = version
        };

    private async Task<int> Seed()
    {
        await Login(admin);
        var id = await AddStaff();
        await Put(HttpStatusCode.NoContent, $"users/{id}", User(1, phone: "+962 79"));
        await Put(HttpStatusCode.NoContent, "facility", Facility(1));
        Assert.True((await Write(admin, "equipment", new { name = "Pump", status = "Operational", category = "Pumps",
            location = "Hall", installationDate = "2026-01-02" })).IsSuccessStatusCode);
        return id;
    }

    [Fact]
    public async Task UnchangedNormalizedDataWritesNothing()
    {
        var id = await Seed();
        using var staff = Client();
        await Login(staff, StaffEmail);
        var events = await Events();
        await BlockWrites();

        await Put(HttpStatusCode.NoContent, $"users/{id}", User(2, phone: "+962 79"));
        await Put(HttpStatusCode.NoContent, $"users/{id}",
            User(2, " Staff\u00A0", "  " + StaffEmail.ToUpperInvariant() + " ", phone: " +962 79 ", specialization: "  "));
        await Put(HttpStatusCode.NoContent, "users/1", User(1, "Admin", AdminEmail, "Administrator"));
        await Put(HttpStatusCode.NoContent, "facility", Facility(2));
        await Put(HttpStatusCode.NoContent, "facility", Facility(2, " Plant ", "\nLine 1\nLine 2 ", " plant@example.com ", " "));
        await Put(HttpStatusCode.NoContent, "equipment/1", Equipment(1));
        await Put(HttpStatusCode.NoContent, "equipment/1", Equipment(1, " Pump ", "  "));

        Assert.Equal(events, await Events());
        Assert.Equal((2, 1, 2, 1), (await Version("USERS", id), await Version("USERS", 1), await Version("FACILITY", 1), await Version("EQUIPMENT", 1)));
        // The user stays signed in, and an editor holding the same version can still save.
        Assert.Equal(HttpStatusCode.OK, (await staff.GetAsync("/api/auth/me")).StatusCode);
        await Execute("DROP TRIGGER block_FACILITY; DROP TRIGGER block_events;");
        await Put(HttpStatusCode.NoContent, "facility", Facility(2, "Plant 2"));
        Assert.Equal(3, await Version("FACILITY", 1));
    }

    [Fact]
    public async Task UnchangedDataStillPassesEveryCheck()
    {
        var id = await Seed();
        using var staff = Client();
        await Login(staff, StaffEmail);
        using var anonymous = Client();
        var events = await Events();
        await BlockWrites();

        foreach (var (path, current, stale) in new (string, object, object)[] {
            ($"users/{id}", User(2, phone: "+962 79"), User(1, phone: "+962 79")),
            ("facility", Facility(2), Facility(1)), ("equipment/1", Equipment(1), Equipment(2)) })
        {
            await Put(HttpStatusCode.Conflict, path, stale);
            await Put(HttpStatusCode.Forbidden, path, current, staff);
            await Put(HttpStatusCode.Unauthorized, path, current, anonymous);
            await Put(HttpStatusCode.BadRequest, path, current, token: "bad");
        }
        await Put(HttpStatusCode.BadRequest, $"users/{id}", User(2, "\u200B"));
        await Put(HttpStatusCode.Conflict, $"users/{id}", User(2, email: AdminEmail));
        await Put(HttpStatusCode.BadRequest, "facility", Facility(2, email: "bad"));
        await Put(HttpStatusCode.BadRequest, "equipment/1", Equipment(1, category: " "));
        await Put(HttpStatusCode.NotFound, "equipment/9", Equipment(1));
        await Put(HttpStatusCode.BadRequest, "users/1", User(1, "Admin", AdminEmail, "Administrator", secret: password));
        Assert.Equal(events, await Events());
    }

    [Fact]
    public async Task EachChangedFieldAdvancesTheVersionOnce()
    {
        var id = await Seed();
        var before = (await Events()).Count;
        var version = 2;
        foreach (var next in new Func<int, object>[] { v => User(v, "Staff 2", phone: "+962 79"), v => User(v, "Staff 2", "new@example.invalid", phone: "+962 79"),
            v => User(v, "Staff 2", "new@example.invalid"), v => User(v, "Staff 2", "new@example.invalid", specialization: "Pumps") })
            await Put(HttpStatusCode.NoContent, $"users/{id}", next(version++));
        Assert.Equal(version, await Version("USERS", id));

        version = 2;
        foreach (var next in new Func<int, object>[] { v => Facility(v, "Plant 2"), v => Facility(v, "Plant 2", null), v => Facility(v, "Plant 2", null, null),
            v => Facility(v, "Plant 2", null, null, "1"), v => Facility(v, "Plant 2", null, null, "1", "Zarqa") })
            await Put(HttpStatusCode.NoContent, "facility", next(version++));
        Assert.Equal(version, await Version("FACILITY", 1));

        version = 1;
        var fields = new Dictionary<string, object?> { ["name"] = "Pump", ["status"] = "Operational", ["category"] = "Pumps", ["location"] = "Hall",
            ["installationDate"] = "2026-01-02" };
        foreach (var (key, value) in new (string, object?)[] { ("name", "Pump 2"), ("status", "OutOfService"), ("category", "Water"), ("location", "Yard"),
            ("installationDate", null), ("description", "Text"), ("manufacturer", "Maker"), ("model", "M1"), ("serialNumber", "S1") })
        {
            fields[key] = value;
            fields["expectedVersion"] = version++;
            await Put(HttpStatusCode.NoContent, "equipment/1", fields);
        }
        Assert.Equal(version, await Version("EQUIPMENT", 1));
        var events = (await Events()).Skip(before).ToList();
        Assert.Equal((4, 5, 9, 18), (events.Count(e => e == ActivityType.UserUpdated), events.Count(e => e == ActivityType.FacilityUpdated),
            events.Count(e => e == ActivityType.EquipmentUpdated), events.Count));
    }

    [Fact]
    public async Task PasswordAndRoleChangesStayEffectiveWithUnchangedDetails()
    {
        var id = await Seed();
        var before = (await Events()).Count;
        using var staff = Client();
        await Login(staff, StaffEmail);
        // Resetting to the same password is still a reset: it replaces the hash and ends every session.
        await Put(HttpStatusCode.NoContent, $"users/{id}", User(2, phone: "+962 79", secret: password));
        Assert.Equal(HttpStatusCode.Unauthorized, (await staff.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(3, await Version("USERS", id));
        await Login(staff, StaffEmail);
        await Put(HttpStatusCode.NoContent, $"users/{id}", User(3, role: "Supervisor", phone: "+962 79"));
        Assert.Equal(HttpStatusCode.Unauthorized, (await staff.GetAsync("/api/auth/me")).StatusCode);
        await Put(HttpStatusCode.NoContent, $"users/{id}", User(4, "Staff 2", role: "Technician", phone: "+962 79", secret: password));
        Assert.Equal(5, await Version("USERS", id));
        Assert.Equal(new[] { ActivityType.PasswordReset, ActivityType.RoleChanged, ActivityType.RoleChanged, ActivityType.PasswordReset, ActivityType.UserUpdated },
            (await Events()).Skip(before));
    }

    [Fact]
    public async Task AnUnchangedSaveDoesNotBlockACompetingEdit()
    {
        await Seed();
        using var other = Client();
        await Login(other);
        var results = await Task.WhenAll(Write(admin, "facility", Facility(2), HttpMethod.Put), Write(other, "facility", Facility(2, "Plant 2"), HttpMethod.Put));
        Assert.Equal(HttpStatusCode.NoContent, results[1].StatusCode);
        // The unchanged save either ran first or saw the newer version.
        Assert.Contains(results[0].StatusCode, new[] { HttpStatusCode.NoContent, HttpStatusCode.Conflict });
        Assert.Equal("Plant 2", (await admin.GetFromJsonAsync<JsonElement>("/api/facility")).GetProperty("name").GetString());
        Assert.Equal(3, await Version("FACILITY", 1));
    }
}
