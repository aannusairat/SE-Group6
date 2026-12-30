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
        var items = await query.Skip((Page - 1) * PageSize).Take(PageSize + 1).ToListAsync(cancellationToken);
        var hasNext = items.Count > PageSize;
        if (hasNext)
            items.RemoveAt(PageSize);
        return new(items, Page, PageSize, hasNext);
    }
}

public sealed record PageResult<T>(List<T> Items, int Page, int PageSize, bool HasNext);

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
