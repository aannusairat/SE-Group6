using System.ComponentModel.DataAnnotations;
using Mms.Api.Domain;

namespace Mms.Api.Dtos;

public sealed class ActivityQuery : PageQuery
{
    [MaxLength(200)]
    public string? Actor { get; init; }

    [AllowedValues(null, nameof(ActivityType.UserCreated), nameof(ActivityType.UserUpdated),
        nameof(ActivityType.RoleChanged), nameof(ActivityType.UserDeactivated), nameof(ActivityType.UserReactivated),
        nameof(ActivityType.PasswordReset), nameof(ActivityType.PasswordChanged), nameof(ActivityType.FacilityUpdated),
        nameof(ActivityType.EquipmentRegistered), nameof(ActivityType.EquipmentUpdated),
        nameof(ActivityType.WorkOrderReassigned))]
    public string? EventType { get; init; }

    public DateTimeOffset? From { get; init; }

    // Exclusive, so a caller can cover a whole local day.
    public DateTimeOffset? Before { get; init; }
}

// A work order is named after its equipment. Only a reassignment has a reason and assignees.
public sealed record ActivityResponse(int ActivityId, string EventType, DateTime OccurredAt, int ActorId,
    string ActorName, int TargetId, string TargetName, string? AssetTag, string? Reason,
    string? PreviousAssigneeName, string? NewAssigneeName);
