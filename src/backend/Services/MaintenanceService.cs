using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Mms.Api.Data;
using Mms.Api.Domain;
using Mms.Api.Dtos;

namespace Mms.Api.Services;

public enum RequestResult { Saved, Unauthorized, Missing, AlreadyReviewed, AlreadyPending, Stale, ClockBehind, SubmissionConflict,
    NotApproved, OrderExists, TechnicianUnavailable }

public sealed record SubmissionResult(RequestResult Result, int? RequestId = null);

public sealed record OrderResult(RequestResult Result, int? WorkOrderId = null);

public sealed partial class MaintenanceService(MmsDbContext db, AuthService auth, TimeProvider clock)
{
    public async Task<PageResult<RequestSummary>?> ListAsync(ClaimsPrincipal actor, RequestQuery page,
        CancellationToken cancellationToken)
    {
        var user = await auth.AuthorizeAsync(actor, cancellationToken);
        if (user is null)
            return null;

        // Technicians reach work orders only through their own assignments (BR-12).
        var showOrder = user.Role == UserRole.Supervisor;
        var requests = VisibleTo(user);
        if (page.Status != null)
        {
            var status = Enum.Parse<RequestStatus>(page.Status);
            requests = requests.Where(r => r.Status == status);
        }

        var rows = from request in requests
                   join equipment in db.Equipment on request.EquipmentId equals equipment.EquipmentId
                   join technician in db.Users on request.SubmittedBy equals technician.UserId
                   from decision in Decisions().Where(d => d.RequestId == request.RequestId
                       && d.ReviewCycle == request.ReviewCycle).DefaultIfEmpty()
                   select new { request, equipment, technician.FullName, decision };
        if (SearchPattern.Contains(page.Search) is { } pattern)
            rows = rows.Where(x => EF.Functions.Like(x.request.Description, pattern, SearchPattern.Escape)
                || EF.Functions.Like(x.equipment.AssetTag, pattern, SearchPattern.Escape)
                || EF.Functions.Like(x.equipment.Name, pattern, SearchPattern.Escape)
                || EF.Functions.Like(x.FullName, pattern, SearchPattern.Escape));

        var summaries = rows.OrderByDescending(x => x.request.RequestId)
            .Select(x => new RequestSummary(x.request.RequestId, x.equipment.AssetTag, x.equipment.Name,
                x.equipment.Status.ToString(), x.FullName, x.request.Description, x.request.SubmittedAt,
                (DateTime?)x.decision!.OccurredAt, x.request.Status.ToString(), x.decision.Reason,
                x.request.Version, x.request.ReviewCycle,
                showOrder ? db.WorkOrders.Where(o => o.RequestId == x.request.RequestId)
                    .Select(o => (int?)o.WorkOrderId).SingleOrDefault() : null));
        return await page.ReadAsync(summaries, cancellationToken);
    }

