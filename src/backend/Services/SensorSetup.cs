using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Mms.Api.Data;
using Mms.Api.Domain;
using Mms.Api.Dtos;

namespace Mms.Api.Services;

public sealed record SensorSetupResult(int Registered, int Skipped, IReadOnlyList<string> MissingTags);

// Local setup command (D14, D16). It only adds sensors, so it can run again at any time.
public sealed class SensorSetup(MmsDbContext db)
{
    public async Task<SensorSetupResult> RunAsync(string file, CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(file);
        var definitions = await JsonSerializer.DeserializeAsync<List<SensorDefinition?>>(stream, JsonSerializerOptions.Web, cancellationToken);
        return await RegisterAsync(definitions ?? throw new JsonException("The sensor list is missing."), cancellationToken);
    }

    private async Task<SensorSetupResult> RegisterAsync(List<SensorDefinition?> definitions, CancellationToken cancellationToken)
    {
        // The writer lock covers the checks too, so two runs at once cannot add the same sensor.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var equipment = await db.Equipment.AsNoTracking()
            .ToDictionaryAsync(e => e.AssetTag, e => e.EquipmentId, StringComparer.OrdinalIgnoreCase, cancellationToken);
        var known = (await db.Sensors.AsNoTracking().Select(s => new { s.EquipmentId, s.SensorType }).ToListAsync(cancellationToken))
            .Select(s => Key(s.EquipmentId, s.SensorType)).ToHashSet();
        var listed = new HashSet<(string, string)>();
        var missing = new List<string>();
        var (registered, skipped) = (0, 0);

        foreach (var definition in definitions)
        {
            if (definition is null || string.IsNullOrWhiteSpace(definition.AssetTag))
                throw new ArgumentException("Every sensor needs an asset tag.");
            var tag = definition.AssetTag.Trim();
            var found = equipment.TryGetValue(tag, out var equipmentId);
            // Validates the entry even when its equipment is missing.
            var sensor = Create(found ? equipmentId : 1, definition);
            if (!listed.Add((tag.ToUpperInvariant(), sensor.SensorType.ToUpperInvariant())))
                throw new ArgumentException($"{tag} lists {sensor.SensorType} more than once.");
            if (!found)
                missing.Add(tag);
            else if (known.Contains(Key(equipmentId, sensor.SensorType)))
                skipped++;
            else
            {
                db.Sensors.Add(sensor);
                registered++;
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(registered, skipped, [.. missing.Distinct(StringComparer.OrdinalIgnoreCase)]);
    }

    private static Sensor Create(int equipmentId, SensorDefinition definition)
    {
        try
        {
            return Sensor.Register(equipmentId, definition.SensorType, definition.Unit, definition.ThresholdValue);
        }
        catch (ArgumentException error)
        {
            throw new ArgumentException($"Check the sensor type, unit and threshold of {definition.AssetTag} {definition.SensorType}.", error);
        }
    }

    private static (int, string) Key(int equipmentId, string sensorType) => (equipmentId, sensorType.ToUpperInvariant());
}
