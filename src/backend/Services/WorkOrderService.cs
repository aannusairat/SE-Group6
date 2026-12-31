using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Mms.Api.Data;
using Mms.Api.Domain;
using Mms.Api.Dtos;

namespace Mms.Api.Services;

public enum WorkOrderResult { Saved, Unauthorized, Missing, Stale, StalePart, WrongStatus, TechnicianUnavailable, InvalidDowntime, ClockBehind, InvalidParts, InsufficientStock }

public sealed class WorkOrderService(MmsDbContext db, AuthService auth, TimeProvider clock)
{
    public async Task<PageResult<WorkOrderSummary>?> ListAsync(ClaimsPrincipal actor, WorkOrderQuery page,
        CancellationToken cancellationToken)
    {
        var user = await auth.AuthorizeAsync(actor, cancellationToken);
        if (user is null)
            return null;

        var orders = VisibleTo(user);
        if (page.Status != null)
        {
            var status = Enum.Parse<WorkOrderStatus>(page.Status);
            orders = orders.Where(o => o.Status == status);
        }
        if (page.Priority != null)
        {
            var priority = Enum.Parse<Priority>(page.Priority);
            orders = orders.Where(o => o.Priority == priority);
        }

        // An order has a request or a schedule, never both. Its equipment comes from that source (BR-04).
        var rows = from order in orders
                   from request in db.MaintenanceRequests.Where(r => r.RequestId == order.RequestId).DefaultIfEmpty()
                   from schedule in db.Schedules.Where(s => s.ScheduleId == order.ScheduleId).DefaultIfEmpty()
                   join equipment in db.Equipment on (int?)request!.EquipmentId ?? schedule!.EquipmentId equals equipment.EquipmentId
                   join technician in db.Users on order.AssignedTo equals technician.UserId
                   select new { order, Description = request!.Description ?? order.ScheduledTask ?? schedule!.Task, equipment, technician.FullName };
        if (SearchPattern.Contains(page.Search) is { } pattern)
            rows = rows.Where(x => EF.Functions.Like(x.Description, pattern, SearchPattern.Escape)
                || EF.Functions.Like(x.equipment.AssetTag, pattern, SearchPattern.Escape)
                || EF.Functions.Like(x.equipment.Name, pattern, SearchPattern.Escape)
                || EF.Functions.Like(x.FullName, pattern, SearchPattern.Escape));

        var summaries = rows.OrderByDescending(x => x.order.WorkOrderId)
            .Select(x => new WorkOrderSummary(x.order.WorkOrderId,
                x.order.RequestId != null ? nameof(WorkOrderSource.Corrective) : nameof(WorkOrderSource.Preventive), x.equipment.AssetTag, x.equipment.Name, x.Description,
                x.order.ScheduleId != null && x.order.ScheduledTask == null, x.FullName, x.order.Priority.ToString(), x.order.Status.ToString(), x.order.CreatedAt, x.order.Version));
        return await page.ReadAsync(summaries, cancellationToken);
    }

