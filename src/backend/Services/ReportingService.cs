using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Mms.Api.Data;
using Mms.Api.Domain;
using Mms.Api.Dtos;

namespace Mms.Api.Services;

// Reads only. Every figure is calculated from saved records and none is stored (FR-16 to FR-18, BR-10).
public sealed class ReportingService(MmsDbContext db, AuthService auth, AdministrationService administration, TimeProvider clock)
{
    private const int Shown = 5;

    // Returns null when the user or the equipment does not exist.
    public async Task<PageResult<MaintenanceSummary>?> GetMaintenanceHistoryAsync(ClaimsPrincipal actor, int equipmentId,
        PageQuery page, CancellationToken cancellationToken)
    {
        var user = await auth.AuthorizeAsync(actor, cancellationToken);
        if (user is null || !await db.Equipment.AnyAsync(e => e.EquipmentId == equipmentId, cancellationToken))
            return null;

        var rows = from order in db.WorkOrders.AsNoTracking()
                   where order.CompletedAt != null
                   from request in db.MaintenanceRequests.Where(r => r.RequestId == order.RequestId).DefaultIfEmpty()
                   from schedule in db.Schedules.Where(s => s.ScheduleId == order.ScheduleId).DefaultIfEmpty()
                   where ((int?)request!.EquipmentId ?? schedule!.EquipmentId) == equipmentId
                   join technician in db.Users on order.AssignedTo equals technician.UserId
                   from record in db.MaintenanceRecords.Where(r => r.WorkOrderId == order.WorkOrderId).DefaultIfEmpty()
                   orderby order.CompletedAt descending, order.WorkOrderId descending
                   select new
                   {
                       order.WorkOrderId,
                       order.RequestId,
                       order.CompletedAt,
                       order.MaintenanceDescription,
                       order.OtherCost,
                       technician.FullName,
                       record!.DowntimeStart,
                       record.DowntimeEnd
                   };
        var result = await page.ReadAsync(rows, cancellationToken);

        var detailed = CanReport(user);
        var ids = result.Items.Select(x => x.WorkOrderId).ToArray();
        var partsCost = detailed
            ? await PartsCostAsync(db.WorkOrderSpareParts.Where(p => ids.Contains(p.WorkOrderId)), cancellationToken)
            : [];
        var items = result.Items.Select(x => new MaintenanceSummary(SourceOf(x.RequestId).ToString(), x.CompletedAt!.Value,
            x.MaintenanceDescription ?? "", Downtime(x.DowntimeStart, x.DowntimeEnd),
            detailed ? x.WorkOrderId : null,
            detailed ? x.FullName : null,
            detailed ? partsCost.GetValueOrDefault(x.WorkOrderId) + x.OtherCost : null)).ToList();
        return new(items, result.Page, result.PageSize, result.HasNext, result.TotalCount);
    }

    public async Task<DashboardSummary?> GetDashboardAsync(ClaimsPrincipal actor, CancellationToken cancellationToken)
    {
        if (!await CanReportAsync(actor, cancellationToken))
            return null;

        return new(await administration.CountEquipmentAsync(cancellationToken),
            await CountRequestsAsync(cancellationToken),
            await CountWorkOrdersAsync(cancellationToken),
            await CountSchedulesAsync(cancellationToken),
            await LongestWaitingAsync(cancellationToken),
            await NextDueAsync(cancellationToken),
            await RecentWorkAsync(cancellationToken),
            await RecentAlertsAsync(cancellationToken));
    }

    public async Task<OperationalReport?> GetOperationalReportAsync(ClaimsPrincipal actor, CancellationToken cancellationToken)
    {
        if (!await CanReportAsync(actor, cancellationToken))
            return null;

        var (first, cycles) = await ResponseTimesAsync(cancellationToken);
        var unanswered = await db.MaintenanceRequests.CountAsync(r => r.Status == RequestStatus.Pending, cancellationToken);
        var work = await CompletedWorkAsync(cancellationToken);
        var mostDowntime = work.GroupBy(w => (w.EquipmentId, w.AssetTag, w.EquipmentName))
            .Select(g => new EquipmentDowntime(g.Key.EquipmentId, g.Key.AssetTag, g.Key.EquipmentName,
                g.Where(w => w.Source == WorkOrderSource.Corrective).Sum(w => w.DowntimeSeconds),
                g.Where(w => w.Source == WorkOrderSource.Preventive).Sum(w => w.DowntimeSeconds)))
            .Where(e => e.CorrectiveSeconds + e.PreventiveSeconds > 0)
            .OrderByDescending(e => e.CorrectiveSeconds + e.PreventiveSeconds).ThenBy(e => e.EquipmentId)
            .Take(Shown).ToList();
        return new(first, cycles, unanswered, Totals(work, WorkOrderSource.Corrective),
            Totals(work, WorkOrderSource.Preventive), mostDowntime);
    }

