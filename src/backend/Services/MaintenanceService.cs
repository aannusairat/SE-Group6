using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Mms.Api.Data;
using Mms.Api.Domain;

namespace Mms.Api.Services;

public enum RequestResult { Saved, Unauthorized, Missing, AlreadyReviewed }

public sealed record RequestDetails(MaintenanceRequest Request, string AssetTag, string EquipmentName,
    EquipmentStatus EquipmentStatus, string TechnicianName);

public sealed class MaintenanceService(MmsDbContext db, AuthService auth, TimeProvider clock)
{
    public async Task<List<RequestDetails>?> ListAsync(ClaimsPrincipal actor, CancellationToken cancellationToken)
    {
        var user = await auth.AuthorizeAsync(actor, cancellationToken);
        return user is null ? null : await Details(VisibleTo(user).OrderByDescending(r => r.RequestId))
            .ToListAsync(cancellationToken);
    }

    public async Task<RequestDetails?> GetAsync(ClaimsPrincipal actor, int id, CancellationToken cancellationToken)
    {
        var user = await auth.AuthorizeAsync(actor, cancellationToken);
        return user is null ? null : await Details(VisibleTo(user).Where(r => r.RequestId == id))
            .SingleOrDefaultAsync(cancellationToken);
    }

    private IQueryable<MaintenanceRequest> VisibleTo(User user)
    {
        var requests = db.MaintenanceRequests.AsNoTracking();
        return user.Role switch
        {
            UserRole.Supervisor => requests,
            UserRole.Technician => requests.Where(r => r.SubmittedBy == user.UserId),
            _ => requests.Where(r => false)
        };
    }

    private IQueryable<RequestDetails> Details(IQueryable<MaintenanceRequest> requests)
    {
        return from request in requests
               join equipment in db.Equipment on request.EquipmentId equals equipment.EquipmentId
               join technician in db.Users on request.SubmittedBy equals technician.UserId
               select new RequestDetails(request, equipment.AssetTag, equipment.Name, equipment.Status, technician.FullName);
    }

    public async Task<RequestResult> SubmitAsync(ClaimsPrincipal actor, int equipmentId, string description,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var technician = await auth.AuthorizeAsync(actor, cancellationToken);
        if (technician?.Role != UserRole.Technician)
            return RequestResult.Unauthorized;
        if (!await db.Equipment.AnyAsync(e => e.EquipmentId == equipmentId, cancellationToken))
            return RequestResult.Missing;

        db.MaintenanceRequests.Add(MaintenanceRequest.Submit(technician, equipmentId, description, clock.GetUtcNow().UtcDateTime));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return RequestResult.Saved;
    }

    public async Task<RequestResult> RespondAsync(ClaimsPrincipal actor, int id, string? rejectionReason,
        CancellationToken cancellationToken)
    {
        // SQLite acquires the writer before reading the current status.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var supervisor = await auth.AuthorizeAsync(actor, cancellationToken);
        if (supervisor?.Role != UserRole.Supervisor)
            return RequestResult.Unauthorized;

        var request = await db.MaintenanceRequests.SingleOrDefaultAsync(r => r.RequestId == id, cancellationToken);
        if (request is null)
            return RequestResult.Missing;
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
            return RequestResult.AlreadyReviewed;
        }
    }
}
