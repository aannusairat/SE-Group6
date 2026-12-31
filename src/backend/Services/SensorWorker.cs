using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Mms.Api.Data;
using Mms.Api.Domain;

namespace Mms.Api.Services;

public sealed class SensorWorker(MmsDbContext db, TimeProvider clock, Random random, ILogger<SensorWorker> logger)
{
    private const int UniqueConstraintFailed = 2067;
    private const int Attempts = 2;
    private const int BusyTimeoutSeconds = 5;

    public async Task RunCycleAsync(CancellationToken cancellationToken)
    {
        // Give up on a locked database sooner than a user request, so shutdown is not held up.
        ((SqliteConnection)db.Database.GetDbConnection()).DefaultTimeout = BusyTimeoutSeconds;

        // One sample time for the whole cycle. A retry reuses it, so a reading cannot be stored twice.
        var sampledAt = clock.GetUtcNow().UtcDateTime;
        var sensors = await db.Sensors.AsNoTracking().Where(s => s.IsActive).OrderBy(s => s.SensorId)
            .ToListAsync(cancellationToken);
        foreach (var sensor in sensors)
            await SaveAsync(sensor.RecordReading(GenerateValue(sensor), sampledAt), cancellationToken);
    }

    // One transaction saves the reading and its alert. One failing sensor does not stop the others.
    private async Task SaveAsync(SensorReading reading, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                db.SensorReadings.Add(reading);
                await db.SaveChangesAsync(cancellationToken);
                return;
            }
            catch (DbUpdateException error) when (error.InnerException is SqliteException { SqliteExtendedErrorCode: UniqueConstraintFailed })
            {
                logger.LogInformation("Sensor {SensorId} already has a reading for this sample time.", reading.SensorId);
                return;
            }
            catch (Exception error) when (!cancellationToken.IsCancellationRequested)
            {
                if (attempt == Attempts)
                {
                    logger.LogError(error, "The reading of sensor {SensorId} was not saved.", reading.SensorId);
                    return;
                }
            }
            finally
            {
                db.ChangeTracker.Clear();
            }
        }
    }

    // Most values stay between 60% and 95% of the threshold. About 3% exceed it by 2% to 20%.
    internal decimal GenerateValue(Sensor sensor)
    {
        var ratio = random.NextDouble() < 0.03 ? 1.02 + 0.18 * random.NextDouble() : 0.60 + 0.35 * random.NextDouble();
        return decimal.Round(sensor.ThresholdValue * (decimal)ratio, SensorReading.Decimals);
    }
}
