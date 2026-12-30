using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Mms.Api.Domain;

namespace Mms.Api.Dtos;

public class PageQuery
{
    [Range(1, int.MaxValue / 100)]
    public int Page { get; init; } = 1;

    [Range(1, 100)]
    public int PageSize { get; init; } = 50;

    [MaxLength(200)]
    public string? Search { get; init; }

    public async Task<PageResult<T>> ReadAsync<T>(IQueryable<T> query, CancellationToken cancellationToken)
    {
        var skipped = (Page - 1) * PageSize;
        var items = await query.Skip(skipped).Take(PageSize + 1).ToListAsync(cancellationToken);
        var hasNext = items.Count > PageSize;
        if (hasNext)
            items.RemoveAt(PageSize);
        // The last page already gives the total. Any other page needs a count.
        var total = !hasNext && (items.Count > 0 || skipped == 0)
            ? skipped + items.Count
            : await query.CountAsync(cancellationToken);
        return new(items, Page, PageSize, hasNext, total);
    }
}

public sealed record PageResult<T>(List<T> Items, int Page, int PageSize, bool HasNext, int TotalCount);

public sealed class UserQuery : PageQuery
{
    [AllowedValues(null, nameof(UserRole.Administrator), nameof(UserRole.Supervisor), nameof(UserRole.Technician))]
    public string? Role { get; init; }

    public bool? IsActive { get; init; }
}

public sealed class EquipmentQuery : PageQuery
{
    [AllowedValues(null, nameof(EquipmentStatus.Operational), nameof(EquipmentStatus.UnderMaintenance), nameof(EquipmentStatus.OutOfService))]
    public string? Status { get; init; }
}

public sealed class RequestQuery : PageQuery
{
    [AllowedValues(null, nameof(RequestStatus.Pending), nameof(RequestStatus.Approved), nameof(RequestStatus.Rejected))]
    public string? Status { get; init; }
}
