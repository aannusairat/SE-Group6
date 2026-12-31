using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Mms.Api.Domain;

namespace Mms.Api.Dtos;

// Upcoming and Overdue describe active schedules only. A schedule due today is still upcoming.
public enum ScheduleState { Overdue, Upcoming, Inactive }

public sealed class ScheduleQuery : PageQuery
{
    [AllowedValues(null, nameof(ScheduleState.Overdue), nameof(ScheduleState.Upcoming), nameof(ScheduleState.Inactive))]
    public string? Status { get; init; }
}

public abstract class ScheduleRequest
{
    [Required, RequestText]
    public required string Task { get; init; }

    [Range(1, PreventiveMaintenanceSchedule.MaximumInterval), JsonNumberHandling(JsonNumberHandling.Strict)]
    public required int IntervalDays { get; init; }

    public abstract required DateOnly NextDueDate { get; init; }

    public ScheduleDetails Details() => new(Task, IntervalDays, NextDueDate);
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class CreateScheduleRequest : ScheduleRequest
{
    [Range(1, int.MaxValue), JsonNumberHandling(JsonNumberHandling.Strict)]
    public required int EquipmentId { get; init; }

    [DueDate]
    public override required DateOnly NextDueDate { get; init; }
}

// The equipment is not part of an update, because it is fixed after creation.
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class UpdateScheduleRequest : ScheduleRequest
{
    [Range(1, int.MaxValue), JsonNumberHandling(JsonNumberHandling.Strict)]
    public required int ExpectedVersion { get; init; }

    public required bool IsActive { get; init; }

    // The service checks it, because only the stored date may be past the limit.
    public override required DateOnly NextDueDate { get; init; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class CreatePreventiveOrderRequest
{
    [Range(1, int.MaxValue), JsonNumberHandling(JsonNumberHandling.Strict)]
    public required int ExpectedVersion { get; init; }

    public required DateOnly ExpectedDueDate { get; init; }

    [Range(1, int.MaxValue), JsonNumberHandling(JsonNumberHandling.Strict)]
    public required int TechnicianId { get; init; }

    [Required, AllowedValues(nameof(Domain.Priority.Low), nameof(Domain.Priority.Medium), nameof(Domain.Priority.High))]
    public required string Priority { get; init; }
}

public sealed class DueDateAttribute : ValidationAttribute
{
    public override bool IsValid(object? value) => value is DateOnly date && PreventiveMaintenanceSchedule.IsValidDueDate(date);
}

public sealed record ScheduleCounts(int Total, int Overdue, int Upcoming, int Inactive);

public sealed record ScheduleSummary(int ScheduleId, string AssetTag, string EquipmentName, string Task, int IntervalDays,
    DateOnly NextDueDate, string Status, int Version);

public sealed record ScheduleResponse(int ScheduleId, int EquipmentId, string AssetTag, string EquipmentName,
    string? EquipmentLocation, string EquipmentStatus, string Task, int IntervalDays, DateOnly NextDueDate,
    bool IsActive, string Status, int Version, int? LastWorkOrderId, DateOnly? LastDueDate);
