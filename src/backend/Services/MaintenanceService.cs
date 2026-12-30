using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Mms.Api.Data;
using Mms.Api.Domain;
using Mms.Api.Dtos;

namespace Mms.Api.Services;

public enum RequestResult { Saved, Unauthorized, Missing, AlreadyReviewed, Stale, SubmissionConflict }

public sealed record SubmissionResult(RequestResult Result, int? RequestId = null);

public sealed class MaintenanceService(MmsDbContext db, AuthService auth, TimeProvider clock)
{
    public async Task<PageResult<RequestSummary>?> ListAsync(ClaimsPrincipal actor, RequestQuery page,
        CancellationToken cancellationToken)
    {
        var user = await auth.AuthorizeAsync(actor, cancellationToken);
        if (user is null)
            return null;

        var requests = VisibleTo(user);
        if (page.Status != null)
        {
            var status = Enum.Parse<RequestStatus>(page.Status);
            requests = requests.Where(r => r.Status == status);
        }

        var rows = from request in requests
                   join equipment in db.Equipment on request.EquipmentId equals equipment.EquipmentId
                   join technician in db.Users on request.SubmittedBy equals technician.UserId
                   select new { request, equipment, technician.FullName };
        if (page.Search?.Trim() is { Length: > 0 } search)
            rows = rows.Where(x => x.request.Description.Contains(search) || x.equipment.AssetTag.Contains(search)
                || x.equipment.Name.Contains(search) || x.FullName.Contains(search));

        var summaries = rows.OrderByDescending(x => x.request.RequestId)
            .Select(x => new RequestSummary(x.request.RequestId, x.equipment.AssetTag, x.equipment.Name,
                x.equipment.Status.ToString(), x.FullName, x.request.Description, x.request.SubmittedAt,
                x.request.RespondedAt, x.request.Status.ToString(), x.request.RejectionReason,
                x.request.Version, x.request.ReviewCycle));
        return await page.ReadAsync(summaries, cancellationToken);
    }

    public async Task<RequestResponse?> GetAsync(ClaimsPrincipal actor, int id, CancellationToken cancellationToken)
    {
        var user = await auth.AuthorizeAsync(actor, cancellationToken);
        if (user is null)
            return null;

        var details = from request in VisibleTo(user)
                      where request.RequestId == id
                      join equipment in db.Equipment on request.EquipmentId equals equipment.EquipmentId
                      join technician in db.Users on request.SubmittedBy equals technician.UserId
                      select new RequestResponse(request.RequestId, request.EquipmentId, equipment.AssetTag,
                          equipment.Name, equipment.Status.ToString(), request.SubmittedBy, technician.FullName,
                          request.ReviewedBy, request.Description, request.SubmittedAt, request.RespondedAt,
                          request.Status.ToString(), request.RejectionReason, request.Version, request.ReviewCycle);
        return await details.SingleOrDefaultAsync(cancellationToken);
    }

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

    public async Task<RequestResult> RespondAsync(ClaimsPrincipal actor, int id, int expectedVersion,
        int expectedCycle, string? rejectionReason, CancellationToken cancellationToken)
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
        if (request.Status != RequestStatus.Pending)
            return RequestResult.AlreadyReviewed;

        var now = clock.GetUtcNow().UtcDateTime;
        if (rejectionReason is null)
            request.Approve(supervisor, now);
        else
            request.Reject(supervisor, now, rejectionReason);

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
