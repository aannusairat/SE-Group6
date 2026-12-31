using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Mms.Api.Domain;

namespace Mms.Api.Dtos;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class FacilityRequest
{
    [Range(1, int.MaxValue), JsonNumberHandling(JsonNumberHandling.Strict)]
    public required int ExpectedVersion { get; init; }

    [Required, VisibleLabel(150)]
    public required string Name { get; init; }

    [Required, VisibleLabel(200)]
    public required string Location { get; init; }

    [OptionalLabel(2000, true)]
    public string? Description { get; init; }

    [AccountEmail]
    public string? ContactEmail { get; init; }

    [OptionalLabel(30)]
    public string? ContactPhone { get; init; }

    public FacilityProfile Changes() => new(Name, Location, Description, ContactEmail, ContactPhone);
}

public sealed record FacilityResponse(int FacilityId, string Name, string Location, int Version,
    string? Description, string? ContactEmail, string? ContactPhone)
{
    public static FacilityResponse From(Facility f) =>
        new(f.FacilityId, f.Name, f.Location, f.Version, f.Description, f.ContactEmail, f.ContactPhone);
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class EquipmentRequest
{
    [Required, VisibleLabel(150)]
    public required string Name { get; init; }

    [OptionalLabel(2000, true)]
    public string? Description { get; init; }

    [Required, AllowedValues("Operational", "UnderMaintenance", "OutOfService")]
    public required string Status { get; init; }

    [OptionalLabel(100)]
    public string? Category { get; init; }

    [OptionalLabel(100)]
    public string? Manufacturer { get; init; }

    [OptionalLabel(100)]
    public string? Model { get; init; }

    [OptionalLabel(100)]
    public string? SerialNumber { get; init; }

    public DateOnly? InstallationDate { get; init; }

    [OptionalLabel(200)]
    public string? Location { get; init; }

    public EquipmentProfile Changes() => new(Name, Description, Enum.Parse<EquipmentStatus>(Status),
        Category, Manufacturer, Model, SerialNumber, InstallationDate, Location);
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class UpdateEquipmentRequest : EquipmentRequest
{
    [Range(1, int.MaxValue), JsonNumberHandling(JsonNumberHandling.Strict)]
    public required int ExpectedVersion { get; init; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class RegisterEquipmentRequest : EquipmentRequest, IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Category) || string.IsNullOrWhiteSpace(Location))
            yield return new ValidationResult("Category and location are required.");
    }
}

public sealed record EquipmentSummary(int EquipmentId, string AssetTag, string Name, string Status, int Version,
    string? Location);

public sealed record EquipmentCounts(int Total, int Operational, int UnderMaintenance, int OutOfService);

public sealed record EquipmentOption(int EquipmentId, string AssetTag, string Name, string? Location);

public sealed class SuggestionQuery
{
    [Required, AllowedValues("category", "location")]
    public string Field { get; init; } = "";

    [MaxLength(200)]
    public string? Search { get; init; }
}

public sealed record EquipmentResponse(int EquipmentId, string AssetTag, string Name, string? Description, string Status, int Version,
    string? Category, string? Manufacturer, string? Model, string? SerialNumber, DateOnly? InstallationDate,
    string? Location, DateTime? RegisteredAt)
{
    public static EquipmentResponse From(Equipment item) =>
        new(item.EquipmentId, item.AssetTag, item.Name, item.Description, item.Status.ToString(), item.Version,
            item.Category, item.Manufacturer, item.Model, item.SerialNumber, item.InstallationDate, item.Location, item.RegisteredAt);
}
