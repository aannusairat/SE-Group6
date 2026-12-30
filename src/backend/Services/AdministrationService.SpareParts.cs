using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Mms.Api.Domain;
using Mms.Api.Dtos;

namespace Mms.Api.Services;

public enum SparePartResult { Saved, Unauthorized, Missing, Stale }

public sealed partial class AdministrationService
{
    public async Task<SparePartResponse?> GetSparePartAsync(ClaimsPrincipal actor, int id,
        CancellationToken cancellationToken)
    {
        var user = await auth.AuthorizeAsync(actor, cancellationToken);
        if (user is null)
            return null;
        if (user.Role == UserRole.Technician && !await db.WorkOrders.AsNoTracking().AnyAsync(o =>
                o.AssignedTo == user.UserId && o.Status == WorkOrderStatus.InProgress, cancellationToken))
            return null;
        if (user.Role is not (UserRole.Administrator or UserRole.Supervisor or UserRole.Technician))
            return null;
        return await db.SpareParts.AsNoTracking().Where(p => p.SparePartId == id)
            .Select(p => new SparePartResponse(p.SparePartId, p.Name, p.Description, p.UnitPrice, p.StockQuantity, p.Version))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<PageResult<SparePartResponse>?> ListSparePartsAsync(ClaimsPrincipal actor,
        SparePartQuery page, CancellationToken cancellationToken)
    {
        var user = await auth.AuthorizeAsync(actor, cancellationToken);
        if (user is null || user.Role is not (UserRole.Administrator or UserRole.Supervisor or UserRole.Technician))
            return null;
        if (user.Role == UserRole.Technician && !await db.WorkOrders.AsNoTracking().AnyAsync(o =>
                o.AssignedTo == user.UserId && o.Status == WorkOrderStatus.InProgress, cancellationToken))
            return null;

        var parts = db.SpareParts.AsNoTracking();
        if (SearchPattern.Contains(page.Search) is { } pattern)
            parts = parts.Where(p => EF.Functions.Like(p.Name, pattern, SearchPattern.Escape)
                || EF.Functions.Like(p.Description!, pattern, SearchPattern.Escape));
        var canSeePrices = user.Role is UserRole.Administrator or UserRole.Supervisor;
        var rows = parts.OrderBy(p => p.Name).ThenBy(p => p.SparePartId)
            .Select(p => new SparePartResponse(p.SparePartId, p.Name, p.Description,
                canSeePrices ? p.UnitPrice : null, p.StockQuantity, p.Version));
        return await page.ReadAsync(rows, cancellationToken);
    }

    public async Task<(SparePartResult Result, SparePartResponse? Item)> CreateSparePartAsync(ClaimsPrincipal actor,
        SaveSparePartRequest input, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var administrator = await auth.AuthorizeAsync(actor, cancellationToken);
        if (administrator?.Role != UserRole.Administrator)
            return (SparePartResult.Unauthorized, null);

        var part = SparePart.Create(input.Name, input.Description, input.UnitPrice, input.StockQuantity);
        db.SpareParts.Add(part);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return (SparePartResult.Saved,
            new(part.SparePartId, part.Name, part.Description, part.UnitPrice, part.StockQuantity, part.Version));
    }

    public async Task<SparePartResult> UpdateSparePartAsync(ClaimsPrincipal actor, int id, int expectedVersion,
        SaveSparePartRequest input, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var administrator = await auth.AuthorizeAsync(actor, cancellationToken);
        if (administrator?.Role != UserRole.Administrator)
            return SparePartResult.Unauthorized;

        var part = await db.SpareParts.SingleOrDefaultAsync(p => p.SparePartId == id, cancellationToken);
        if (part is null)
            return SparePartResult.Missing;
        if (part.Version != expectedVersion)
            return SparePartResult.Stale;
        if (!part.Update(expectedVersion, input.Name, input.Description, input.UnitPrice, input.StockQuantity))
            return SparePartResult.Saved;

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return SparePartResult.Saved;
        }
        catch (DbUpdateConcurrencyException)
        {
            return SparePartResult.Stale;
        }
    }
}
