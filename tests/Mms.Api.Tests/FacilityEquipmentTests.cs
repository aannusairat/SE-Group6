using System.Net;
using System.Net.Http.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Mms.Api.Data;
using Mms.Api.Dtos;
using Xunit;

namespace Mms.Api.Tests;

public sealed class FacilityEquipmentTests : MmsApiTest
{
    private static object Registration(string status = "Operational") =>
        new { name = "Pump", status, description = "Cooling circuit", category = "Pumps", location = "Amman" };

    private static readonly object Facility = new { name = "Workshop", location = "Amman", expectedVersion = 1 };
    private static readonly object Update = new { name = "Pump 2", status = "UnderMaintenance", expectedVersion = 1, category = "Pumps", location = "Amman" };

    [Theory]
    [InlineData("\u200B")]
    [InlineData("P-\u200B01")]
    [InlineData("P-01\u202E")]
    [InlineData("P-01\uFEFF")]
    [InlineData("\u0301")]
    [InlineData("P-01\u034F")]
    [InlineData("\u2800")]
    [InlineData("P-01\uFE0F")]
    public async Task RegistrationRejectsClientAssetTags(string tag)
    {
        await Login(admin);
        using var response = await Write(admin, "equipment", new { assetTag = tag, name = "Pump", status = "Operational", category = "Pumps", location = "Amman" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(((await admin.GetFromJsonAsync<PageResult<EquipmentSummary>>("/api/equipment"))!.Items)!);
    }

    [Theory]
    [InlineData("مضخة-١٢")]
    [InlineData("مُضخّة-02")]
    [InlineData("機器-三")]
    [InlineData("Cafe\u0301-4")]
    public async Task LegacyMultilingualTagsRemainImmutable(string tag)
    {
        await Login(admin);
        await using var scope = host.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<MmsDbContext>();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO EQUIPMENT (facility_id, asset_tag, name, status) VALUES (1, {tag}, 'Pump', 'Operational')
            """);
        Assert.Equal(HttpStatusCode.NoContent, (await Write(admin, "equipment/1", Update, HttpMethod.Put)).StatusCode);
        var item = await admin.GetFromJsonAsync<EquipmentResponse>("/api/equipment/1");
        Assert.Equal(tag, item!.AssetTag);
        Assert.Null(item.RegisteredAt);
    }

    [Fact]
    public async Task FacilityIsUpdatedInPlaceAndCannotBeCreated()
    {
        await Login(admin);
        var original = await admin.GetFromJsonAsync<FacilityResponse>("/api/facility");
        Assert.Equal(1, original!.FacilityId);
        using var create = await Write(admin, "facility", Facility);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, create.StatusCode);
        using var save = await Write(admin, "facility", Facility, HttpMethod.Put);
        Assert.Equal(HttpStatusCode.NoContent, save.StatusCode);
        Assert.Equal(new FacilityResponse(1, "Workshop", "Amman", 2, null, null, null),
            await admin.GetFromJsonAsync<FacilityResponse>("/api/facility"));
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/health")).StatusCode);
    }

    [Theory]
    [InlineData("Operational")]
    [InlineData("UnderMaintenance")]
    [InlineData("OutOfService")]
    public async Task RegisterListReadAndUpdateEquipment(string status)
    {
        await Login(admin);
        Assert.Empty(((await admin.GetFromJsonAsync<PageResult<EquipmentSummary>>("/api/equipment"))!.Items)!);
        using var register = await Write(admin, "equipment", Registration(status));
        Assert.Equal(HttpStatusCode.OK, register.StatusCode);
        var item = Assert.Single(((await admin.GetFromJsonAsync<PageResult<EquipmentSummary>>("/api/equipment"))!.Items)!);
        Assert.Equal(new EquipmentSummary(item.EquipmentId, "EQP-000001", "Pump", status, 1, "Amman"), item);
        var path = $"equipment/{item.EquipmentId}";
        Assert.Equal(new EquipmentResponse(item.EquipmentId, "EQP-000001", "Pump", "Cooling circuit", status, 1,
            "Pumps", null, null, null, null, "Amman", clock.Now.UtcDateTime),
            await admin.GetFromJsonAsync<EquipmentResponse>("/api/" + path));
        using var save = await Write(admin, path, Update, HttpMethod.Put);
        Assert.Equal(HttpStatusCode.NoContent, save.StatusCode);
        Assert.Equal(new EquipmentResponse(item.EquipmentId, "EQP-000001", "Pump 2", null, "UnderMaintenance", 2,
            "Pumps", null, null, null, null, "Amman", clock.Now.UtcDateTime),
            await admin.GetFromJsonAsync<EquipmentResponse>("/api/" + path));
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/api/equipment/999")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Write(admin, "equipment/999", Update, HttpMethod.Put)).StatusCode);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await admin.DeleteAsync("/api/" + path)).StatusCode);
    }

    [Fact]
    public async Task InvalidInputsAndOverpostingAreRejected()
    {
        await Login(admin);
        foreach (var body in new object[] {
            new { name = " ", location = "A" }, new { name = "A" },
            new { expectedVersion = 1, name = "A", location = "B", facilityId = 2 },
            new { expectedVersion = 1, name = "A", location = new string('x', 201) }
        })
            Assert.Equal(HttpStatusCode.BadRequest, (await Write(admin, "facility", body, HttpMethod.Put)).StatusCode);

        foreach (var body in new object[] {
            new { assetTag = " ", name = "Pump", status = "Operational", category = "Pumps", location = "Amman" }, Registration(status: "0"),
            Registration(status: "Broken"), Registration(status: "operational"),
            new { name = "Pump", status = "Operational" }, new { name = "Pump", category = "Pumps", location = "Amman" },
            new { name = "", status = "Operational", category = "Pumps", location = "Amman" },
            new { name = "Pump", status = 1, category = "Pumps", location = "Amman" },
            new { name = "Pump", status = "Operational", category = "Pumps", location = "Amman", facilityId = 2 },
            new { name = "Pump", status = "Operational", category = "Pumps", location = "Amman", description = new string('x', 2001) }
        })
            Assert.Equal(HttpStatusCode.BadRequest, (await Write(admin, "equipment", body)).StatusCode);

        await Write(admin, "equipment", Registration());
        foreach (var body in new object[] {
            new { assetTag = "NEW", name = "Pump", status = "Operational", expectedVersion = 1, category = "Pumps", location = "Amman" }, new { name = "Pump", status = "Invalid" },
            new { name = "Pump", status = "Operational", equipmentId = 2 }
        })
            Assert.Equal(HttpStatusCode.BadRequest, (await Write(admin, "equipment/1", body, HttpMethod.Put)).StatusCode);
        Assert.Equal("EQP-000001", (await admin.GetFromJsonAsync<EquipmentResponse>("/api/equipment/1"))!.AssetTag);
    }

    [Fact]
    public async Task ConcurrentRegistrationsGenerateDifferentTags()
    {
        await Login(admin);
        using var second = Client();
        await Login(second);
        var results = await Task.WhenAll(Write(admin, "equipment", Registration()), Write(second, "equipment", Registration()));
        Assert.All(results, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        var items = (await admin.GetFromJsonAsync<PageResult<EquipmentSummary>>("/api/equipment"))!.Items;
        Assert.Equal(new[] { "EQP-000001", "EQP-000002" }, items.Select(item => item.AssetTag));
    }

    private static async Task AssertDeniedWrites(HttpClient client, HttpStatusCode expected)
    {
        Assert.Equal(expected, (await Write(client, "facility", Facility, HttpMethod.Put)).StatusCode);
        Assert.Equal(expected, (await Write(client, "equipment", Registration())).StatusCode);
        Assert.Equal(expected, (await Write(client, "equipment/1", Update, HttpMethod.Put)).StatusCode);
    }

    [Theory]
    [InlineData("Supervisor")]
    [InlineData("Technician")]
    public async Task StaffCanOnlyReadEquipment(string role)
    {
        await Login(admin);
        await Write(admin, "equipment", Registration());
        var id = await AddStaff(role);
        using var staff = Client();
        await Login(staff, StaffEmail);
        Assert.Equal(HttpStatusCode.Forbidden, (await staff.GetAsync("/api/facility")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await staff.GetAsync("/api/equipment")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await staff.GetAsync("/api/equipment/1")).StatusCode);
        await AssertDeniedWrites(staff, HttpStatusCode.Forbidden);
        await Write(admin, $"users/{id}/deactivate", new { expectedVersion = 1 });
        Assert.Equal(HttpStatusCode.Unauthorized, (await staff.GetAsync("/api/equipment")).StatusCode);
        await AssertDeniedWrites(staff, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task AnonymousAndMissingCsrfRequestsAreRejected()
    {
        foreach (var path in new[] { "facility", "equipment", "equipment/1" })
            Assert.Equal(HttpStatusCode.Unauthorized, (await admin.GetAsync("/api/" + path)).StatusCode);
        await AssertDeniedWrites(admin, HttpStatusCode.Unauthorized);
        await Login(admin);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync("/api/facility", Facility)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/equipment", Registration())).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync("/api/equipment/1", Update)).StatusCode);
    }

    [Fact]
    public async Task UpgradePreservesExistingRowsAndChecksDatabaseConstraints()
    {
        await using var scope = host.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<MmsDbContext>();
        await db.Database.MigrateAsync("AddUsers");
        await db.Database.ExecuteSqlRawAsync("UPDATE FACILITY SET name = 'Original'");
        await db.Database.MigrateAsync();
        await db.Database.MigrateAsync();
        Assert.Equal("Original", (await db.Facilities.SingleAsync()).Name);
        Assert.Equal(AdminEmail, (await db.Users.SingleAsync()).Email);
        await Login(admin);
        await Write(admin, "equipment", Registration());
        Assert.Equal(1, (await db.Equipment.SingleAsync()).FacilityId);
        foreach (var sql in new[] {
            "UPDATE EQUIPMENT SET status = 'Invalid'", "UPDATE EQUIPMENT SET facility_id = 2",
            "UPDATE EQUIPMENT SET name = ' '", "UPDATE EQUIPMENT SET asset_tag = ''",
            "INSERT INTO EQUIPMENT (facility_id, asset_tag, name, status) VALUES (1, 'eqp-000001', 'Pump', 'Operational')"
        })
        {
            var error = await Assert.ThrowsAsync<SqliteException>(() => db.Database.ExecuteSqlRawAsync(sql));
            Assert.Equal(19, error.SqliteErrorCode);
        }
    }
}
