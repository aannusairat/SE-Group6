namespace Mms.Api.Domain;

public enum WorkOrderStatus { Assigned, InProgress, Completed, Reviewed }

public enum Priority { Low, Medium, High }

public sealed class WorkOrder
{
    public const decimal MaximumCost = 999_999_999.999m;

    private WorkOrder() { }

    public int WorkOrderId { get; private set; }
    public int Version { get; private set; } = 1;
    public int? RequestId { get; private set; }
    public int? ScheduleId { get; private set; }
    public DateOnly? ScheduledDueDate { get; private set; }
    // The task text of the schedule when the order was created. Null for corrective orders and for older
    // preventive orders whose original text cannot be proved.
    public string? ScheduledTask { get; private set; }
    public int CreatedBy { get; private set; }
    public int AssignedTo { get; private set; }
    public int? ReviewedBy { get; private set; }
    public Priority Priority { get; private set; }
    public WorkOrderStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? StartedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public DateTime? ReviewedAt { get; private set; }
    public string? MaintenanceDescription { get; private set; }
    public decimal OtherCost { get; private set; }

    public bool IsOpen => Status is WorkOrderStatus.Assigned or WorkOrderStatus.InProgress;

    public static WorkOrder CreateCorrective(ActiveUser supervisor, MaintenanceRequest request, User technician,
        Priority priority, DateTime utcNow)
    {
        RequireRole(supervisor, UserRole.Supervisor);
        RequireTechnician(technician);
        if (request.Status != RequestStatus.Approved)
            throw new InvalidOperationException("Only an approved request can have a work order.");
        if (!Enum.IsDefined(priority))
            throw new ArgumentOutOfRangeException(nameof(priority));
        RequireTime(utcNow, request.SubmittedAt);

        return new WorkOrder
        {
            RequestId = request.RequestId,
            CreatedBy = supervisor.UserId,
            AssignedTo = technician.UserId,
            Priority = priority,
            Status = WorkOrderStatus.Assigned,
            CreatedAt = utcNow
        };
    }

    // Takes the current due date of the schedule. Advance the schedule in the same transaction (BR-07).
    public static WorkOrder CreatePreventive(ActiveUser supervisor, PreventiveMaintenanceSchedule schedule, User technician,
        Priority priority, DateTime utcNow)
    {
        RequireRole(supervisor, UserRole.Supervisor);
        RequireTechnician(technician);
        if (!schedule.IsActive)
            throw new InvalidOperationException("Only an active schedule can create work orders.");
        if (!Enum.IsDefined(priority))
            throw new ArgumentOutOfRangeException(nameof(priority));
        RequireTime(utcNow, DateTime.MinValue);

        return new WorkOrder
        {
            ScheduleId = schedule.ScheduleId,
            ScheduledDueDate = schedule.NextDueDate,
            ScheduledTask = schedule.Task,
            CreatedBy = supervisor.UserId,
            AssignedTo = technician.UserId,
            Priority = priority,
            Status = WorkOrderStatus.Assigned,
            CreatedAt = utcNow
        };
    }

    public void Start(ActiveUser technician, DateTime utcNow)
    {
        RequireAssignee(technician);
        Require(WorkOrderStatus.Assigned);
        RequireTime(utcNow, CreatedAt);
        StartedAt = utcNow;
        Status = WorkOrderStatus.InProgress;
        Version++;
    }

    // Save the returned record in the same transaction.
    public MaintenanceRecord Complete(ActiveUser technician, string description, decimal otherCost,
        DateTime? downtimeStart, DateTime? downtimeEnd, DateTime utcNow)
    {
        RequireAssignee(technician);
        Require(WorkOrderStatus.InProgress);
        RequireTime(utcNow, StartedAt!.Value);
        if (!MaintenanceRequest.IsValidText(description))
            throw new ArgumentException("Enter visible maintenance details.", nameof(description));
        if (!IsValidCost(otherCost))
            throw new ArgumentOutOfRangeException(nameof(otherCost));
        var record = MaintenanceRecord.Create(WorkOrderId, downtimeStart, downtimeEnd, utcNow);

        MaintenanceDescription = description.Trim();
        OtherCost = otherCost;
        CompletedAt = utcNow;
        Status = WorkOrderStatus.Completed;
        Version++;
        return record;
    }

    public void Review(ActiveUser supervisor, DateTime utcNow)
    {
        RequireRole(supervisor, UserRole.Supervisor);
        Require(WorkOrderStatus.Completed);
        RequireTime(utcNow, CompletedAt!.Value);
        ReviewedBy = supervisor.UserId;
        ReviewedAt = utcNow;
        Status = WorkOrderStatus.Reviewed;
        Version++;
    }

    // Status, times and maintenance data stay as they are (D07). Save the returned event in the same transaction.
    public ActivityLog Reassign(ActiveUser supervisor, User technician, string reason, DateTime utcNow)
    {
        RequireRole(supervisor, UserRole.Supervisor);
        RequireTechnician(technician);
        if (!IsOpen)
            throw new InvalidOperationException("Only an open work order can be reassigned.");
        if (technician.UserId == AssignedTo)
            throw new ArgumentException("Choose a different technician.", nameof(technician));
        if (!MaintenanceRequest.IsValidText(reason))
            throw new ArgumentException("Enter a visible reason.", nameof(reason));
        RequireTime(utcNow, StartedAt ?? CreatedAt);

        var previous = AssignedTo;
        AssignedTo = technician.UserId;
        Version++;
        return ActivityLog.ForReassignment(supervisor, utcNow, this, previous, reason.Trim());
    }

    // Costs are in JOD, which has three decimals (D17).
    public static bool IsValidCost(decimal cost) =>
        cost is >= 0 and <= MaximumCost && decimal.Round(cost, 3) == cost;

    private void Require(WorkOrderStatus status)
    {
        if (Status != status)
            throw new InvalidOperationException($"The work order must be {status}.");
    }

    private void RequireAssignee(ActiveUser technician)
    {
        RequireRole(technician, UserRole.Technician);
        if (technician.UserId != AssignedTo)
            throw new InvalidOperationException("Only the assigned technician can do this.");
    }

    private static void RequireRole(ActiveUser user, UserRole role)
    {
        if (user.Role != role)
            throw new InvalidOperationException($"An active {role} is required.");
    }

    private static void RequireTechnician(User user)
    {
        if (!user.IsActive || user.Role != UserRole.Technician)
            throw new InvalidOperationException("Assign an active technician.");
    }

    private static void RequireTime(DateTime utcNow, DateTime earliest)
    {
        if (utcNow.Kind != DateTimeKind.Utc || utcNow < earliest)
            throw new ArgumentException("Invalid timestamp.", nameof(utcNow));
    }
}
