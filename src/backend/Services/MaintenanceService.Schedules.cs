using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Mms.Api.Domain;
using Mms.Api.Dtos;

namespace Mms.Api.Services;

public enum ScheduleResult { Saved, Unauthorized, Missing, Stale, Inactive, InvalidDueDate, OccurrenceExists, TechnicianUnavailable }

public sealed partial class MaintenanceService
{
    // A due date is a calendar day at the facility, so "today" is the local day of the server and not the UTC day.
    private DateOnly Today => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);

    public async Task<PageResult<ScheduleSummary>?> ListSchedulesAsync(ClaimsPrincipal actor, ScheduleQuery page,
        CancellationToken cancellationToken)
    {
        if (!await IsSupervisorAsync(actor, cancellationToken))
            return null;

        var today = Today;
        var schedules = db.Schedules.AsNoTracking();
        schedules = page.Status switch
        {
            nameof(ScheduleState.Overdue) => schedules.Where(s => s.IsActive && s.NextDueDate < today),
            nameof(ScheduleState.Upcoming) => schedules.Where(s => s.IsActive && s.NextDueDate >= today),
            nameof(ScheduleState.Inactive) => schedules.Where(s => !s.IsActive),
            _ => schedules
        };

        var rows = from schedule in schedules
                   join equipment in db.Equipment on schedule.EquipmentId equals equipment.EquipmentId
                   select new { schedule, equipment };
        if (SearchPattern.Contains(page.Search) is { } pattern)
            rows = rows.Where(x => EF.Functions.Like(x.schedule.Task, pattern, SearchPattern.Escape)
                || EF.Functions.Like(x.equipment.AssetTag, pattern, SearchPattern.Escape)
                || EF.Functions.Like(x.equipment.Name, pattern, SearchPattern.Escape));

        // The most urgent work comes first. Inactive schedules follow the active ones.
        var summaries = rows.OrderByDescending(x => x.schedule.IsActive).ThenBy(x => x.schedule.NextDueDate)
            .ThenBy(x => x.schedule.ScheduleId)
            .Select(x => new ScheduleSummary(x.schedule.ScheduleId, x.equipment.AssetTag, x.equipment.Name, x.schedule.Task,
                x.schedule.IntervalDays, x.schedule.NextDueDate,
                !x.schedule.IsActive ? nameof(ScheduleState.Inactive)
                    : x.schedule.NextDueDate < today ? nameof(ScheduleState.Overdue) : nameof(ScheduleState.Upcoming),
                x.schedule.Version));
        return await page.ReadAsync(summaries, cancellationToken);
    }

    public async Task<ScheduleCounts?> CountSchedulesAsync(ClaimsPrincipal actor, CancellationToken cancellationToken)
    {
        if (!await IsSupervisorAsync(actor, cancellationToken))
            return null;

        var today = Today;
        var total = await db.Schedules.CountAsync(cancellationToken);
        var active = await db.Schedules.CountAsync(s => s.IsActive, cancellationToken);
        var overdue = await db.Schedules.CountAsync(s => s.IsActive && s.NextDueDate < today, cancellationToken);
        return new(total, overdue, active - overdue, total - active);
    }

    public async Task<ScheduleResponse?> GetScheduleAsync(ClaimsPrincipal actor, int id, CancellationToken cancellationToken)
    {
        if (!await IsSupervisorAsync(actor, cancellationToken))
            return null;

        var today = Today;
        var details = from schedule in db.Schedules.AsNoTracking()
                      where schedule.ScheduleId == id
                      join equipment in db.Equipment on schedule.EquipmentId equals equipment.EquipmentId
                      select new ScheduleResponse(schedule.ScheduleId, equipment.EquipmentId, equipment.AssetTag, equipment.Name,
                          equipment.Location, equipment.Status.ToString(), schedule.Task, schedule.IntervalDays,
                          schedule.NextDueDate, schedule.IsActive,
                          !schedule.IsActive ? nameof(ScheduleState.Inactive)
                              : schedule.NextDueDate < today ? nameof(ScheduleState.Overdue) : nameof(ScheduleState.Upcoming),
                          schedule.Version,
                          db.WorkOrders.Where(o => o.ScheduleId == schedule.ScheduleId)
                              .OrderByDescending(o => o.WorkOrderId).Select(o => (int?)o.WorkOrderId).FirstOrDefault(),
                          db.WorkOrders.Where(o => o.ScheduleId == schedule.ScheduleId)
                              .OrderByDescending(o => o.WorkOrderId).Select(o => o.ScheduledDueDate).FirstOrDefault());
        return await details.SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<(ScheduleResult Result, int? ScheduleId)> CreateScheduleAsync(ClaimsPrincipal actor, int equipmentId,
        ScheduleDetails details, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var supervisor = await auth.AuthorizeAsync(actor, cancellationToken);
        if (supervisor?.Role != UserRole.Supervisor)
            return (ScheduleResult.Unauthorized, null);
        if (!await db.Equipment.AnyAsync(e => e.EquipmentId == equipmentId, cancellationToken))
            return (ScheduleResult.Missing, null);

        var schedule = PreventiveMaintenanceSchedule.Create(supervisor, equipmentId, details);
        db.Schedules.Add(schedule);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return (ScheduleResult.Saved, schedule.ScheduleId);
    }

    public async Task<ScheduleResult> UpdateScheduleAsync(ClaimsPrincipal actor, int id, int expectedVersion,
        ScheduleDetails details, bool isActive, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var supervisor = await auth.AuthorizeAsync(actor, cancellationToken);
        if (supervisor?.Role != UserRole.Supervisor)
            return ScheduleResult.Unauthorized;

        var schedule = await db.Schedules.SingleOrDefaultAsync(s => s.ScheduleId == id, cancellationToken);
        if (schedule is null)
            return ScheduleResult.Missing;
        if (schedule.Version != expectedVersion)
            return ScheduleResult.Stale;
        if (!schedule.AcceptsDueDate(details.NextDueDate))
            return ScheduleResult.InvalidDueDate;
        // A due date that already has an order could never create another one.
        if (details.NextDueDate != schedule.NextDueDate
            && await HasOccurrenceAsync(id, details.NextDueDate, cancellationToken))
            return ScheduleResult.OccurrenceExists;

        if (!schedule.Update(supervisor, details, isActive))
            return ScheduleResult.Saved;
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return ScheduleResult.Saved;
        }
        catch (DbUpdateConcurrencyException)
        {
            return ScheduleResult.Stale;
        }
    }

    // One order per due date. The order and the next due date commit together or not at all (BR-07).
    public async Task<(ScheduleResult Result, int? WorkOrderId)> CreatePreventiveOrderAsync(ClaimsPrincipal actor, int id,
        int expectedVersion, DateOnly expectedDueDate, int technicianId, Priority priority, CancellationToken cancellationToken)
    {
        // The same writer serializes schedule edits, account changes and other orders for this schedule.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var supervisor = await auth.AuthorizeAsync(actor, cancellationToken);
        if (supervisor?.Role != UserRole.Supervisor)
            return (ScheduleResult.Unauthorized, null);

        var schedule = await db.Schedules.SingleOrDefaultAsync(s => s.ScheduleId == id, cancellationToken);
        if (schedule is null)
            return (ScheduleResult.Missing, null);
        if (schedule.Version != expectedVersion || schedule.NextDueDate != expectedDueDate)
            return (ScheduleResult.Stale, null);
        if (!schedule.IsActive)
            return (ScheduleResult.Inactive, null);
        if (await HasOccurrenceAsync(id, expectedDueDate, cancellationToken))
            return (ScheduleResult.OccurrenceExists, null);
        var technician = await db.Users.AsNoTracking().Where(User.CanReceiveWork)
            .SingleOrDefaultAsync(u => u.UserId == technicianId, cancellationToken);
        if (technician is null)
            return (ScheduleResult.TechnicianUnavailable, null);

        var order = WorkOrder.CreatePreventive(supervisor, schedule, technician, priority, clock.GetUtcNow().UtcDateTime);
        schedule.AdvanceDueDate();
        db.WorkOrders.Add(order);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return (ScheduleResult.Saved, order.WorkOrderId);
        }
        catch (DbUpdateConcurrencyException)
        {
            return (ScheduleResult.Stale, null);
        }
    }

    private async Task<bool> IsSupervisorAsync(ClaimsPrincipal actor, CancellationToken cancellationToken) =>
        (await auth.AuthorizeAsync(actor, cancellationToken))?.Role == UserRole.Supervisor;

    private Task<bool> HasOccurrenceAsync(int scheduleId, DateOnly dueDate, CancellationToken cancellationToken) =>
        db.WorkOrders.AnyAsync(o => o.ScheduleId == scheduleId && o.ScheduledDueDate == dueDate, cancellationToken);
}
