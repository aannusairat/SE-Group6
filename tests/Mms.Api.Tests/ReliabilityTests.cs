using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using System.Data.Common;
using Microsoft.Extensions.DependencyInjection;
using Mms.Api.Data;
using Mms.Api.Dtos;
using Mms.Api.Services;
using Xunit;

namespace Mms.Api.Tests;

public sealed class ReliabilityTests : MmsApiTest
{
    [Theory]
    [InlineData("\u200B\u2060")]
    [InlineData(" \u0301\u064E ")]
    [InlineData("\u2800")]
    [InlineData("\u3164")]
    public async Task InvisibleLabelsFailAtTheHttpBoundary(string name)
    {
        await Login(admin);
        var account = new { fullName = name, email = StaffEmail, role = "Technician", password };
        Assert.Equal(HttpStatusCode.BadRequest, (await Write(admin, "users", account)).StatusCode);
        var asset = new { name, category = "Pumps", location = "Amman", status = "Operational" };
        Assert.Equal(HttpStatusCode.BadRequest, (await Write(admin, "equipment", asset)).StatusCode);
        var facility = new { name = "Plant", location = name, expectedVersion = 1 };
        Assert.Equal(HttpStatusCode.BadRequest, (await Write(admin, "facility", facility, HttpMethod.Put)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Write(admin, "facility",
            new { name, location = "Amman", expectedVersion = 1 }, HttpMethod.Put)).StatusCode);
        await AddStaff();
        await Write(admin, "equipment", asset with { name = "Pump" });
        Assert.Equal(HttpStatusCode.BadRequest, (await Write(admin, "users/2",
            new { fullName = name, email = StaffEmail, role = "Technician", expectedVersion = 1 }, HttpMethod.Put)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Write(admin, "equipment/1",
            new { name, status = "Operational", expectedVersion = 1, category = "Pumps", location = "Amman" }, HttpMethod.Put)).StatusCode);
    }

    [Fact]
    public async Task LabelLimitsApplyAfterTrimmingAndWritesRequirePositiveVersions()
    {
        await Login(admin);
        var name = new string('a', 150);
        var location = new string('ب', 200);
        var details = new { name = " " + name + " ", location = " " + location + " ", expectedVersion = 1 };
        Assert.Equal(HttpStatusCode.NoContent, (await Write(admin, "facility", details, HttpMethod.Put)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Write(admin, "facility",
            details with { name = name + "a", expectedVersion = 2 }, HttpMethod.Put)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Write(admin, "facility",
            details with { location = location + "ب", expectedVersion = 2 }, HttpMethod.Put)).StatusCode);
        foreach (var body in new object[] { new { name, location }, details with { expectedVersion = 0 },
            details with { expectedVersion = -1 }, new { name, location, expectedVersion = "2" } })
            Assert.Equal(HttpStatusCode.BadRequest, (await Write(admin, "facility", body, HttpMethod.Put)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Write(admin, "users/1/deactivate", new { })).StatusCode);
        Assert.Equal(2, (await admin.GetFromJsonAsync<FacilityResponse>("/api/facility"))!.Version);
    }

    [Fact]
    public async Task OptionalDescriptionAndEmailLimitsApplyAfterTrimming()
    {
        await Login(admin);
        var email = new string('a', 238) + "@example.invalid";
        var account = new { fullName = "Staff", email = " " + email + " ", role = "Technician", password };
        Assert.Equal(HttpStatusCode.NoContent, (await Write(admin, "users", account)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Write(admin, "users", account with { email = "b" + email })).StatusCode);
        var description = new string('a', 2000);
        var asset = new { name = "Pump", category = "Pumps", location = "Amman", status = "Operational", description = " " + description + " " };
        Assert.Equal(HttpStatusCode.OK, (await Write(admin, "equipment", asset)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Write(admin, "equipment",
            asset with { description = description + "a" })).StatusCode);
        Assert.Equal(description, (await admin.GetFromJsonAsync<EquipmentResponse>("/api/equipment/1"))!.Description);
    }

    [Fact]
    public void CapacityCannotDisplaceAThrottledAccount()
    {
        var attempts = new LoginAttempts(clock);
        for (var i = 0; i < 5; i++)
            Assert.True(attempts.Allow(AdminEmail));
        for (var i = 0; i < 10000; i++)
            attempts.Allow($"staff{i}@example.invalid");
        Assert.False(attempts.Allow(AdminEmail));
        Assert.False(attempts.Allow(StaffEmail));
        clock.Now += TimeSpan.FromSeconds(59);
        Assert.False(attempts.Allow(AdminEmail));
        clock.Now += TimeSpan.FromSeconds(1);
        Assert.True(attempts.Allow(StaffEmail));
        Assert.True(attempts.Allow(AdminEmail));
    }

    [Fact]
    public async Task LegitimateLoginRecoversAfterTheAccountWindow()
    {
        for (var i = 0; i < 5; i++)
        {
            var wrong = new { email = AdminEmail, password = Guid.NewGuid().ToString() };
            Assert.Equal(HttpStatusCode.Unauthorized, (await Write(admin, "auth/login", wrong)).StatusCode);
        }
        var correct = new { email = AdminEmail, password };
        Assert.Equal(HttpStatusCode.TooManyRequests, (await Write(admin, "auth/login", correct)).StatusCode);
        clock.Now += TimeSpan.FromMinutes(1);
        await Login(admin);
    }