    public async Task<WorkOrderCounts?> CountAsync(ClaimsPrincipal actor, CancellationToken cancellationToken)
    {
        var user = await auth.AuthorizeAsync(actor, cancellationToken);
        if (user is null)
            return null;

        var counts = await VisibleTo(user).GroupBy(o => o.Status).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Key, g => g.Count, cancellationToken);
        return new(counts.Values.Sum(), counts.GetValueOrDefault(WorkOrderStatus.Assigned),
            counts.GetValueOrDefault(WorkOrderStatus.InProgress), counts.GetValueOrDefault(WorkOrderStatus.Completed),
            counts.GetValueOrDefault(WorkOrderStatus.Reviewed));
    }

    public async Task<WorkOrderResponse?> GetAsync(ClaimsPrincipal actor, int id, CancellationToken cancellationToken)
    {
        var user = await auth.AuthorizeAsync(actor, cancellationToken);
        if (user is null)
            return null;

        var details = from order in VisibleTo(user)
                      where order.WorkOrderId == id
                      from request in db.MaintenanceRequests.Where(r => r.RequestId == order.RequestId).DefaultIfEmpty()
                      from schedule in db.Schedules.Where(s => s.ScheduleId == order.ScheduleId).DefaultIfEmpty()
                      join equipment in db.Equipment on (int?)request!.EquipmentId ?? schedule!.EquipmentId equals equipment.EquipmentId
                      join technician in db.Users on order.AssignedTo equals technician.UserId
                      join creator in db.Users on order.CreatedBy equals creator.UserId
                      from reviewer in db.Users.Where(u => u.UserId == order.ReviewedBy).DefaultIfEmpty()
                      from record in db.MaintenanceRecords.Where(r => r.WorkOrderId == order.WorkOrderId).DefaultIfEmpty()
                      select new WorkOrderResponse(order.WorkOrderId,
                          order.RequestId != null ? nameof(WorkOrderSource.Corrective) : nameof(WorkOrderSource.Preventive),
                          order.RequestId, order.ScheduleId, order.ScheduledDueDate, equipment.EquipmentId,
                          equipment.AssetTag, equipment.Name, equipment.Location, equipment.Status.ToString(),
                          request!.Description ?? order.ScheduledTask ?? schedule!.Task,
                          order.ScheduleId != null && order.ScheduledTask == null, order.AssignedTo, technician.FullName, creator.FullName,
                          order.Priority.ToString(), order.Status.ToString(), order.CreatedAt, order.StartedAt,
                          order.CompletedAt, order.ReviewedAt, reviewer!.FullName, order.MaintenanceDescription,
                          order.CompletedAt == null ? null : (decimal?)order.OtherCost,
                          record!.DowntimeStart, record.DowntimeEnd, order.Version);
        var result = await details.SingleOrDefaultAsync(cancellationToken);
        if (result is null || result.CompletedAt is null)
            return result;
        var usedParts = await (from usage in db.WorkOrderSpareParts.AsNoTracking()
                               join part in db.SpareParts.AsNoTracking() on usage.SparePartId equals part.SparePartId
                               where usage.WorkOrderId == id
                               orderby part.Name, part.SparePartId
                               select new { usage, part.Name }).ToListAsync(cancellationToken);
        var canSeePrices = user.Role == UserRole.Supervisor;
        var partsCost = usedParts.Sum(x => x.usage.UnitPrice * x.usage.Quantity);
        var rows = usedParts.Select(x => new UsedPartResponse(x.usage.SparePartId, x.Name, x.usage.Quantity,
            canSeePrices ? x.usage.UnitPrice : null,
            canSeePrices ? x.usage.UnitPrice * x.usage.Quantity : null)).ToArray();
        return result with
        {
            UsedParts = rows,
            PartsCost = canSeePrices ? partsCost : null,
            TotalCost = canSeePrices ? partsCost + result.OtherCost.GetValueOrDefault() : null
        };
    }

    // Supervisors choose from names only. The write transaction checks the choice again.
    public async Task<List<TechnicianSummary>?> ListActiveTechniciansAsync(ClaimsPrincipal actor, CancellationToken cancellationToken)
    {
        if ((await auth.AuthorizeAsync(actor, cancellationToken))?.Role != UserRole.Supervisor)
            return null;
        return await db.Users.AsNoTracking().Where(User.CanReceiveWork)
            .OrderBy(u => u.FullName).ThenBy(u => u.UserId)
            .Select(u => new TechnicianSummary(u.UserId, u.FullName)).ToListAsync(cancellationToken);
    }

    public Task<WorkOrderResult> StartAsync(ClaimsPrincipal actor, int id, int expectedVersion, CancellationToken cancellationToken) =>
        ChangeAsync(actor, UserRole.Technician, id, expectedVersion, order => order.Status == WorkOrderStatus.Assigned,
            (order, technician, now) =>
            {
                order.Start(technician, now);
                return Task.FromResult(WorkOrderResult.Saved);
            }, cancellationToken);

    public Task<WorkOrderResult> CompleteAsync(ClaimsPrincipal actor, int id, CompleteRequest work, CancellationToken cancellationToken) =>
        ChangeAsync(actor, UserRole.Technician, id, work.ExpectedVersion, order => order.Status == WorkOrderStatus.InProgress,
            async (order, technician, now) =>
            {
                if (!MaintenanceRecord.IsValidDowntime(work.DowntimeStart, work.DowntimeEnd, now))
                    return WorkOrderResult.InvalidDowntime;
                var parts = work.Parts ?? [];
                if (parts.Any(p => p is null || p.SparePartId <= 0 || p.Quantity <= 0)
                    || parts.Select(p => p.SparePartId).Distinct().Count() != parts.Count)
                    return WorkOrderResult.InvalidParts;
                var partIds = parts.Select(p => p.SparePartId).ToArray();
                var selected = parts.Count == 0 ? new List<SparePart>() : await db.SpareParts
                    .Where(p => partIds.Contains(p.SparePartId))
                    .ToListAsync(cancellationToken);
                if (selected.Count != parts.Count)
                    return WorkOrderResult.InvalidParts;
                var byId = selected.ToDictionary(p => p.SparePartId);
                if (parts.Any(input => byId[input.SparePartId].Version != input.ExpectedVersion))
                    return WorkOrderResult.StalePart;
                if (parts.Any(input => byId[input.SparePartId].StockQuantity < input.Quantity))
                    return WorkOrderResult.InsufficientStock;
                foreach (var input in parts)
                {
                    var part = byId[input.SparePartId];
                    db.WorkOrderSpareParts.Add(WorkOrderSparePart.Create(order.WorkOrderId, part, input.Quantity));
                    part.Deduct(input.Quantity);
                }
                db.MaintenanceRecords.Add(order.Complete(technician, work.MaintenanceDescription, work.OtherCost,
                    work.DowntimeStart, work.DowntimeEnd, now));
                return WorkOrderResult.Saved;
            }, cancellationToken);

    public Task<WorkOrderResult> ReviewAsync(ClaimsPrincipal actor, int id, int expectedVersion, CancellationToken cancellationToken) =>
        ChangeAsync(actor, UserRole.Supervisor, id, expectedVersion, order => order.Status == WorkOrderStatus.Completed,
            (order, supervisor, now) =>
            {
                order.Review(supervisor, now);
                return Task.FromResult(WorkOrderResult.Saved);
            }, cancellationToken);

    public Task<WorkOrderResult> ReassignAsync(ClaimsPrincipal actor, int id, int expectedVersion, int technicianId,
        string reason, CancellationToken cancellationToken) =>
        ChangeAsync(actor, UserRole.Supervisor, id, expectedVersion, order => order.IsOpen,
            async (order, supervisor, now) =>
            {
                var technician = await db.Users.AsNoTracking().Where(User.CanReceiveWork)
                    .SingleOrDefaultAsync(u => u.UserId == technicianId && u.UserId != order.AssignedTo, cancellationToken);
                if (technician is null)
                    return WorkOrderResult.TechnicianUnavailable;
                db.ActivityLogs.Add(order.Reassign(supervisor, technician, reason, now));
                return WorkOrderResult.Saved;
            }, cancellationToken);

    // Technicians see only the orders assigned to them now, so a former assignee loses access at once (D07).
    private IQueryable<WorkOrder> VisibleTo(ActiveUser user) => user.Role switch
    {
        UserRole.Supervisor => db.WorkOrders.AsNoTracking(),
        UserRole.Technician => db.WorkOrders.AsNoTracking().Where(o => o.AssignedTo == user.UserId),
        _ => db.WorkOrders.AsNoTracking().Where(o => false)
    };

    private async Task<WorkOrderResult> ChangeAsync(ClaimsPrincipal actor, UserRole role, int id, int expectedVersion,
        Func<WorkOrder, bool> allowed, Func<WorkOrder, ActiveUser, DateTime, Task<WorkOrderResult>> apply,
        CancellationToken cancellationToken)
    {
        // SQLite acquires the writer first, so account changes and other commands wait for this result.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var user = await auth.AuthorizeAsync(actor, cancellationToken);
        if (user?.Role != role)
            return WorkOrderResult.Unauthorized;

        var order = await VisibleTo(user).AsTracking().SingleOrDefaultAsync(o => o.WorkOrderId == id, cancellationToken);
        if (order is null)
            return WorkOrderResult.Missing;
        if (order.Version != expectedVersion)
            return WorkOrderResult.Stale;
        if (!allowed(order))
            return WorkOrderResult.WrongStatus;

        var lastEvent = await db.ActivityLogs.Where(a => a.WorkOrderId == id)
            .MaxAsync(a => (DateTime?)a.OccurredAt, cancellationToken);
        var now = clock.GetUtcNow().UtcDateTime;
        if (now < new[] { order.CreatedAt, order.StartedAt, order.CompletedAt, lastEvent }.Max())
            return WorkOrderResult.ClockBehind;
        var result = await apply(order, user, now);
        if (result != WorkOrderResult.Saved)
            return result;

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return WorkOrderResult.Saved;
        }
        catch (DbUpdateConcurrencyException)
        {
            return WorkOrderResult.Stale;
        }
    }
}
