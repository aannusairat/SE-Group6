namespace Mms.Api.Domain;

// Completion evidence. Both times are empty when the equipment was never shut down (D08).
public sealed class MaintenanceRecord
{
    private MaintenanceRecord() { }

    public int WorkOrderId { get; private set; }
    public DateTime? DowntimeStart { get; private set; }
    public DateTime? DowntimeEnd { get; private set; }

    internal static MaintenanceRecord Create(int workOrderId, DateTime? downtimeStart, DateTime? downtimeEnd, DateTime utcNow) =>
        IsValidDowntime(downtimeStart, downtimeEnd, utcNow)
            ? new() { WorkOrderId = workOrderId, DowntimeStart = downtimeStart, DowntimeEnd = downtimeEnd }
            : throw new ArgumentException("Invalid downtime.", nameof(downtimeEnd));

    // An actual shutdown has two UTC times in order and has already ended.
    public static bool IsValidDowntime(DateTime? start, DateTime? end, DateTime utcNow) =>
        start is null && end is null
        || start is { Kind: DateTimeKind.Utc } && end is { Kind: DateTimeKind.Utc } && start <= end && end <= utcNow;
}