    [Fact]
    public async Task MultilingualLabelsRetainCombiningMarksAndJoiners()
    {
        await Login(admin);
        const string label = "مُضخّة Cafe\u0301 👩‍🔧";
        var name = " " + label + " ";
        var account = new { fullName = name, email = StaffEmail, role = "Technician", password };
        Assert.Equal(HttpStatusCode.NoContent, (await Write(admin, "users", account)).StatusCode);
        var asset = new { name, category = "Pumps", location = "Amman", status = "Operational" };
        Assert.Equal(HttpStatusCode.OK, (await Write(admin, "equipment", asset)).StatusCode);
        var facility = new { name, location = name, expectedVersion = 1 };
        Assert.Equal(HttpStatusCode.NoContent, (await Write(admin, "facility", facility, HttpMethod.Put)).StatusCode);
        Assert.Equal(label, (await admin.GetFromJsonAsync<UserResponse>("/api/users/2"))!.FullName);
        Assert.Equal(label, (await admin.GetFromJsonAsync<EquipmentResponse>("/api/equipment/1"))!.Name);
        Assert.Equal(label, (await admin.GetFromJsonAsync<FacilityResponse>("/api/facility"))!.Location);
    }

    [Theory]
    [InlineData("facility")]
    [InlineData("equipment/1")]
    [InlineData("users/2")]
    public async Task ConcurrentEditsKeepOnlyTheWinner(string path)
    {
        await Login(admin);
        await AddStaff();
        await Write(admin, "equipment", new { name = "Pump", category = "Pumps", location = "Amman", status = "Operational" });
        using var other = Client();
        await Login(other);
        object Changes(string name, int expectedVersion = 1) => path switch
        {
            "facility" => new { name, location = "Amman", expectedVersion },
            "equipment/1" => new { name, status = "Operational", expectedVersion, category = "Pumps", location = "Amman" },
            _ => new { fullName = name, email = StaffEmail, role = "Technician", expectedVersion }
        };
        var results = await Task.WhenAll(Write(admin, path, Changes("First"), HttpMethod.Put),
            Write(other, path, Changes("Second"), HttpMethod.Put));
        var winner = Array.FindIndex(results, r => r.StatusCode == HttpStatusCode.NoContent);
        Assert.InRange(winner, 0, 1);
        Assert.Equal(HttpStatusCode.Conflict, results[1 - winner].StatusCode);
        Assert.Contains("urn:mms:stale-version", await results[1 - winner].Content.ReadAsStringAsync());
        var saved = await admin.GetFromJsonAsync<System.Text.Json.JsonElement>("/api/" + path);
        Assert.Equal(2, saved.GetProperty("version").GetInt32());
        Assert.Equal(winner == 0 ? "First" : "Second",
            saved.GetProperty(path == "users/2" ? "fullName" : "name").GetString());
        if (path == "users/2")
            Assert.Equal(HttpStatusCode.Conflict, (await Write(admin, path + "/deactivate", new { expectedVersion = 1 })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Write(admin, path, Changes("New", 2), HttpMethod.Put)).StatusCode);
    }

    [Fact]
    public async Task PagesAreBoundedAndOrderTiesById()
    {
        await Login(admin);
        await AddStaff();
        await Write(admin, "users", Account("other@example.invalid"));
        var first = await admin.GetFromJsonAsync<PageResult<UserResponse>>("/api/users?role=Technician&pageSize=1");
        var next = await admin.GetFromJsonAsync<PageResult<UserResponse>>("/api/users?role=Technician&pageSize=1&page=2");
        Assert.True(first!.HasNext);
        Assert.False(next!.HasNext);
        Assert.Equal(2, Assert.Single(first.Items).UserId);
        Assert.Equal(3, Assert.Single(next.Items).UserId);
        await Write(admin, "equipment", new { name = "Pump", category = "Pumps", location = "Amman", status = "Operational" });
        var list = await admin.GetFromJsonAsync<PageResult<EquipmentSummary>>("/api/equipment?search=EQP-000001&status=Operational");
        Assert.Equal("Pump", Assert.Single(list!.Items).Name);
        foreach (var query in new[] { "page=0", "page=2147483647", "pageSize=101", "pageSize=-1", "status=Unknown", "page=bad" })
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync("/api/equipment?" + query)).StatusCode);

        await using var scope = host.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<MmsDbContext>();
        var commands = new ReadCommands();
        var options = new DbContextOptionsBuilder<MmsDbContext>()
            .UseSqlite(db.Database.GetDbConnection()).AddInterceptors(commands).Options;
        await using var readDb = new MmsDbContext(options);
        var service = ActivatorUtilities.CreateInstance<AdministrationService>(scope.ServiceProvider, readDb);
        var rows = await service.ListAsync(new UserQuery(), default);
        Assert.Equal(3, rows.Items.Count);
        Assert.Empty(readDb.ChangeTracker.Entries());
        var sql = Assert.Single(commands.Sql);
        Assert.DoesNotContain("password_hash", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("LIMIT", sql);
        Assert.Contains("ORDER BY", sql);
    }

    private sealed class ReadCommands : DbCommandInterceptor
    {
        public List<string> Sql { get; } = [];

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            Sql.Add(command.CommandText);
            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }
    }
}
