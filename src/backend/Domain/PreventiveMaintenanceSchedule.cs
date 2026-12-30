namespace Mms.Api.Domain;

// Created in v0.5.0 so that WORK_ORDER can reference it (D14). Its functions belong to v0.6.0.
public sealed class PreventiveMaintenanceSchedule
{
    private PreventiveMaintenanceSchedule() { }

    public int ScheduleId { get; private set; }
    public int EquipmentId { get; private set; }
    public string Task { get; private set; } = "";
    public int IntervalDays { get; private set; }
    public DateOnly NextDueDate { get; private set; }
    public bool IsActive { get; private set; }
    public int Version { get; private set; } = 1;
}
