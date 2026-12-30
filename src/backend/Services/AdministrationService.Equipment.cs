using System.Security.Claims;
using System.Globalization;
using System.Numerics;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Mms.Api.Domain;
using Mms.Api.Dtos;

namespace Mms.Api.Services;

public enum AssetResult { Saved, Missing, TagExhausted, Unauthorized, Stale, InvalidProfile }

public sealed partial class AdministrationService
{
    public Task<Facility?> GetFacilityAsync(CancellationToken cancellationToken) =>
        db.Facilities.AsNoTracking().SingleOrDefaultAsync(cancellationToken);

    public Task<PageResult<EquipmentSummary>> ListEquipmentAsync(EquipmentQuery page, CancellationToken cancellationToken)
    {
        var items = db.Equipment.AsNoTracking();
        if (SearchPattern.Contains(page.Search) is { } pattern)
            items = items.Where(e => EF.Functions.Like(e.Name, pattern, SearchPattern.Escape)
                || EF.Functions.Like(e.AssetTag, pattern, SearchPattern.Escape));
        if (page.Status != null)
        {
            var status = Enum.Parse<EquipmentStatus>(page.Status);
            items = items.Where(e => e.Status == status);
        }

        var rows = items.OrderBy(e => e.AssetTag).ThenBy(e => e.EquipmentId)
            .Select(e => new EquipmentSummary(e.EquipmentId, e.AssetTag, e.Name, e.Status.ToString(), e.Version, e.Location));
        return page.ReadAsync(rows, cancellationToken);
    }

