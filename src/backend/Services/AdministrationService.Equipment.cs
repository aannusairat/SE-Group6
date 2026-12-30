using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Mms.Api.Domain;
using Mms.Api.Dtos;

namespace Mms.Api.Services;

public sealed record EquipmentChanges(string Name, string? Description, EquipmentStatus Status);
public enum AssetResult { Saved, Missing, DuplicateTag, Unauthorized, Stale }

public sealed partial class AdministrationService
{
    public Task<Facility?> GetFacilityAsync(CancellationToken cancellationToken) =>
        db.Facilities.AsNoTracking().SingleOrDefaultAsync(cancellationToken);

    public Task<PageResult<EquipmentSummary>> ListEquipmentAsync(EquipmentQuery page, CancellationToken cancellationToken)
    {
        var items = db.Equipment.AsNoTracking();
        if (page.Search?.Trim() is { Length: > 0 } search)
            items = items.Where(e => e.Name.Contains(search) || e.AssetTag.Contains(search));
        if (page.Status != null)
        {
            var status = Enum.Parse<EquipmentStatus>(page.Status);
            items = items.Where(e => e.Status == status);
        }

        var rows = items.OrderBy(e => e.AssetTag).ThenBy(e => e.EquipmentId)
            .Select(e => new EquipmentSummary(e.EquipmentId, e.AssetTag, e.Name, e.Status.ToString(), e.Version));
        return page.ReadAsync(rows, cancellationToken);
    }

    public Task<Equipment?> GetEquipmentAsync(int id, CancellationToken cancellationToken) =>
        db.Equipment.AsNoTracking().SingleOrDefaultAsync(e => e.EquipmentId == id, cancellationToken);

    public async Task<AssetResult> UpdateFacilityAsync(ClaimsPrincipal actor, string name, string location, int expectedVersion,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if ((await auth.AuthorizeAsync(actor, cancellationToken))?.Role != UserRole.Administrator)
            return AssetResult.Unauthorized;

        var facility = await db.Facilities.SingleOrDefaultAsync(cancellationToken);
        if (facility is null)
            return AssetResult.Missing;
        if (facility.Version != expectedVersion)
            return AssetResult.Stale;

        facility.UpdateDetails(name, location);
        return await SaveAssetAsync(transaction, cancellationToken);
    }

    public async Task<AssetResult> RegisterEquipmentAsync(ClaimsPrincipal actor, string assetTag,
        EquipmentChanges changes, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if ((await auth.AuthorizeAsync(actor, cancellationToken))?.Role != UserRole.Administrator)
            return AssetResult.Unauthorized;

        var tag = assetTag.Trim();
        if (await db.Equipment.AnyAsync(e => e.AssetTag == tag, cancellationToken))
            return AssetResult.DuplicateTag;
        if (!await db.Facilities.AnyAsync(cancellationToken))
            return AssetResult.Missing;

        var equipment = Equipment.Register(tag, changes.Name, changes.Description, changes.Status);
        db.Equipment.Add(equipment);
        return await SaveAssetAsync(transaction, cancellationToken);
    }

    public async Task<AssetResult> UpdateEquipmentAsync(ClaimsPrincipal actor, int id, EquipmentChanges changes, int expectedVersion,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if ((await auth.AuthorizeAsync(actor, cancellationToken))?.Role != UserRole.Administrator)
            return AssetResult.Unauthorized;

        var equipment = await db.Equipment.SingleOrDefaultAsync(e => e.EquipmentId == id, cancellationToken);
        if (equipment is null)
            return AssetResult.Missing;
        if (equipment.Version != expectedVersion)
            return AssetResult.Stale;

        equipment.Update(changes.Name, changes.Description, changes.Status);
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
