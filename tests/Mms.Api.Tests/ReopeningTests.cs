using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Mms.Api.Data;
using Mms.Api.Dtos;
using Mms.Api.Services;
using Xunit;

namespace Mms.Api.Tests;

public sealed class ReopeningTests : MmsApiTest
{
    private HttpClient technician = null!;
    private HttpClient supervisor = null!;

    private async Task<HttpClient> Staff(string email, string role)
    {
        Assert.Equal(HttpStatusCode.NoContent, (await Write(admin, "users", Account(email, role))).StatusCode);
        var client = Client();
        await Login(client, email);
        return client;
    }

    private async Task Seed()
    {
        await Login(admin);
        technician = await Staff(StaffEmail, "Technician");
        supervisor = await Staff("supervisor@example.invalid", "Supervisor");
        await Write(admin, "equipment", new { name = "Pump", status = "Operational", category = "Pumps", location = "Amman" });
        await Write(technician, "requests", new { submissionId = Guid.NewGuid(), equipmentId = 1, description = "Leak" });
    }

    private static Task<HttpResponseMessage> Approve(HttpClient client, int version, int cycle) =>
        Write(client, "requests/1/approve", new { expectedVersion = version, expectedCycle = cycle });

    private static Task<HttpResponseMessage> Reject(HttpClient client, int version, int cycle, string reason = "Duplicate") =>
        Write(client, "requests/1/reject", new { expectedVersion = version, expectedCycle = cycle, reason });

    private static Task<HttpResponseMessage> Reopen(HttpClient client, int version, int cycle, string reason = "New evidence", bool confirmed = true) =>
        Write(client, "requests/1/reopen", new { expectedVersion = version, expectedCycle = cycle, reason, confirmed });

    private static async Task Ok(Task<HttpResponseMessage> action) =>
        Assert.Equal(HttpStatusCode.NoContent, (await action).StatusCode);

    private static async Task Conflict(Task<HttpResponseMessage> action, string type)
    {
        using var response = await action;
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains(type, await response.Content.ReadAsStringAsync());
    }

    private static async Task<RequestResponse> Detail(HttpClient client) =>
        (await client.GetFromJsonAsync<RequestResponse>("/api/requests/1"))!;

    private static async Task<List<RequestEvent>> History(HttpClient client, string query = "") =>
        (await client.GetFromJsonAsync<PageResult<RequestEvent>>("/api/requests/1/history" + query))!.Items;

    [Fact]
    public async Task ReopeningKeepsHistoryAndMeasuresEachCycle()
    {
        await Seed();
        var original = await Detail(technician);
        Assert.Null(original.FirstResponseSeconds);
        Assert.Empty(await History(technician));

        clock.Now += TimeSpan.FromMinutes(10);
        await Ok(Reject(supervisor, 1, 1));
        clock.Now += TimeSpan.FromMinutes(5);
        await Ok(Reopen(supervisor, 2, 1, "  New evidence  "));
        var pending = await Detail(technician);
        Assert.Equal(original with { Version = 3, ReviewCycle = 2, FirstRespondedAt = pending.FirstRespondedAt }, pending);
        Assert.Equal(600, pending.FirstResponseSeconds);

        clock.Now += TimeSpan.FromMinutes(3);
        await Ok(Approve(supervisor, 3, 2));
        clock.Now += TimeSpan.FromMinutes(1);
        await Ok(Reopen(supervisor, 4, 2, "Wrong asset"));
        clock.Now += TimeSpan.FromMinutes(7);
        await Ok(Reject(supervisor, 5, 3, "Not needed"));

        var item = await Detail(supervisor);
        Assert.Equal(("Rejected", "Not needed", 6, 3), (item.Status, item.RejectionReason, item.Version, item.ReviewCycle));
        Assert.Equal(600, item.FirstResponseSeconds);
        Assert.Equal(clock.Now.UtcDateTime, item.RespondedAt);
        var history = await History(technician);
        Assert.Equal(new (string, int, string?, double?)[] {
            ("RequestRejected", 1, "Duplicate", 600), ("RequestReopened", 2, "New evidence", null),
            ("RequestApproved", 2, null, 180), ("RequestReopened", 3, "Wrong asset", null),
            ("RequestRejected", 3, "Not needed", 420) },
            history.Select(e => (e.EventType, e.ReviewCycle, e.Reason, e.ResponseSeconds)));
        Assert.All(history, e => { Assert.Equal("Staff", e.ActorName); Assert.Equal(DateTimeKind.Utc, e.OccurredAt.Kind); });
        // Cycle durations do not depend on the page that holds the reopening.
        Assert.Equal(history[2], Assert.Single(await History(supervisor, "?pageSize=1&page=3")));
        var listed = Assert.Single((await supervisor.GetFromJsonAsync<PageResult<RequestSummary>>("/api/requests"))!.Items);
        Assert.Equal((item.RespondedAt, item.RejectionReason), (listed.RespondedAt, listed.RejectionReason));
    }

