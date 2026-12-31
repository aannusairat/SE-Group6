using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Mms.Api.Domain;
using Mms.Api.Dtos;

namespace Mms.Api.Services;

public sealed partial class AdministrationService
{
    public async Task<PageResult<ActivityResponse>?> ListActivityAsync(ClaimsPrincipal actor, ActivityQuery page,
        CancellationToken cancellationToken)
    {
        if ((await auth.AuthorizeAsync(actor, cancellationToken))?.Role != UserRole.Administrator)
            return null;

        // Request decisions belong to the scoped request history, never to the general log.
        var entries = db.ActivityLogs.AsNoTracking().Where(a => a.RequestId == null);
        if (page.EventType != null)
        {
            var type = Enum.Parse<ActivityType>(page.EventType);
            entries = entries.Where(a => a.EventType == type);
        }
        if (page.From?.UtcDateTime is { } from)
            entries = entries.Where(a => a.OccurredAt >= from);
        if (page.Before?.UtcDateTime is { } before)
            entries = entries.Where(a => a.OccurredAt < before);

        var rows = from entry in entries
                   join user in db.Users on entry.ActorId equals user.UserId
                   from target in db.Users.Where(u => u.UserId == entry.TargetUserId).DefaultIfEmpty()
                   from facility in db.Facilities.Where(f => f.FacilityId == entry.FacilityId).DefaultIfEmpty()
                   from order in db.WorkOrders.Where(o => o.WorkOrderId == entry.WorkOrderId).DefaultIfEmpty()
                   from source in db.MaintenanceRequests.Where(r => r.RequestId == order!.RequestId).DefaultIfEmpty()
                   from schedule in db.Schedules.Where(s => s.ScheduleId == order!.ScheduleId).DefaultIfEmpty()
                   join item in db.Equipment on entry.EquipmentId ?? (int?)source!.EquipmentId ?? (int?)schedule!.EquipmentId equals item.EquipmentId into items
                   from equipment in items.DefaultIfEmpty()
                   from previous in db.Users.Where(u => u.UserId == entry.PreviousAssigneeId).DefaultIfEmpty()
                   from next in db.Users.Where(u => u.UserId == entry.NewAssigneeId).DefaultIfEmpty()
                   select new { entry, user, target, facility, equipment, previous, next };
        if (SearchPattern.Contains(page.Actor) is { } actorPattern)
            rows = rows.Where(x => EF.Functions.Like(x.user.FullName, actorPattern, SearchPattern.Escape)
                || EF.Functions.Like(x.user.Email, actorPattern, SearchPattern.Escape));
        if (SearchPattern.Contains(page.Search) is { } pattern)
            rows = rows.Where(x => EF.Functions.Like(x.target!.FullName, pattern, SearchPattern.Escape)
                || EF.Functions.Like(x.target.Email, pattern, SearchPattern.Escape)
                || EF.Functions.Like(x.facility!.Name, pattern, SearchPattern.Escape)
                || EF.Functions.Like(x.equipment!.Name, pattern, SearchPattern.Escape)
                || EF.Functions.Like(x.equipment.AssetTag, pattern, SearchPattern.Escape));

        var activity = rows.OrderByDescending(x => x.entry.OccurredAt).ThenByDescending(x => x.entry.ActivityId)
            .Select(x => new ActivityResponse(x.entry.ActivityId, x.entry.EventType.ToString(), x.entry.OccurredAt,
                x.entry.ActorId, x.user.FullName,
                (x.entry.TargetUserId ?? x.entry.FacilityId ?? x.entry.EquipmentId ?? x.entry.WorkOrderId)!.Value,
                x.target!.FullName ?? x.facility!.Name ?? x.equipment!.Name, x.equipment!.AssetTag, x.entry.Reason,
                x.previous!.FullName, x.next!.FullName));
        return await page.ReadAsync(activity, cancellationToken);
    }
}
