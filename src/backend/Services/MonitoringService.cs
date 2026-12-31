using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Mms.Api.Data;
using Mms.Api.Domain;
using Mms.Api.Dtos;

namespace Mms.Api.Services;

// Reads only. The internal worker is the only writer of readings and alerts.
public sealed class MonitoringService(MmsDbContext db, AuthService auth)
{
    public async Task<PageResult<ReadingResponse>?> ListReadingsAsync(ClaimsPrincipal actor, ReadingQuery page,
        CancellationToken cancellationToken)
    {
        if (!await CanMonitorAsync(actor, cancellationToken))
            return null;

        var readings = db.SensorReadings.AsNoTracking();
        readings = page.Status switch
        {
            nameof(ReadingState.Exceeded) => readings.Where(r => r.Alert != null),
            nameof(ReadingState.WithinThreshold) => readings.Where(r => r.Alert == null),
            _ => readings
        };
        var rows = from reading in readings
                   join sensor in db.Sensors on reading.SensorId equals sensor.SensorId
                   join equipment in db.Equipment on sensor.EquipmentId equals equipment.EquipmentId
                   select new { reading, sensor, equipment };
        if (SearchPattern.Contains(page.Search) is { } pattern)
            rows = rows.Where(x => EF.Functions.Like(x.equipment.AssetTag, pattern, SearchPattern.Escape)
                || EF.Functions.Like(x.equipment.Name, pattern, SearchPattern.Escape)
                || EF.Functions.Like(x.sensor.SensorType, pattern, SearchPattern.Escape));

        var newest = rows.OrderByDescending(x => x.reading.ReadingId)
            .Select(x => new ReadingResponse(x.reading.ReadingId, x.equipment.EquipmentId, x.equipment.AssetTag, x.equipment.Name,
                x.sensor.SensorType, x.sensor.Unit, x.sensor.ThresholdValue, x.reading.Value, x.reading.RecordedAt,
                x.reading.Alert == null ? null
                    : new AlertResponse(x.reading.Alert.AlertId, x.reading.Alert.Message, x.reading.Alert.GeneratedAt)));
        return await page.ReadAsync(newest, cancellationToken);
    }

    public async Task<ReadingCounts?> CountReadingsAsync(ClaimsPrincipal actor, CancellationToken cancellationToken)
    {
        if (!await CanMonitorAsync(actor, cancellationToken))
            return null;
        // Alerts first. A cycle between the two reads can then only add to the total.
        var exceeded = await db.Alerts.CountAsync(cancellationToken);
        var total = await db.SensorReadings.CountAsync(cancellationToken);
        return new(total, exceeded, total - exceeded);
    }

    public async Task<List<SensorResponse>?> ListEquipmentSensorsAsync(ClaimsPrincipal actor, int equipmentId,
        CancellationToken cancellationToken)
    {
        if (!await CanMonitorAsync(actor, cancellationToken)
            || !await db.Equipment.AnyAsync(e => e.EquipmentId == equipmentId, cancellationToken))
            return null;
        var sensors = from sensor in db.Sensors.AsNoTracking()
                      where sensor.EquipmentId == equipmentId
                      orderby sensor.SensorType
                      // The newest stored reading, as in the list. The clock can move back, so the time does not decide.
                      // "+ 0" keeps SQLite off the sensor index, which would read the whole history. It walks back from
                      // the newest reading instead and stops at the first match.
                      join reading in db.SensorReadings on db.SensorReadings.Where(r => r.SensorId + 0 == sensor.SensorId)
                          .OrderByDescending(r => r.ReadingId).Select(r => (int?)r.ReadingId).FirstOrDefault()
                          equals (int?)reading.ReadingId into newest
                      from latest in newest.DefaultIfEmpty()
                      select new SensorResponse(sensor.SensorId, sensor.SensorType, sensor.Unit, sensor.ThresholdValue, sensor.IsActive,
                          latest == null ? null : latest.Value, latest == null ? null : latest.RecordedAt,
                          latest == null ? null : latest.Alert != null);
        return await sensors.ToListAsync(cancellationToken);
    }

    private async Task<bool> CanMonitorAsync(ClaimsPrincipal actor, CancellationToken cancellationToken) =>
        (await auth.AuthorizeAsync(actor, cancellationToken))?.Role is UserRole.Administrator or UserRole.Supervisor;
}