    [Fact]
    public async Task ReopeningRequiresADecidedRequestReasonAndConfirmation()
    {
        await Seed();
        await Conflict(Reopen(supervisor, 1, 1), "urn:mms:request-pending");
        await Ok(Approve(supervisor, 1, 1));
        var decided = await Detail(technician);

        foreach (var reason in new[] { "", " \t\n", "\u200B", "Bad\0", new string('x', 2001) })
            Assert.Equal(HttpStatusCode.BadRequest, (await Reopen(supervisor, 2, 1, reason)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Reopen(supervisor, 2, 1, confirmed: false)).StatusCode);
        foreach (var body in new object[] { new { expectedVersion = 2, expectedCycle = 1, reason = "Why" },
            new { expectedVersion = 2, expectedCycle = 1, confirmed = true },
            new { expectedVersion = 2, expectedCycle = 1, reason = "Why", confirmed = true, description = "Changed" } })
            Assert.Equal(HttpStatusCode.BadRequest, (await Write(supervisor, "requests/1/reopen", body)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await supervisor.PostAsJsonAsync("/api/requests/1/reopen",
            new { expectedVersion = 2, expectedCycle = 1, reason = "Why", confirmed = true })).StatusCode);

        await Conflict(Reopen(supervisor, 1, 1), "urn:mms:stale-version");
        await Conflict(Reopen(supervisor, 2, 2), "urn:mms:stale-version");
        await Conflict(Reject(supervisor, 2, 1), "urn:mms:request-reviewed");
        Assert.Equal(HttpStatusCode.NotFound, (await Write(supervisor, "requests/9/reopen",
            new { expectedVersion = 1, expectedCycle = 1, reason = "Why", confirmed = true })).StatusCode);
        foreach (var client in new[] { admin, technician })
            Assert.Equal(HttpStatusCode.Forbidden, (await Reopen(client, 2, 1)).StatusCode);
        using var anonymous = Client();
        Assert.Equal(HttpStatusCode.Unauthorized, (await Reopen(anonymous, 2, 1)).StatusCode);

        Assert.Equal(decided, await Detail(technician));
        Assert.Single(await History(technician));
        await Ok(Reopen(supervisor, 2, 1));
        await Conflict(Reopen(supervisor, 2, 1), "urn:mms:stale-version");
        await Conflict(Reopen(supervisor, 3, 2), "urn:mms:request-pending");
        await Conflict(Approve(supervisor, 3, 1), "urn:mms:stale-version");
    }

