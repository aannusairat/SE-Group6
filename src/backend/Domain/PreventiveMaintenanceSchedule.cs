namespace Mms.Api.Domain;

public sealed record ScheduleDetails(string Task, int IntervalDays, DateOnly NextDueDate);

public sealed class PreventiveMaintenanceSchedule
{
    public const int MaximumInterval = 3650;
    public static readonly DateOnly EarliestDueDate = new(2000, 1, 1);
    public static readonly DateOnly LatestDueDate = new(2100, 12, 31);

    private PreventiveMaintenanceSchedule() { }

    public int ScheduleId { get; private set; }
    // Fixed after creation. Other equipment needs its own schedule, so earlier orders keep their equipment (BR-04).
    public int EquipmentId { get; private set; }
    public string Task { get; private set; } = "";
    public int IntervalDays { get; private set; }
    public DateOnly NextDueDate { get; private set; }
    public bool IsActive { get; private set; }
    public int Version { get; private set; } = 1;

    public static PreventiveMaintenanceSchedule Create(ActiveUser supervisor, int equipmentId, ScheduleDetails details)
    {
        RequireSupervisor(supervisor);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(equipmentId);
        if (!IsValidDueDate(details.NextDueDate))
            throw new ArgumentOutOfRangeException(nameof(details), "Invalid due date.");
        var schedule = new PreventiveMaintenanceSchedule { EquipmentId = equipmentId, IsActive = true };
        schedule.SetDetails(details);
        return schedule;
    }

    // Returns false and keeps the version when the normalized values are unchanged.
    public bool Update(ActiveUser supervisor, ScheduleDetails details, bool isActive)
    {
        RequireSupervisor(supervisor);
        if (!AcceptsDueDate(details.NextDueDate))
            throw new ArgumentOutOfRangeException(nameof(details), "Invalid due date.");
        var before = (Task, IntervalDays, NextDueDate, IsActive);
        SetDetails(details);
        IsActive = isActive;
        if (before == (Task, IntervalDays, NextDueDate, IsActive))
            return false;
        Version++;
        return true;
    }

    // Counts from the due date, not from today, so the planned rhythm stays the same (BR-07).
    // Save it in the same transaction as the order for the current due date.
    public void AdvanceDueDate()
    {
        if (!IsActive)
            throw new InvalidOperationException("Only an active schedule can create work orders.");
        NextDueDate = NextDueDate.AddDays(IntervalDays);
        Version++;
    }

    public static bool IsValidInterval(int days) => days is > 0 and <= MaximumInterval;

    public static bool IsValidDueDate(DateOnly date) => date >= EarliestDueDate && date <= LatestDueDate;

    // Creating an order can move the date past the limit (BR-07). That stored date may stay, but nobody can enter one.
    public bool AcceptsDueDate(DateOnly date) => date == NextDueDate || IsValidDueDate(date);

    private void SetDetails(ScheduleDetails details)
    {
        if (!MaintenanceRequest.IsValidText(details.Task))
            throw new ArgumentException("Enter a visible task.", nameof(details));
        if (!IsValidInterval(details.IntervalDays))
            throw new ArgumentOutOfRangeException(nameof(details), "Invalid interval.");
        Task = details.Task.Trim();
        IntervalDays = details.IntervalDays;
        NextDueDate = details.NextDueDate;
    }

    private static void RequireSupervisor(ActiveUser user)
    {
        if (user.Role != UserRole.Supervisor)
            throw new InvalidOperationException("An active supervisor is required.");
    }
}
