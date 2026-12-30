using System.Net;
using System.Net.Http.Json;
using Mms.Api.Dtos;
using Xunit;

namespace Mms.Api.Tests;

public sealed class ListSupportTests : MmsApiTest
{
    private static object Equipment(string name, string status = "Operational", string category = "Pumps", string location = "Amman") =>
        new { name, status, category, location };

    [Fact]
    public async Task EveryPageReportsTheFilteredTotal()
    {
        await Login(admin);
        for (var index = 1; index <= 7; index++)
            await Write(admin, "equipment", Equipment("Pump " + index, index > 5 ? "OutOfService" : "Operational"));

        async Task<PageResult<EquipmentSummary>> List(string query) =>
            (await admin.GetFromJsonAsync<PageResult<EquipmentSummary>>("/api/equipment?" + query))!;

        // First, middle, exactly full last, partial last and beyond the last page.
        foreach (var (query, items, total, hasNext) in new[]
        {
            ("pageSize=3", 3, 7, true), ("pageSize=3&page=2", 3, 7, true), ("pageSize=3&page=3", 1, 7, false),
            ("pageSize=7", 7, 7, false), ("pageSize=3&page=9", 0, 7, false), ("", 7, 7, false),
            ("pageSize=1&status=OutOfService", 1, 2, true), ("pageSize=2&search=Pump&status=Operational", 2, 5, true),
            ("search=Missing", 0, 0, false), ("search=Missing&page=2", 0, 0, false)
        })
        {
            var page = await List(query);
            Assert.Equal((items, total, hasNext), (page.Items.Count, page.TotalCount, page.HasNext));
        }
        Assert.Equal("Amman", (await List("pageSize=1")).Items[0].Location);

        var activity = await admin.GetFromJsonAsync<PageResult<ActivityResponse>>("/api/activity?pageSize=2&eventType=EquipmentRegistered");
        Assert.Equal((2, 7), (activity!.Items.Count, activity.TotalCount));
    }

