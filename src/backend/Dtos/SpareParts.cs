using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Mms.Api.Domain;

namespace Mms.Api.Dtos;

public sealed class SparePartQuery : PageQuery { }

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class SaveSparePartRequest
{
    [Required, VisibleLabel(SparePart.MaximumNameLength)]
    public required string Name { get; init; }

    [OptionalLabel(SparePart.MaximumDescriptionLength, true)]
    public string? Description { get; init; }

    [WorkCost, JsonNumberHandling(JsonNumberHandling.Strict)]
    public required decimal UnitPrice { get; init; }

    [Range(0, int.MaxValue), JsonNumberHandling(JsonNumberHandling.Strict)]
    public required int StockQuantity { get; init; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class UpdateSparePartRequest : SaveSparePartRequest
{
    [Range(1, int.MaxValue), JsonNumberHandling(JsonNumberHandling.Strict)]
    public required int ExpectedVersion { get; init; }
}

public sealed record SparePartResponse(int SparePartId, string Name, string? Description, decimal? UnitPrice,
    int StockQuantity, int Version);
