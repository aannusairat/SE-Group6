using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Mms.Api.Domain;

namespace Mms.Api.Dtos;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class SubmitRequest
{
    [Range(1, int.MaxValue), JsonNumberHandling(JsonNumberHandling.Strict)]
    public required int EquipmentId { get; init; }

    public required Guid SubmissionId { get; init; }

    [Required, RequestText]
    public required string Description { get; init; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class ApproveRequest
{
    [Range(1, int.MaxValue), JsonNumberHandling(JsonNumberHandling.Strict)]
    public required int ExpectedVersion { get; init; }

    [Range(1, int.MaxValue), JsonNumberHandling(JsonNumberHandling.Strict)]
    public required int ExpectedCycle { get; init; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class RejectRequest : ApproveRequest
{
    [Required, RequestText]
    public required string Reason { get; init; }
}

public sealed class RequestTextAttribute : ValidationAttribute
{
    public override bool IsValid(object? value) => MaintenanceRequest.IsValidText(value as string);
}

public sealed record RequestSummary(int RequestId, string AssetTag, string EquipmentName, string EquipmentStatus,
    string TechnicianName, string Description, DateTime SubmittedAt, DateTime? RespondedAt, string Status,
    string? RejectionReason, int Version, int ReviewCycle);

public sealed record RequestResponse(int RequestId, int EquipmentId, string AssetTag, string EquipmentName,
    string EquipmentStatus, int SubmittedBy, string TechnicianName, int? ReviewedBy, string Description,
    DateTime SubmittedAt, DateTime? RespondedAt, string Status, string? RejectionReason, int Version, int ReviewCycle);
