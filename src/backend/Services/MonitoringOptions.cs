using System.ComponentModel.DataAnnotations;

namespace Mms.Api.Services;

public sealed class MonitoringOptions
{
    public const string Section = "Monitoring";

    // Seconds between simulation cycles. Zero turns the simulation off.
    [Range(0, 86400)]
    public int IntervalSeconds { get; init; } = 60;

    // The setup command reads this file. The build copies the reviewed config/sensors.json next to the application.
    [Required]
    public string SensorFile { get; init; } = Path.Combine(AppContext.BaseDirectory, "sensors.json");
}