    [Fact]
    public async Task HistoryFollowsRequestVisibility()
    {
        await Seed();
        await Ok(Reject(supervisor, 1, 1));
        using var other = await Staff("other@example.invalid", "Technician");
        using var anonymous = Client();
        const string path = "/api/requests/1/history";
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await supervisor.GetAsync("/api/requests/9/history")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await supervisor.GetAsync(path + "?pageSize=101")).StatusCode);
        Assert.Equal(await supervisor.GetStringAsync(path), await technician.GetStringAsync(path));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CompetingTransitionsStoreOneEvent(bool pending)
    {
        await Seed();
        using var second = await Staff("second@example.invalid", "Supervisor");
        await Ok(Approve(supervisor, 1, 1));
        if (pending)
            await Ok(Reopen(supervisor, 2, 1));
        // A stale repeated reopening competes with a decision on the new cycle.
        var results = await Task.WhenAll(pending ? Approve(supervisor, 3, 2) : Reopen(supervisor, 2, 1),
            pending ? Reject(second, 3, 2) : Reopen(second, 2, 1),
            Reopen(second, pending ? 2 : 1, 1));
        Assert.Single(results, r => r.StatusCode == HttpStatusCode.NoContent);
        Assert.Equal(2, results.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(pending ? 3 : 2, (await History(supervisor)).Count);
        var item = await Detail(supervisor);
        Assert.Equal((pending ? 4 : 3, 2), (item.Version, item.ReviewCycle));
    }

    [Fact]
    public async Task AnActionBeforeThePreviousEventIsRefused()
    {
        await Seed();
        clock.Now += TimeSpan.FromMinutes(10);
        await Ok(Reject(supervisor, 1, 1));
        // The clock is behind the last event but still after submission.
        clock.Now -= TimeSpan.FromMinutes(1);
        await Conflict(Reopen(supervisor, 2, 1), "urn:mms:server-clock");
        Assert.Equal("Rejected", (await Detail(supervisor)).Status);
        clock.Now += TimeSpan.FromMinutes(2);
        await Ok(Reopen(supervisor, 2, 1));
        clock.Now -= TimeSpan.FromSeconds(30);
        await Conflict(Approve(supervisor, 3, 2), "urn:mms:server-clock");
        Assert.Equal(2, (await History(supervisor)).Count);
    }

    [Fact]
    public async Task ServicesCheckRolesWithoutTheController()
    {
        await Seed();
        await Ok(Reject(supervisor, 1, 1));
        await using var scope = host.Services.CreateAsyncScope();
        var auth = scope.ServiceProvider.GetRequiredService<AuthService>();
        var requests = scope.ServiceProvider.GetRequiredService<MaintenanceService>();
        var administration = scope.ServiceProvider.GetRequiredService<AdministrationService>();
        foreach (var email in new[] { AdminEmail, StaffEmail, "supervisor@example.invalid" })
        {
            var actor = (await auth.LoginAsync(email, password, new ClaimsPrincipal(), default))!;
            Assert.Equal(email == AdminEmail, await administration.ListActivityAsync(actor, new ActivityQuery(), default) != null);
            Assert.Equal(email != AdminEmail, await requests.DecisionHistoryAsync(actor, 1, new PageQuery(), default) != null);
            Assert.Equal(email != AdminEmail, await requests.GetAsync(actor, 1, default) != null);
            if (!email.StartsWith("supervisor"))
                Assert.Equal(RequestResult.Unauthorized, await requests.ReopenAsync(actor, 1, 2, 1, "Why", default));
        }
        Assert.Single(await History(supervisor));
    }

    [Fact]
    public async Task ReplayedSubmissionKeepsTheReopenedRequest()
    {
        await Seed();
        var body = new { submissionId = Guid.NewGuid(), equipmentId = 1, description = "Noise" };
        using var first = await Write(technician, "requests", body);
        var expected = new { expectedVersion = 1, expectedCycle = 1, reason = "Why" };
        await Ok(Write(supervisor, "requests/2/reject", expected));
        await Ok(Write(supervisor, "requests/2/reopen", new { expectedVersion = 2, expectedCycle = 1, reason = "Why", confirmed = true }));
        using var replay = await Write(technician, "requests", body);
        Assert.Equal(await first.Content.ReadAsStringAsync(), await replay.Content.ReadAsStringAsync());
        await using var scope = host.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<MmsDbContext>();
        Assert.Equal(2, await db.MaintenanceRequests.CountAsync());
        Assert.Equal(2, await db.ActivityLogs.CountAsync(a => a.RequestId == 2));
    }
}
