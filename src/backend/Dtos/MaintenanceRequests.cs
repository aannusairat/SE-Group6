using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Mms.Api.Domain;
using Mms.Api.Services;

namespace Mms.Api.Dtos;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class SubmitRequest
{
    [Range(1, int.MaxValue), JsonNumberHandling(JsonNumberHandling.Strict)]
    public required int EquipmentId { get; init; }

    [Required, RequestText]
    public required string Description { get; init; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class ApproveRequest { }

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class RejectRequest
{
    [Required, RequestText]
    public required string Reason { get; init; }
}

public sealed class RequestTextAttribute : ValidationAttribute
{
    public override bool IsValid(object? value) => MaintenanceRequest.IsValidText(value as string);
}

public sealed record RequestResponse(int RequestId, int EquipmentId, string AssetTag, string EquipmentName,
    string EquipmentStatus, int SubmittedBy, string TechnicianName, int? ReviewedBy, string Description,
    DateTime SubmittedAt, DateTime? RespondedAt, string Status, string? RejectionReason)
{
    public static RequestResponse From(RequestDetails details)
    {
        var request = details.Request;
        return new(request.RequestId, request.EquipmentId, details.AssetTag, details.EquipmentName,
            details.EquipmentStatus.ToString(), request.SubmittedBy, details.TechnicianName, request.ReviewedBy,
            request.Description, request.SubmittedAt, request.RespondedAt, request.Status.ToString(), request.RejectionReason);
    }
}
