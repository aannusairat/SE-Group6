using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text;
using System.Text.Json.Serialization;
using Mms.Api.Domain;
using Mms.Api.Services;

namespace Mms.Api.Dtos;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class FacilityRequest
{
    [Range(1, int.MaxValue), JsonNumberHandling(JsonNumberHandling.Strict)]
    public required int ExpectedVersion { get; init; }

    [Required, VisibleLabel(100)]
    public required string Name { get; init; }

    [Required, VisibleLabel(200)]
    public required string Location { get; init; }
}

public sealed record FacilityResponse(int FacilityId, string Name, string Location, int Version);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class EquipmentRequest
{
    [Required, VisibleLabel(100)]
    public required string Name { get; init; }

    [TrimmedLength(2000), RegularExpression(@"[^\x00]*")]
    public string? Description { get; init; }

    [Required, AllowedValues("Operational", "UnderMaintenance", "OutOfService")]
    public required string Status { get; init; }

    public EquipmentChanges Changes() => new(Name, Description, Enum.Parse<EquipmentStatus>(Status));
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class UpdateEquipmentRequest : EquipmentRequest
{
    [Range(1, int.MaxValue), JsonNumberHandling(JsonNumberHandling.Strict)]
    public required int ExpectedVersion { get; init; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class RegisterEquipmentRequest : EquipmentRequest
{
    [Required, MaxLength(64), VisibleAssetTag]
    public required string AssetTag { get; init; }
}

public sealed class VisibleAssetTagAttribute : ValidationAttribute
{
    public override bool IsValid(object? value)
    {
        if (value is not string tag)
            return false;

        var hasBase = false;
        foreach (var rune in tag.EnumerateRunes())
        {
            var category = Rune.GetUnicodeCategory(rune);
            if (category is UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.OtherNotAssigned
                || IsInvisible(rune.Value))
                return false;

            // Combining marks are valid alongside a base, including Arabic diacritics.
            if (!Rune.IsWhiteSpace(rune) && category is not (UnicodeCategory.NonSpacingMark
                or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark))
                hasBase = true;
        }
        return hasBase;
    }

    // Non-format characters that can render as blanks or silently alter adjacent glyphs.
    private static bool IsInvisible(int codePoint) => codePoint is
        0x034F or 0x115F or 0x1160 or 0x2800 or 0x3164 or 0xFFA0
        or (>= 0x17B4 and <= 0x17B5) or (>= 0x180B and <= 0x180F)
        or (>= 0xFE00 and <= 0xFE0F) or (>= 0xE0100 and <= 0xE01EF);
}

public sealed record EquipmentSummary(int EquipmentId, string AssetTag, string Name, string Status, int Version);

public sealed record EquipmentResponse(int EquipmentId, string AssetTag, string Name, string? Description, string Status, int Version)
{
    public static EquipmentResponse From(Equipment item) =>
        new(item.EquipmentId, item.AssetTag, item.Name, item.Description, item.Status.ToString(), item.Version);
}
