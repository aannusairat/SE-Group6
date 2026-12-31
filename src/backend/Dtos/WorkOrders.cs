using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Mms.Api.Domain;

namespace Mms.Api.Dtos;

public sealed class WorkOrderQuery : PageQuery
{
    [AllowedValues(null, nameof(WorkOrderStatus.Assigned), nameof(WorkOrderStatus.InProgress),
        nameof(WorkOrderStatus.Completed), nameof(WorkOrderStatus.Reviewed))]
    public string? Status { get; init; }

    [AllowedValues(null, nameof(Domain.Priority.Low), nameof(Domain.Priority.Medium), nameof(Domain.Priority.High))]
    public string? Priority { get; init; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class CreateOrderRequest : ApproveRequest
{
    [Range(1, int.MaxValue), JsonNumberHandling(JsonNumberHandling.Strict)]
    public required int TechnicianId { get; init; }

    [Required, AllowedValues(nameof(Domain.Priority.Low), nameof(Domain.Priority.Medium), nameof(Domain.Priority.High))]
    public required string Priority { get; init; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class WorkOrderCommand
{
    [Range(1, int.MaxValue), JsonNumberHandling(JsonNumberHandling.Strict)]
    public required int ExpectedVersion { get; init; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class ReassignRequest : WorkOrderCommand
{
    [Range(1, int.MaxValue), JsonNumberHandling(JsonNumberHandling.Strict)]
    public required int TechnicianId { get; init; }

    [Required, RequestText]
    public required string Reason { get; init; }

    [AllowedValues(true)]
    public required bool Confirmed { get; init; }
}

// Both downtime times are omitted when the equipment was never shut down. The server checks them against its clock.
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class CompleteRequest : WorkOrderCommand
{
    [Required, RequestText]
    public required string MaintenanceDescription { get; init; }

    [WorkCost, JsonNumberHandling(JsonNumberHandling.Strict)]
    public required decimal OtherCost { get; init; }

    public DateTime? DowntimeStart { get; init; }

    public DateTime? DowntimeEnd { get; init; }

    public List<UsedPartInput>? Parts { get; init; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class UsedPartInput
{
    [Range(1, int.MaxValue), JsonNumberHandling(JsonNumberHandling.Strict)]
    public required int SparePartId { get; init; }

    [Range(1, int.MaxValue), JsonNumberHandling(JsonNumberHandling.Strict)]
    public required int Quantity { get; init; }

    [Range(1, int.MaxValue), JsonNumberHandling(JsonNumberHandling.Strict)]
    public required int ExpectedVersion { get; init; }
}

public sealed class WorkCostAttribute : ValidationAttribute
{
    public override bool IsValid(object? value) => value is decimal cost && WorkOrder.IsValidCost(cost);
}

public sealed record TechnicianSummary(int UserId, string FullName);

public sealed record WorkOrderCounts(int Total, int Assigned, int InProgress, int Completed, int Reviewed);

// Corrective work comes from a request, preventive work from a schedule. The description is the reported problem or
// the task saved with the order. OriginalTaskMissing marks an older order without a saved task. Its description is
// the current text of the schedule, which may differ from the original.
public enum WorkOrderSource { Corrective, Preventive }

public sealed record WorkOrderSummary(int WorkOrderId, string Source, string AssetTag, string EquipmentName, string Description,
    bool OriginalTaskMissing, string TechnicianName, string Priority, string Status, DateTime CreatedAt, int Version);

public sealed record WorkOrderResponse(int WorkOrderId, string Source, int? RequestId, int? ScheduleId,
    DateOnly? ScheduledDueDate, int EquipmentId, string AssetTag, string EquipmentName,
    string? EquipmentLocation, string EquipmentStatus, string Description, bool OriginalTaskMissing, int AssignedTo, string TechnicianName,
    string CreatedByName, string Priority, string Status, DateTime CreatedAt, DateTime? StartedAt, DateTime? CompletedAt,
    DateTime? ReviewedAt, string? ReviewedByName, string? MaintenanceDescription, decimal? OtherCost,
    DateTime? DowntimeStart, DateTime? DowntimeEnd, int Version)
{
    // Zero when the completed work needed no shutdown. Never derived from the duration of the work (BR-10).
    public double? DowntimeSeconds => CompletedAt is null ? null : (DowntimeEnd - DowntimeStart)?.TotalSeconds ?? 0;
    public IReadOnlyList<UsedPartResponse> UsedParts { get; init; } = Array.Empty<UsedPartResponse>();
    public decimal? PartsCost { get; init; }
    public decimal? TotalCost { get; init; }
}

public sealed record UsedPartResponse(int SparePartId, string Name, int Quantity, decimal? UnitPrice, decimal? LineCost);
