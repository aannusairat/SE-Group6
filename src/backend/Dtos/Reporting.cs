namespace Mms.Api.Dtos;

// Every signed-in user may read what was done, when, and how long the equipment was down (BR-12).
// Only administrators and supervisors receive the last three fields. Request text is never included.
public sealed record MaintenanceSummary(string Source, DateTime CompletedAt, string MaintenanceDescription,
    double DowntimeSeconds, int? WorkOrderId, string? TechnicianName, decimal? TotalCost);

public sealed record DashboardSummary(EquipmentCounts Equipment, RequestCounts Requests, WorkOrderCounts WorkOrders,
    ScheduleCounts Schedules, List<PendingRequest> PendingRequests, List<DueSchedule> DueSchedules,
    List<RecentWork> RecentWork, List<RecentAlert> RecentAlerts);

// WaitingSince is the submission, or the reopening of the current cycle.
public sealed record PendingRequest(int RequestId, string AssetTag, string EquipmentName, DateTime WaitingSince);

public sealed record DueSchedule(int ScheduleId, string AssetTag, string EquipmentName, string Task, DateOnly NextDueDate,
    string Status);

public sealed record RecentWork(int WorkOrderId, string AssetTag, string EquipmentName, string Source, DateTime CompletedAt);

// The message keeps the value and threshold of that moment.
public sealed record RecentAlert(int AlertId, string AssetTag, string EquipmentName, string Message, DateTime GeneratedAt);

public sealed record OperationalReport(DurationSummary FirstResponse, DurationSummary ReviewCycles, int UnansweredRequests,
    SourceTotals Corrective, SourceTotals Preventive, List<EquipmentDowntime> MostDowntime);

// Average and longest are empty when nothing was measured. That is different from zero.
public sealed record DurationSummary(int Count, double? AverageSeconds, double? LongestSeconds)
{
    public static DurationSummary Of(IReadOnlyCollection<double> seconds) => seconds.Count == 0
        ? new(0, null, null)
        : new(seconds.Count, seconds.Average(), seconds.Max());
}

// Shutdowns counts the completed orders that stopped the equipment. The others have zero downtime.
public sealed record SourceTotals(int CompletedOrders, int Shutdowns, double DowntimeSeconds, decimal PartsCost,
    decimal OtherCost)
{
    public decimal TotalCost => PartsCost + OtherCost;
}

public sealed record EquipmentDowntime(int EquipmentId, string AssetTag, string EquipmentName,
    double CorrectiveSeconds, double PreventiveSeconds);
