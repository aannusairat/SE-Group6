namespace Mms.Api.Domain;

public enum ActivityType
{
    UserCreated,
    UserUpdated,
    RoleChanged,
    UserDeactivated,
    UserReactivated,
    PasswordReset,
    PasswordChanged,
    FacilityUpdated,
    EquipmentRegistered,
    EquipmentUpdated,
    RequestApproved,
    RequestRejected,
    RequestReopened,
    WorkOrderReassigned
}

// Rows are written once with the change they describe and never updated.
public sealed class ActivityLog
{
    private ActivityLog() { }

    public int ActivityId { get; private set; }
    public int ActorId { get; private set; }
    public DateTime OccurredAt { get; private set; }
    public ActivityType EventType { get; private set; }
    public int? TargetUserId { get; private set; }
    public int? FacilityId { get; private set; }
    public int? EquipmentId { get; private set; }
    public int? RequestId { get; private set; }
    public int? ReviewCycle { get; private set; }
    public string? Reason { get; private set; }
    public int? WorkOrderId { get; private set; }
    public int? PreviousAssigneeId { get; private set; }
    public int? NewAssigneeId { get; private set; }

    public static ActivityLog ForUser(ActiveUser actor, DateTime utcNow, ActivityType type, int userId)
    {
        if (type > ActivityType.PasswordChanged)
            throw new ArgumentOutOfRangeException(nameof(type));
        var entry = Create(actor, utcNow, type);
        entry.TargetUserId = userId;
        return entry;
    }

    public static ActivityLog ForFacility(ActiveUser actor, DateTime utcNow, int facilityId)
    {
        var entry = Create(actor, utcNow, ActivityType.FacilityUpdated);
        entry.FacilityId = facilityId;
        return entry;
    }

    public static ActivityLog ForEquipment(ActiveUser actor, DateTime utcNow, ActivityType type, int equipmentId)
    {
        if (type is not (ActivityType.EquipmentRegistered or ActivityType.EquipmentUpdated))
            throw new ArgumentOutOfRangeException(nameof(type));
        var entry = Create(actor, utcNow, type);
        entry.EquipmentId = equipmentId;
        return entry;
    }

    // MaintenanceRequest calls this after validating the transition and reason.
    internal static ActivityLog ForRequest(ActiveUser actor, DateTime utcNow, ActivityType type,
        MaintenanceRequest request, string? reason)
    {
        var entry = Create(actor, utcNow, type);
        entry.RequestId = request.RequestId;
        entry.ReviewCycle = request.ReviewCycle;
        entry.Reason = reason;
        return entry;
    }

    // WorkOrder calls this after validating the handoff.
    internal static ActivityLog ForReassignment(ActiveUser actor, DateTime utcNow, WorkOrder order,
        int previousAssignee, string reason)
    {
        var entry = Create(actor, utcNow, ActivityType.WorkOrderReassigned);
        entry.WorkOrderId = order.WorkOrderId;
        entry.PreviousAssigneeId = previousAssignee;
        entry.NewAssigneeId = order.AssignedTo;
        entry.Reason = reason;
        return entry;
    }

    private static ActivityLog Create(ActiveUser actor, DateTime utcNow, ActivityType type) =>
        utcNow.Kind == DateTimeKind.Utc
            ? new ActivityLog { ActorId = actor.UserId, OccurredAt = utcNow, EventType = type }
            : throw new ArgumentException("UTC required.", nameof(utcNow));
}
