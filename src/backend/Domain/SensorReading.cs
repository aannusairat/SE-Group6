namespace Mms.Api.Domain;

public sealed class SensorReading
{
    public const int Decimals = 3;
    public const decimal MaximumMagnitude = 999_999_999.999m;

    private SensorReading() { }

    public int ReadingId { get; private set; }
    public int SensorId { get; private set; }
    public decimal Value { get; private set; }
    public DateTime RecordedAt { get; private set; }
    // Present only when the value exceeded the threshold.
    public Alert? Alert { get; private set; }

    internal static SensorReading Create(int sensorId, decimal value, DateTime recordedAt, Alert? alert)
    {
        if (Math.Abs(value) > MaximumMagnitude || decimal.Round(value, Decimals) != value)
            throw new ArgumentOutOfRangeException(nameof(value));
        if (recordedAt.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Use a UTC time.", nameof(recordedAt));
        return new SensorReading { SensorId = sensorId, Value = value, RecordedAt = recordedAt, Alert = alert };
    }
}