    [Fact]
    public async Task EveryListSearchIgnoresLetterCaseAndStaysLiteral()
    {
        await Login(admin);
        await AddStaff();
        await Write(admin, "users", new { fullName = "Rana Haddad", email = "rana@example.invalid", role = "Supervisor", password });
        await Write(admin, "users", new { fullName = "Omar_50% مضخة", email = "omar@example.invalid", role = "Technician", password });
        await Write(admin, "equipment", Equipment("Main Pump"));
        await Write(admin, "equipment", Equipment("spare pump", "OutOfService"));
        await Write(admin, "equipment", Equipment(@"50%_Mixer\A مضخة"));
        await Write(admin, "users", new { fullName = "Samir Aziz", email = "second@example.invalid", role = "Administrator", password });
        using var staff = Client();
        using var other = Client();
        using var supervisor = Client();
        using var secondAdmin = Client();
        await Login(secondAdmin, "second@example.invalid");
        await Write(secondAdmin, "facility", new { expectedVersion = 1, name = "North Plant", location = "Zarqa" }, HttpMethod.Put);
        await Login(staff, StaffEmail);
        await Login(other, "omar@example.invalid");
        await Login(supervisor, "rana@example.invalid");
        await Write(staff, "requests", new { equipmentId = 1, submissionId = Guid.NewGuid(), description = "Oil LEAK" });
        await Write(other, "requests", new { equipmentId = 2, submissionId = Guid.NewGuid(), description = "oil leak" });
        await Write(supervisor, "requests/1/approve", new { expectedVersion = 1, expectedCycle = 1 });

        static async Task<int> Count<T>(HttpClient client, string path, string search)
        {
            var page = await client.GetFromJsonAsync<PageResult<T>>($"/api/{path}={Uri.EscapeDataString(search)}&pageSize=1");
            Assert.Equal(page!.TotalCount > 0 ? 1 : 0, page.Items.Count);
            Assert.Equal(page.TotalCount > 1, page.HasNext);
            return page.TotalCount;
        }

        // Every searched field, in the opposite letter case.
        foreach (var (search, total) in new[] { ("PUMP", 2), ("pump", 2), ("eqp-000001", 1), ("مضخة", 1), ("%", 1), ("_", 1), (@"\", 1), ("PUM_", 0) })
            Assert.Equal(total, await Count<EquipmentSummary>(admin, "equipment?search", search));
        Assert.Equal(1, await Count<EquipmentSummary>(staff, "equipment?status=OutOfService&search", "PUMP"));

        foreach (var (search, total) in new[] { ("RANA", 1), ("haddad", 1), ("OMAR@EXAMPLE", 1), ("مضخة", 1), ("%", 1), ("R%A", 0) })
            Assert.Equal(total, await Count<UserResponse>(admin, "users?search", search));
        Assert.Equal(0, await Count<UserResponse>(admin, "users?role=Technician&search", "RANA"));

        foreach (var (search, total) in new[] { ("OIL leak", 2), ("main pump", 1), ("eqp-000002", 1), ("OMAR_50%", 1), ("%", 1), ("O_L", 0) })
            Assert.Equal(total, await Count<RequestSummary>(supervisor, "requests?search", search));
        Assert.Equal(1, await Count<RequestSummary>(supervisor, "requests?status=Approved&search", "oil"));
        // Search never widens what a technician may read.
        Assert.Equal(1, await Count<RequestSummary>(staff, "requests?search", "OIL"));
        Assert.Equal(0, await Count<RequestSummary>(staff, "requests?search", "OMAR"));

        foreach (var (search, total) in new[] { ("MAIN PUMP", 1), ("eqp-", 3), ("RANA HADDAD", 1), ("OMAR@", 1), ("%_mixer", 1), ("NORTH plant", 1), ("E_P", 0) })
            Assert.Equal(total, await Count<ActivityResponse>(admin, "activity?search", search));
        Assert.Equal(1, await Count<ActivityResponse>(admin, "activity?actor", "SAMIR aziz"));
        Assert.Equal(3, await Count<ActivityResponse>(admin, "activity?eventType=EquipmentRegistered&actor", AdminEmail.ToUpperInvariant()));
        Assert.Equal(0, await Count<ActivityResponse>(admin, "activity?actor", "%"));
        Assert.Equal(HttpStatusCode.Forbidden, (await supervisor.GetAsync("/api/activity?search=PUMP")).StatusCode);
    }

    [Fact]
    public async Task PickerAndSuggestionsStayBounded()
    {
        await Login(admin);
        for (var index = 10; index <= 30; index++)
            await Write(admin, "equipment", Equipment("Pump " + index, category: "Type " + index));

        var options = await admin.GetFromJsonAsync<PageResult<EquipmentOption>>("/api/equipment/options?pageSize=20&search=pump");
        Assert.Equal((20, 21, true), (options!.Items.Count, options.TotalCount, options.HasNext));
        var suggestions = await admin.GetFromJsonAsync<List<string>>("/api/equipment/suggestions?field=category");
        Assert.Equal(Enumerable.Range(10, 20).Select(index => "Type " + index), suggestions!);
        Assert.Equal(["Type 30"], (await admin.GetFromJsonAsync<List<string>>("/api/equipment/suggestions?field=category&search=30"))!);
    }

    [Fact]
    public async Task CountsMatchTheRecordsEachRoleMayRead()
    {
        await Login(admin);
        await AddStaff();
        await Write(admin, "users", Account("other@example.invalid"));
        await Write(admin, "users", Account("boss@example.invalid", "Supervisor"));
        await Write(admin, "equipment", Equipment("Pump"));
        await Write(admin, "equipment", Equipment("Press", "UnderMaintenance"));
        using var owner = Client();
        using var other = Client();
        using var supervisor = Client();
        await Login(owner, StaffEmail);
        await Login(other, "other@example.invalid");
        await Login(supervisor, "boss@example.invalid");
        foreach (var client in new[] { owner, owner, owner, other })
            await Write(client, "requests", new { equipmentId = 1, submissionId = Guid.NewGuid(), description = "Leak" });
        await Write(supervisor, "requests/1/approve", new { expectedVersion = 1, expectedCycle = 1 });
        await Write(supervisor, "requests/2/reject", new { expectedVersion = 1, expectedCycle = 1, reason = "Duplicate" });

        Assert.Equal(new RequestCounts(3, 1, 1, 1), await owner.GetFromJsonAsync<RequestCounts>("/api/requests/summary"));
        Assert.Equal(new RequestCounts(1, 1, 0, 0), await other.GetFromJsonAsync<RequestCounts>("/api/requests/summary"));
        Assert.Equal(new RequestCounts(4, 2, 1, 1), await supervisor.GetFromJsonAsync<RequestCounts>("/api/requests/summary"));
        foreach (var client in new[] { admin, owner, supervisor })
            Assert.Equal(new EquipmentCounts(2, 1, 1, 0), await client.GetFromJsonAsync<EquipmentCounts>("/api/equipment/summary"));

        await Write(admin, "users/3/deactivate", new { expectedVersion = 1 });
        Assert.Equal(new UserCounts(4, 3, 1), await admin.GetFromJsonAsync<UserCounts>("/api/users/summary"));
        Assert.Equal(HttpStatusCode.Unauthorized, (await other.GetAsync("/api/requests/summary")).StatusCode);
    }

    [Fact]
    public async Task SupportingReadsKeepTheRoleLimits()
    {
        await Login(admin);
        await AddStaff();
        await Write(admin, "users", Account("boss@example.invalid", "Supervisor"));
        using var staff = Client();
        using var supervisor = Client();
        using var anonymous = Client();
        await Login(staff, StaffEmail);
        await Login(supervisor, "boss@example.invalid");

        foreach (var path in new[] { "users/summary", "equipment/summary", "equipment/options", "equipment/suggestions?field=category", "requests/summary" })
            Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/" + path)).StatusCode);
        foreach (var client in new[] { staff, supervisor })
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/users/summary")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/equipment/suggestions?field=category")).StatusCode);
            using var options = await client.GetAsync("/api/equipment/options");
            Assert.Equal(HttpStatusCode.OK, options.StatusCode);
            Assert.True(options.Headers.CacheControl?.NoStore);
        }
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.GetAsync("/api/requests/summary")).StatusCode);
    }

    [Fact]
    public async Task SuggestionsAreDistinctLiteralAndIgnoreCase()
    {
        await Login(admin);
        await Write(admin, "equipment", Equipment("Main Pump", category: "Pumps", location: "Hall 1"));
        await Write(admin, "equipment", Equipment("Spare pump", category: "Pumps", location: "Hall_2"));
        await Write(admin, "equipment", Equipment("50% mixer", category: "المضخات", location: @"Yard\North"));

        async Task<List<string>> Suggest(string field, string search) =>
            (await admin.GetFromJsonAsync<List<string>>($"/api/equipment/suggestions?field={field}&search={Uri.EscapeDataString(search)}"))!;
        async Task<string[]> Options(string search) =>
            (await admin.GetFromJsonAsync<PageResult<EquipmentOption>>("/api/equipment/options?search=" + Uri.EscapeDataString(search)))!
                .Items.Select(o => o.Name).ToArray();

        Assert.Equal(["Pumps", "المضخات"], await Suggest("category", ""));
        Assert.Equal(["Pumps"], await Suggest("category", " pUMP "));
        Assert.Equal(["المضخات"], await Suggest("category", "مضخ"));
        Assert.Equal(["Hall 1", "Hall_2"], await Suggest("location", "hall"));
        // Wildcards and the escape character match themselves only.
        Assert.Equal(["Hall_2"], await Suggest("location", "l_"));
        Assert.Equal([@"Yard\North"], await Suggest("location", @"\"));
        Assert.Equal(["50% mixer"], await Options("%"));
        Assert.Equal(["Main Pump", "Spare pump"], await Options("PUMP"));
        Assert.Equal(["Spare pump"], await Options("eqp-000002"));

        foreach (var query in new[] { "", "?field=name", "?field=Category", "?field=category&search=" + new string('a', 201) })
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync("/api/equipment/suggestions" + query)).StatusCode);
    }
}