    public async Task<RequestCounts?> CountAsync(ClaimsPrincipal actor, CancellationToken cancellationToken)
    {
        var user = await auth.AuthorizeAsync(actor, cancellationToken);
        if (user is null)
            return null;

        var counts = await VisibleTo(user).GroupBy(r => r.Status).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Key, g => g.Count, cancellationToken);
        return new(counts.Values.Sum(), counts.GetValueOrDefault(RequestStatus.Pending),
            counts.GetValueOrDefault(RequestStatus.Approved), counts.GetValueOrDefault(RequestStatus.Rejected));
    }

    public async Task<RequestResponse?> GetAsync(ClaimsPrincipal actor, int id, CancellationToken cancellationToken)
    {
        var user = await auth.AuthorizeAsync(actor, cancellationToken);
        if (user is null)
            return null;

        var showOrder = user.Role == UserRole.Supervisor;
        var details = from request in VisibleTo(user)
                      where request.RequestId == id
                      join equipment in db.Equipment on request.EquipmentId equals equipment.EquipmentId
                      join technician in db.Users on request.SubmittedBy equals technician.UserId
                      from decision in Decisions().Where(d => d.RequestId == request.RequestId
                          && d.ReviewCycle == request.ReviewCycle).DefaultIfEmpty()
                      from first in Decisions().Where(d => d.RequestId == request.RequestId
                          && d.ReviewCycle == 1).DefaultIfEmpty()
                      select new RequestResponse(request.RequestId, request.EquipmentId, equipment.AssetTag,
                          equipment.Name, equipment.Status.ToString(), request.SubmittedBy, technician.FullName,
                          (int?)decision!.ActorId, request.Description, request.SubmittedAt, (DateTime?)decision.OccurredAt,
                          request.Status.ToString(), decision.Reason, request.Version, request.ReviewCycle,
                          (DateTime?)first!.OccurredAt,
                          showOrder ? db.WorkOrders.Where(o => o.RequestId == request.RequestId)
                              .Select(o => (int?)o.WorkOrderId).SingleOrDefault() : null);
        return await details.SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<PageResult<RequestEvent>?> DecisionHistoryAsync(ClaimsPrincipal actor, int id, PageQuery page,
        CancellationToken cancellationToken)
    {
        var user = await auth.AuthorizeAsync(actor, cancellationToken);
        if (user is null || !await VisibleTo(user).AnyAsync(r => r.RequestId == id, cancellationToken))
            return null;

        var history = from entry in db.ActivityLogs.AsNoTracking()
                      where entry.RequestId == id
                      join request in VisibleTo(user) on entry.RequestId equals request.RequestId
                      join reviewer in db.Users on entry.ActorId equals reviewer.UserId
                      from opening in db.ActivityLogs.Where(o => o.RequestId == id
                          && o.ReviewCycle == entry.ReviewCycle && o.EventType == ActivityType.RequestReopened).DefaultIfEmpty()
                      orderby entry.OccurredAt, entry.ActivityId
                      select new RequestEvent(entry.ActivityId, entry.EventType.ToString(), reviewer.FullName,
                          entry.OccurredAt, entry.ReviewCycle!.Value, entry.Reason,
                          entry.EventType == ActivityType.RequestReopened ? null
                              : entry.ReviewCycle == 1 ? request.SubmittedAt : (DateTime?)opening!.OccurredAt);
        return await page.ReadAsync(history, cancellationToken);
    }

    private IQueryable<ActivityLog> Decisions() => db.ActivityLogs.Where(a =>
        a.EventType == ActivityType.RequestApproved || a.EventType == ActivityType.RequestRejected);

    private IQueryable<MaintenanceRequest> VisibleTo(ActiveUser user)
    {
        var requests = db.MaintenanceRequests.AsNoTracking();
        return user.Role switch
        {
            UserRole.Supervisor => requests,
            UserRole.Technician => requests.Where(r => r.SubmittedBy == user.UserId),
            _ => requests.Where(r => false)
        };
    }

    public async Task<SubmissionResult> SubmitAsync(ClaimsPrincipal actor, int equipmentId, Guid submissionId,
        string description, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var technician = await auth.AuthorizeAsync(actor, cancellationToken);
        if (technician?.Role != UserRole.Technician)
            return new(RequestResult.Unauthorized);

        var original = await db.MaintenanceRequests
            .Where(r => r.SubmittedBy == technician.UserId && r.SubmissionId == submissionId)
            .Select(r => new { r.RequestId, r.EquipmentId, r.Description })
            .SingleOrDefaultAsync(cancellationToken);
        if (original != null)
            return original.EquipmentId == equipmentId && original.Description == description.Trim()
                ? new(RequestResult.Saved, original.RequestId)
                : new(RequestResult.SubmissionConflict);

        if (!await db.Equipment.AnyAsync(e => e.EquipmentId == equipmentId, cancellationToken))
            return new(RequestResult.Missing);

        var request = MaintenanceRequest.Submit(technician, equipmentId, submissionId, description, clock.GetUtcNow().UtcDateTime);
        db.MaintenanceRequests.Add(request);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(RequestResult.Saved, request.RequestId);
    }

    public Task<RequestResult> RespondAsync(ClaimsPrincipal actor, int id, int expectedVersion,
        int expectedCycle, string? rejectionReason, CancellationToken cancellationToken) =>
        TransitionAsync(actor, id, expectedVersion, expectedCycle, request => Task.FromResult<RequestResult?>(
            request.Status == RequestStatus.Pending ? null : RequestResult.AlreadyReviewed), (request, supervisor, lastChange, now) => rejectionReason is null
            ? request.Approve(supervisor, lastChange, now)
            : request.Reject(supervisor, lastChange, now, rejectionReason), cancellationToken);

    // A linked work order keeps its approval. The check shares the writer with order creation (BR-03, BR-15).
    public Task<RequestResult> ReopenAsync(ClaimsPrincipal actor, int id, int expectedVersion,
        int expectedCycle, string reason, CancellationToken cancellationToken) =>
        TransitionAsync(actor, id, expectedVersion, expectedCycle, async request =>
            request.Status == RequestStatus.Pending ? RequestResult.AlreadyPending
                : await HasOrderAsync(id, cancellationToken) ? RequestResult.OrderExists : null, (request, supervisor, lastChange, now) =>
            request.Reopen(supervisor, lastChange, now, reason), cancellationToken);

    public async Task<OrderResult> CreateCorrectiveOrderAsync(ClaimsPrincipal actor, int id, int expectedVersion,
        int expectedCycle, int technicianId, Priority priority, CancellationToken cancellationToken)
    {
        // The same writer serializes reopening, account changes and other orders for this request.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var supervisor = await auth.AuthorizeAsync(actor, cancellationToken);
        if (supervisor?.Role != UserRole.Supervisor)
            return new(RequestResult.Unauthorized);

        var request = await db.MaintenanceRequests.AsNoTracking().SingleOrDefaultAsync(r => r.RequestId == id, cancellationToken);
        if (request is null)
            return new(RequestResult.Missing);
        if (request.Version != expectedVersion || request.ReviewCycle != expectedCycle)
            return new(RequestResult.Stale);
        if (request.Status != RequestStatus.Approved)
            return new(RequestResult.NotApproved);
        if (await HasOrderAsync(id, cancellationToken))
            return new(RequestResult.OrderExists);
        var technician = await db.Users.AsNoTracking().Where(User.CanReceiveWork)
            .SingleOrDefaultAsync(u => u.UserId == technicianId, cancellationToken);
        if (technician is null)
            return new(RequestResult.TechnicianUnavailable);
        var now = clock.GetUtcNow().UtcDateTime;
        if (now < await LastChangeAsync(request, cancellationToken))
            return new(RequestResult.ClockBehind);

        var order = WorkOrder.CreateCorrective(supervisor, request, technician, priority, now);
        db.WorkOrders.Add(order);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(RequestResult.Saved, order.WorkOrderId);
    }

    private Task<bool> HasOrderAsync(int requestId, CancellationToken cancellationToken) =>
        db.WorkOrders.AnyAsync(o => o.RequestId == requestId, cancellationToken);

    private async Task<DateTime> LastChangeAsync(MaintenanceRequest request, CancellationToken cancellationToken) =>
        await db.ActivityLogs.Where(a => a.RequestId == request.RequestId)
            .MaxAsync(a => (DateTime?)a.OccurredAt, cancellationToken) ?? request.SubmittedAt;

    private async Task<RequestResult> TransitionAsync(ClaimsPrincipal actor, int id, int expectedVersion,
        int expectedCycle, Func<MaintenanceRequest, Task<RequestResult?>> refuse,
        Func<MaintenanceRequest, ActiveUser, DateTime, DateTime, ActivityLog> apply, CancellationToken cancellationToken)
    {
        // SQLite acquires the writer before checking the reviewed version and cycle.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var supervisor = await auth.AuthorizeAsync(actor, cancellationToken);
        if (supervisor?.Role != UserRole.Supervisor)
            return RequestResult.Unauthorized;

        var request = await db.MaintenanceRequests.SingleOrDefaultAsync(r => r.RequestId == id, cancellationToken);
        if (request is null)
            return RequestResult.Missing;
        if (request.Version != expectedVersion || request.ReviewCycle != expectedCycle)
            return RequestResult.Stale;
        if (await refuse(request) is { } refused)
            return refused;

        var lastChange = await LastChangeAsync(request, cancellationToken);
        var now = clock.GetUtcNow().UtcDateTime;
        if (now < lastChange)
            return RequestResult.ClockBehind;
        db.ActivityLogs.Add(apply(request, supervisor, lastChange, now));

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return RequestResult.Saved;
        }
        catch (DbUpdateConcurrencyException)
        {
            return RequestResult.Stale;
        }
    }
}
