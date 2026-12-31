using System.Globalization;

namespace Mms.Api.Domain;

// A simulated sensor on one equipment record. The setup command creates it from the reviewed configuration.
public sealed class Sensor
{
    public const int MaximumTypeLength = 50;
    public const int MaximumUnitLength = 20;
    public const decimal MaximumThreshold = 1_000_000m;

    private Sensor() { }

    public int SensorId { get; private set; }
    public int EquipmentId { get; private set; }
    public string SensorType { get; private set; } = string.Empty;
    public string Unit { get; private set; } = string.Empty;
    public decimal ThresholdValue { get; private set; }
    public bool IsActive { get; private set; } = true;

    public static Sensor Register(int equipmentId, string sensorType, string unit, decimal thresholdValue)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(equipmentId);
        if (!IsValidThreshold(thresholdValue))
            throw new ArgumentOutOfRangeException(nameof(thresholdValue));
        return new Sensor
        {
            EquipmentId = equipmentId,
            SensorType = VisibleText.Require(sensorType, MaximumTypeLength),
            Unit = VisibleText.Require(unit, MaximumUnitLength),
            ThresholdValue = thresholdValue
        };
    }

    public static bool IsValidThreshold(decimal value) =>
        value is > 0 and <= MaximumThreshold && decimal.Round(value, SensorReading.Decimals) == value;

    // A value equal to the threshold has not exceeded it (BR-11).
    public bool CheckThreshold(decimal value) => value > ThresholdValue;

    // The reading and its alert are one unit, so they are always saved together.
    public SensorReading RecordReading(decimal value, DateTime utcNow)
    {
        if (!IsActive)
            throw new InvalidOperationException("The sensor is not active.");
        var alert = CheckThreshold(value)
            ? Alert.Create(string.Create(CultureInfo.InvariantCulture,
                $"{SensorType} {value:0.###} {Unit} exceeded the threshold of {ThresholdValue:0.###} {Unit}."), utcNow)
            : null;
        return SensorReading.Create(SensorId, value, utcNow, alert);
    }
}