    // First response is the decision of cycle 1 and survives reopening. Later cycles start at their reopening (D05).
    private async Task<(DurationSummary First, DurationSummary Cycles)> ResponseTimesAsync(CancellationToken cancellationToken)
    {
        var decisions = await (from entry in db.ActivityLogs.AsNoTracking()
                               where entry.EventType == ActivityType.RequestApproved || entry.EventType == ActivityType.RequestRejected
                               join request in db.MaintenanceRequests on entry.RequestId equals request.RequestId
                               select new { request.RequestId, request.SubmittedAt, entry.ReviewCycle, entry.OccurredAt })
            .ToListAsync(cancellationToken);
        // Events are append-only, so the reopening of every decided cycle is already saved.
        var openings = (await db.ActivityLogs.AsNoTracking().Where(a => a.EventType == ActivityType.RequestReopened)
                .Select(a => new { a.RequestId, a.ReviewCycle, a.OccurredAt }).ToListAsync(cancellationToken))
            .ToDictionary(a => (a.RequestId!.Value, a.ReviewCycle!.Value), a => a.OccurredAt);

        var first = decisions.Where(d => d.ReviewCycle == 1).Select(d => (d.OccurredAt - d.SubmittedAt).TotalSeconds).ToList();
        var later = decisions.Where(d => d.ReviewCycle > 1)
            .Select(d => (d.OccurredAt - openings[(d.RequestId, d.ReviewCycle!.Value)]).TotalSeconds);
        return (DurationSummary.Of(first), DurationSummary.Of([.. first, .. later]));
    }

    private sealed record CompletedWork(WorkOrderSource Source, int EquipmentId, string AssetTag, string EquipmentName,
        bool Shutdown, double DowntimeSeconds, decimal PartsCost, decimal OtherCost);

    // SQLite stores decimals as text, so the exact sums are calculated here.
    private async Task<List<CompletedWork>> CompletedWorkAsync(CancellationToken cancellationToken)
    {
        var orders = await (from order in db.WorkOrders.AsNoTracking()
                            where order.CompletedAt != null
                            from request in db.MaintenanceRequests.Where(r => r.RequestId == order.RequestId).DefaultIfEmpty()
                            from schedule in db.Schedules.Where(s => s.ScheduleId == order.ScheduleId).DefaultIfEmpty()
                            join equipment in db.Equipment on (int?)request!.EquipmentId ?? schedule!.EquipmentId equals equipment.EquipmentId
                            from record in db.MaintenanceRecords.Where(r => r.WorkOrderId == order.WorkOrderId).DefaultIfEmpty()
                            select new
                            {
                                order.WorkOrderId,
                                order.RequestId,
                                order.OtherCost,
                                equipment.EquipmentId,
                                equipment.AssetTag,
                                equipment.Name,
                                record!.DowntimeStart,
                                record.DowntimeEnd
                            }).ToListAsync(cancellationToken);
        // Parts are saved with the completion, so every order read above has all of its parts here.
        var partsCost = await PartsCostAsync(db.WorkOrderSpareParts, cancellationToken);
        return orders.Select(o => new CompletedWork(SourceOf(o.RequestId), o.EquipmentId, o.AssetTag, o.Name,
            o.DowntimeStart != null, Downtime(o.DowntimeStart, o.DowntimeEnd),
            partsCost.GetValueOrDefault(o.WorkOrderId), o.OtherCost)).ToList();
    }

    private static SourceTotals Totals(List<CompletedWork> work, WorkOrderSource source)
    {
        var orders = work.Where(w => w.Source == source).ToList();
        return new(orders.Count, orders.Count(w => w.Shutdown), orders.Sum(w => w.DowntimeSeconds),
            orders.Sum(w => w.PartsCost), orders.Sum(w => w.OtherCost));
    }

    // Uses the price saved with the usage, never the current inventory price (BR-09).
    private static async Task<Dictionary<int, decimal>> PartsCostAsync(IQueryable<WorkOrderSparePart> usage,
        CancellationToken cancellationToken) =>
        (await usage.AsNoTracking().Select(p => new { p.WorkOrderId, p.UnitPrice, p.Quantity }).ToListAsync(cancellationToken))
            .GroupBy(p => p.WorkOrderId).ToDictionary(g => g.Key, g => g.Sum(p => p.UnitPrice * p.Quantity));