    public async Task<EquipmentCounts> CountEquipmentAsync(CancellationToken cancellationToken)
    {
        var counts = await db.Equipment.GroupBy(e => e.Status).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Key, g => g.Count, cancellationToken);
        return new(counts.Values.Sum(), counts.GetValueOrDefault(EquipmentStatus.Operational),
            counts.GetValueOrDefault(EquipmentStatus.UnderMaintenance), counts.GetValueOrDefault(EquipmentStatus.OutOfService));
    }

    public Task<PageResult<EquipmentOption>> ListEquipmentOptionsAsync(PageQuery page, CancellationToken cancellationToken)
    {
        var items = db.Equipment.AsNoTracking();
        if (SearchPattern.Contains(page.Search) is { } pattern)
            items = items.Where(e => EF.Functions.Like(e.Name, pattern, SearchPattern.Escape)
                || EF.Functions.Like(e.AssetTag, pattern, SearchPattern.Escape));

        var options = items.OrderBy(e => e.AssetTag).ThenBy(e => e.EquipmentId)
            .Select(e => new EquipmentOption(e.EquipmentId, e.AssetTag, e.Name, e.Location));
        return page.ReadAsync(options, cancellationToken);
    }

    public Task<List<string>> SuggestEquipmentValuesAsync(SuggestionQuery query, CancellationToken cancellationToken)
    {
        var values = db.Equipment.Select(e => query.Field == "location" ? e.Location : e.Category).Where(v => v != null);
        if (SearchPattern.Contains(query.Search) is { } pattern)
            values = values.Where(v => EF.Functions.Like(v!, pattern, SearchPattern.Escape));
        return values.Select(v => v!).Distinct().OrderBy(v => v).Take(20).ToListAsync(cancellationToken);
    }

    public Task<Equipment?> GetEquipmentAsync(int id, CancellationToken cancellationToken) =>
        db.Equipment.AsNoTracking().SingleOrDefaultAsync(e => e.EquipmentId == id, cancellationToken);

    public async Task<AssetResult> UpdateFacilityAsync(ClaimsPrincipal actor, FacilityProfile profile, int expectedVersion,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var administrator = await auth.AuthorizeAsync(actor, cancellationToken);
        if (administrator?.Role != UserRole.Administrator)
            return AssetResult.Unauthorized;

        var facility = await db.Facilities.SingleOrDefaultAsync(cancellationToken);
        if (facility is null)
            return AssetResult.Missing;
        if (facility.Version != expectedVersion)
            return AssetResult.Stale;

        if (!facility.UpdateDetails(profile))
            return AssetResult.Saved;
        db.ActivityLogs.Add(ActivityLog.ForFacility(administrator, clock.GetUtcNow().UtcDateTime, facility.FacilityId));
        return await SaveAssetAsync(transaction, cancellationToken);
    }

    public async Task<(AssetResult Result, Equipment? Item)> RegisterEquipmentAsync(ClaimsPrincipal actor,
        EquipmentProfile profile, CancellationToken cancellationToken)
    {
        BigInteger next = 1;
        while (true)
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            var administrator = await auth.AuthorizeAsync(actor, cancellationToken);
            if (administrator?.Role != UserRole.Administrator)
                return (AssetResult.Unauthorized, null);
            if (!await db.Facilities.AnyAsync(cancellationToken))
                return (AssetResult.Missing, null);

            var tags = db.Equipment.AsNoTracking().Where(e => e.AssetTag.StartsWith("EQP-")).Select(e => e.AssetTag);
            await foreach (var tag in tags.AsAsyncEnumerable().WithCancellation(cancellationToken))
            {
                var suffix = tag[4..];
                if (tag.StartsWith("EQP-", StringComparison.Ordinal) && suffix.Length >= 6
                    && (suffix.Length == 6 || suffix[0] != '0') && suffix.All(char.IsAsciiDigit)
                    && BigInteger.TryParse(suffix, NumberStyles.None, CultureInfo.InvariantCulture, out var number))
                    next = BigInteger.Max(next, number + 1);
            }

            var candidate = "EQP-" + next.ToString("D6", CultureInfo.InvariantCulture);
            if (candidate.Length > 64)
                return (AssetResult.TagExhausted, null);
            if (await db.Equipment.AnyAsync(e => e.AssetTag == candidate, cancellationToken))
            {
                next++;
                continue;
            }

            var now = clock.GetUtcNow().UtcDateTime;
            var equipment = Equipment.Register(candidate, profile, now);
            db.Equipment.Add(equipment);
            try
            {
                await db.SaveChangesAsync(cancellationToken);
                db.ActivityLogs.Add(ActivityLog.ForEquipment(administrator, now,
                    ActivityType.EquipmentRegistered, equipment.EquipmentId));
                await db.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return (AssetResult.Saved, equipment);
            }
            catch (DbUpdateException error) when (error.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 })
            {
                db.Entry(equipment).State = EntityState.Detached;
                next++;
            }
        }
    }

    public async Task<AssetResult> UpdateEquipmentAsync(ClaimsPrincipal actor, int id, EquipmentProfile changes, int expectedVersion,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var administrator = await auth.AuthorizeAsync(actor, cancellationToken);
        if (administrator?.Role != UserRole.Administrator)
            return AssetResult.Unauthorized;

        var equipment = await db.Equipment.SingleOrDefaultAsync(e => e.EquipmentId == id, cancellationToken);
        if (equipment is null)
            return AssetResult.Missing;
        if (equipment.Version != expectedVersion)
            return AssetResult.Stale;

        if (!equipment.CanUpdate(changes))
            return AssetResult.InvalidProfile;
        if (!equipment.Update(changes))
            return AssetResult.Saved;
        db.ActivityLogs.Add(ActivityLog.ForEquipment(administrator, clock.GetUtcNow().UtcDateTime,
            ActivityType.EquipmentUpdated, equipment.EquipmentId));
        return await SaveAssetAsync(transaction, cancellationToken);
    }

    private async Task<AssetResult> SaveAssetAsync(IDbContextTransaction transaction,
        CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return AssetResult.Saved;
        }
        catch (DbUpdateConcurrencyException)
        {
            return AssetResult.Stale;
        }
    }
}
