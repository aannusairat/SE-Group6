using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Mms.Api.Domain;

namespace Mms.Api.Services;

public sealed record EquipmentChanges(string Name, string? Description, EquipmentStatus Status);
public enum AssetResult { Saved, Missing, DuplicateTag, Unauthorized }

public sealed partial class AdministrationService
{
    public Task<Facility?> GetFacilityAsync(CancellationToken cancellationToken) =>
        db.Facilities.AsNoTracking().SingleOrDefaultAsync(cancellationToken);

    public Task<List<Equipment>> ListEquipmentAsync(CancellationToken cancellationToken) =>
        db.Equipment.AsNoTracking().OrderBy(e => e.AssetTag).ToListAsync(cancellationToken);

    public Task<Equipment?> GetEquipmentAsync(int id, CancellationToken cancellationToken) =>
        db.Equipment.AsNoTracking().SingleOrDefaultAsync(e => e.EquipmentId == id, cancellationToken);

    public async Task<AssetResult> UpdateFacilityAsync(ClaimsPrincipal actor, string name, string location,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if ((await auth.AuthorizeAsync(actor, cancellationToken))?.Role != UserRole.Administrator)
            return AssetResult.Unauthorized;

        var facility = await db.Facilities.SingleOrDefaultAsync(cancellationToken);
        if (facility is null)
            return AssetResult.Missing;

        facility.UpdateDetails(name, location);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return AssetResult.Saved;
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

        var equipment = new Equipment { AssetTag = tag };
        ApplyChanges(equipment, changes);
        db.Equipment.Add(equipment);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return AssetResult.Saved;
    }

    public async Task<AssetResult> UpdateEquipmentAsync(ClaimsPrincipal actor, int id, EquipmentChanges changes,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if ((await auth.AuthorizeAsync(actor, cancellationToken))?.Role != UserRole.Administrator)
            return AssetResult.Unauthorized;

        var equipment = await db.Equipment.SingleOrDefaultAsync(e => e.EquipmentId == id, cancellationToken);
        if (equipment is null)
            return AssetResult.Missing;

        ApplyChanges(equipment, changes);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return AssetResult.Saved;
    }

    private static void ApplyChanges(Equipment equipment, EquipmentChanges changes)
    {
        equipment.UpdateDetails(changes.Name, changes.Description);
        equipment.UpdateStatus(changes.Status);
    }
}