    private async Task<RequestCounts> CountRequestsAsync(CancellationToken cancellationToken)
    {
        var counts = await db.MaintenanceRequests.GroupBy(r => r.Status).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Key, g => g.Count, cancellationToken);
        return new(counts.Values.Sum(), counts.GetValueOrDefault(RequestStatus.Pending),
            counts.GetValueOrDefault(RequestStatus.Approved), counts.GetValueOrDefault(RequestStatus.Rejected));
    }

    private async Task<WorkOrderCounts> CountWorkOrdersAsync(CancellationToken cancellationToken)
    {
        var counts = await db.WorkOrders.GroupBy(o => o.Status).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Key, g => g.Count, cancellationToken);
        return new(counts.Values.Sum(), counts.GetValueOrDefault(WorkOrderStatus.Assigned),
            counts.GetValueOrDefault(WorkOrderStatus.InProgress), counts.GetValueOrDefault(WorkOrderStatus.Completed),
            counts.GetValueOrDefault(WorkOrderStatus.Reviewed));
    }

    private async Task<ScheduleCounts> CountSchedulesAsync(CancellationToken cancellationToken)
    {
        var today = Today;
        var total = await db.Schedules.CountAsync(cancellationToken);
        var active = await db.Schedules.CountAsync(s => s.IsActive, cancellationToken);
        var overdue = await db.Schedules.CountAsync(s => s.IsActive && s.NextDueDate < today, cancellationToken);
        return new(total, overdue, active - overdue, total - active);
    }

    private async Task<List<PendingRequest>> LongestWaitingAsync(CancellationToken cancellationToken)
    {
        var pending = await (from request in db.MaintenanceRequests.AsNoTracking()
                             where request.Status == RequestStatus.Pending
                             join equipment in db.Equipment on request.EquipmentId equals equipment.EquipmentId
                             from opening in db.ActivityLogs.Where(a => a.RequestId == request.RequestId
                                 && a.ReviewCycle == request.ReviewCycle && a.EventType == ActivityType.RequestReopened).DefaultIfEmpty()
                             select new
                             {
                                 request.RequestId,
                                 equipment.AssetTag,
                                 equipment.Name,
                                 request.SubmittedAt,
                                 ReopenedAt = (DateTime?)opening!.OccurredAt
                             }).ToListAsync(cancellationToken);
        return pending.Select(p => new PendingRequest(p.RequestId, p.AssetTag, p.Name, p.ReopenedAt ?? p.SubmittedAt))
            .OrderBy(p => p.WaitingSince).ThenBy(p => p.RequestId).Take(Shown).ToList();
    }

    private Task<List<DueSchedule>> NextDueAsync(CancellationToken cancellationToken)
    {
        var today = Today;
        return (from schedule in db.Schedules.AsNoTracking()
                where schedule.IsActive
                join equipment in db.Equipment on schedule.EquipmentId equals equipment.EquipmentId
                orderby schedule.NextDueDate, schedule.ScheduleId
                select new DueSchedule(schedule.ScheduleId, equipment.AssetTag, equipment.Name, schedule.Task, schedule.NextDueDate,
                    schedule.NextDueDate < today ? nameof(ScheduleState.Overdue) : nameof(ScheduleState.Upcoming)))
            .Take(Shown).ToListAsync(cancellationToken);
    }

    private Task<List<RecentWork>> RecentWorkAsync(CancellationToken cancellationToken) =>
        (from order in db.WorkOrders.AsNoTracking()
         where order.CompletedAt != null
         from request in db.MaintenanceRequests.Where(r => r.RequestId == order.RequestId).DefaultIfEmpty()
         from schedule in db.Schedules.Where(s => s.ScheduleId == order.ScheduleId).DefaultIfEmpty()
         join equipment in db.Equipment on (int?)request!.EquipmentId ?? schedule!.EquipmentId equals equipment.EquipmentId
         orderby order.CompletedAt descending, order.WorkOrderId descending
         select new RecentWork(order.WorkOrderId, equipment.AssetTag, equipment.Name,
             order.RequestId != null ? nameof(WorkOrderSource.Corrective) : nameof(WorkOrderSource.Preventive),
             order.CompletedAt!.Value))
        .Take(Shown).ToListAsync(cancellationToken);

    // Newest first, in the same order as the monitoring list (FR-18, BR-12).
    private Task<List<RecentAlert>> RecentAlertsAsync(CancellationToken cancellationToken) =>
        (from alert in db.Alerts.AsNoTracking()
         join reading in db.SensorReadings on alert.ReadingId equals reading.ReadingId
         join sensor in db.Sensors on reading.SensorId equals sensor.SensorId
         join equipment in db.Equipment on sensor.EquipmentId equals equipment.EquipmentId
         orderby alert.ReadingId descending
         select new RecentAlert(alert.AlertId, equipment.AssetTag, equipment.Name, alert.Message, alert.GeneratedAt))
        .Take(Shown).ToListAsync(cancellationToken);

    // The same local calendar day as the schedule list.
    private DateOnly Today => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);

    private static WorkOrderSource SourceOf(int? requestId) =>
        requestId != null ? WorkOrderSource.Corrective : WorkOrderSource.Preventive;

    // Actual shutdown only. Zero without one, and never the duration of the work (BR-10).
    private static double Downtime(DateTime? start, DateTime? end) => (end - start)?.TotalSeconds ?? 0;

    private static bool CanReport(ActiveUser user) => user.Role is UserRole.Administrator or UserRole.Supervisor;

    private async Task<bool> CanReportAsync(ClaimsPrincipal actor, CancellationToken cancellationToken) =>
        await auth.AuthorizeAsync(actor, cancellationToken) is { } user && CanReport(user);
}
