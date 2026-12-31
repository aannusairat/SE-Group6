using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Mms.Api.Dtos;

public enum ReadingState { Exceeded, WithinThreshold }

public sealed class ReadingQuery : PageQuery
{
    [AllowedValues(null, nameof(ReadingState.Exceeded), nameof(ReadingState.WithinThreshold))]
    public string? Status { get; init; }
}

public sealed record AlertResponse(int AlertId, string Message, DateTime GeneratedAt);

public sealed record ReadingResponse(int ReadingId, int EquipmentId, string AssetTag, string EquipmentName,
    string SensorType, string Unit, decimal ThresholdValue, decimal Value, DateTime RecordedAt, AlertResponse? Alert);

public sealed record ReadingCounts(int Total, int Exceeded, int WithinThreshold);

// The latest values are absent until the worker has stored a first reading.
public sealed record SensorResponse(int SensorId, string SensorType, string Unit, decimal ThresholdValue, bool IsActive,
    decimal? LatestValue, DateTime? LatestRecordedAt, bool? LatestExceeded);

// The file read by the setup command. A misspelled field is an error, not a silent default.
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record SensorDefinition(
    [property: JsonRequired] string AssetTag,
    [property: JsonRequired] string SensorType,
    [property: JsonRequired] string Unit,
    [property: JsonRequired] decimal ThresholdValue);
