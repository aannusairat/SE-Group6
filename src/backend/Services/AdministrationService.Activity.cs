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
                   from equipment in db.Equipment.Where(e => e.EquipmentId == entry.EquipmentId).DefaultIfEmpty()
                   select new { entry, user, target, facility, equipment };
        if (page.Actor?.Trim() is { Length: > 0 } name)
            rows = rows.Where(x => x.user.FullName.Contains(name) || x.user.Email.Contains(name));
        if (page.Search?.Trim() is { Length: > 0 } search)
            rows = rows.Where(x => x.target!.FullName.Contains(search) || x.target.Email.Contains(search)
                || x.facility!.Name.Contains(search)
                || x.equipment!.Name.Contains(search) || x.equipment.AssetTag.Contains(search));

        var activity = rows.OrderByDescending(x => x.entry.OccurredAt).ThenByDescending(x => x.entry.ActivityId)
            .Select(x => new ActivityResponse(x.entry.ActivityId, x.entry.EventType.ToString(), x.entry.OccurredAt,
                x.entry.ActorId, x.user.FullName,
                (x.entry.TargetUserId ?? x.entry.FacilityId ?? x.entry.EquipmentId)!.Value,
                x.target!.FullName ?? x.facility!.Name ?? x.equipment!.Name, x.equipment!.AssetTag));
        return await page.ReadAsync(activity, cancellationToken);
    }
}
