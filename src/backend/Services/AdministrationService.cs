using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Mms.Api.Data;
using Mms.Api.Domain;
using Mms.Api.Dtos;

namespace Mms.Api.Services;

public sealed class AccountChanges(string fullName, string email, UserRole role, string? password, UserProfile? profile = null)
{
    public UserProfile Profile { get; } = profile ?? new(null, null);
    public string FullName { get; } = fullName;
    public string Email { get; } = email;
    public UserRole Role { get; } = role;
    public string? Password { get; } = password;
}

public enum AccountResult { Saved, Missing, DuplicateEmail, Unauthorized, LastAdministrator, Stale, InvalidState, OwnPassword, OpenAssignments }

public sealed partial class AdministrationService(MmsDbContext db, IPasswordHasher<User> hasher,
    AuthService auth, SessionStore sessions, TimeProvider clock)
{
    public Task<PageResult<UserResponse>> ListAsync(UserQuery page, CancellationToken cancellationToken)
    {
        var users = db.Users.AsNoTracking();
        if (SearchPattern.Contains(page.Search) is { } pattern)
            users = users.Where(u => EF.Functions.Like(u.FullName, pattern, SearchPattern.Escape)
                || EF.Functions.Like(u.Email, pattern, SearchPattern.Escape));
        if (page.Role != null)
        {
            var role = Enum.Parse<UserRole>(page.Role);
            users = users.Where(u => u.Role == role);
        }
        if (page.IsActive.HasValue)
            users = users.Where(u => u.IsActive == page.IsActive.Value);

        var rows = users.OrderBy(u => u.FullName).ThenBy(u => u.UserId)
            .Select(u => new UserResponse(u.UserId, u.FullName, u.Email, u.Role.ToString(), u.IsActive, u.Version,
                u.PhoneNumber, u.Specialization, u.CreatedAt, u.LastLoginAt));
        return page.ReadAsync(rows, cancellationToken);
    }

    public async Task<UserCounts> CountUsersAsync(CancellationToken cancellationToken)
    {
        var counts = await db.Users.GroupBy(u => u.IsActive).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Key, g => g.Count, cancellationToken);
        return new(counts.Values.Sum(), counts.GetValueOrDefault(true), counts.GetValueOrDefault(false));
    }

    public Task<UserResponse?> GetUserAsync(int id, CancellationToken cancellationToken) =>
        db.Users.AsNoTracking().Where(u => u.UserId == id)
            .Select(u => new UserResponse(u.UserId, u.FullName, u.Email, u.Role.ToString(), u.IsActive, u.Version,
                u.PhoneNumber, u.Specialization, u.CreatedAt, u.LastLoginAt))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<bool> BootstrapAsync(AccountChanges initial, CancellationToken cancellationToken)
    {
        if (initial.Role != UserRole.Administrator)
            throw new ArgumentException("Bootstrap requires an administrator.", nameof(initial));

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (await db.Users.AnyAsync(cancellationToken))
            return false;

        db.Users.Add(Create(initial));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    private User Create(AccountChanges changes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(changes.Password);
        var user = new User
        {
            FullName = VisibleText.Require(changes.FullName, 150),
            CreatedAt = clock.GetUtcNow().UtcDateTime,
            Email = User.NormalizeEmail(changes.Email),
            Role = changes.Role,
            IsActive = true,
            PasswordHash = string.Empty
        };
        user.SetProfile(changes.Profile);
        user.PasswordHash = hasher.HashPassword(user, changes.Password);
        return user;
    }

    public async Task<AccountResult> SaveAsync(ClaimsPrincipal actor, int? id, int? expectedVersion, AccountChanges? changes,
        CancellationToken cancellationToken, bool reactivate = false)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var administrator = await auth.AuthorizeAsync(actor, cancellationToken);
        if (administrator?.Role != UserRole.Administrator)
            return AccountResult.Unauthorized;

        var user = id is null ? null : await db.Users.SingleOrDefaultAsync(u => u.UserId == id, cancellationToken);
        if (id != null && user is null)
            return AccountResult.Missing;
        if (user != null && user.Version != expectedVersion)
            return AccountResult.Stale;
        if (changes?.Password != null && id == administrator.UserId)
            return AccountResult.OwnPassword;
        if (user != null && changes is null && user.IsActive == reactivate)
            return AccountResult.InvalidState;

        if (changes != null)
        {
            var email = User.NormalizeEmail(changes.Email);
            if (await db.Users.AnyAsync(u => u.Email == email && u.UserId != id, cancellationToken))
                return AccountResult.DuplicateEmail;
        }

        var revoke = false;
        var events = new List<ActivityType>();
        if (user is null)
        {
            user = Create(changes!);
            db.Users.Add(user);
            events.Add(ActivityType.UserCreated);
        }
        else
        {
            // SQLite serializes writers from BeginTransactionAsync through commit.
            if (user.IsActive && user.Role == UserRole.Administrator && changes?.Role != UserRole.Administrator
                && !await db.Users.AnyAsync(u => u.IsActive && u.Role == UserRole.Administrator
                    && u.UserId != user.UserId, cancellationToken))
                return AccountResult.LastAdministrator;

            // An open work order needs a technician who can sign in and finish it (BR-05).
            if (!reactivate && user.Role == UserRole.Technician && changes?.Role != UserRole.Technician
                && await db.WorkOrders.AnyAsync(o => o.AssignedTo == user.UserId
                    && (o.Status == WorkOrderStatus.Assigned || o.Status == WorkOrderStatus.InProgress), cancellationToken))
                return AccountResult.OpenAssignments;

            revoke = changes is null || changes.Role != user.Role || changes.Password != null;
            if (reactivate)
            {
                user.Reactivate();
                events.Add(ActivityType.UserReactivated);
            }
            else if (changes is null)
            {
                user.Deactivate();
                events.Add(ActivityType.UserDeactivated);
            }
            else
            {
                if (changes.Role != user.Role)
                    events.Add(ActivityType.RoleChanged);
                var hash = changes.Password is null ? null : hasher.HashPassword(user, changes.Password);
                if (!user.UpdateAccount(changes.FullName, changes.Email, changes.Role, changes.Profile, hash))
                    return AccountResult.Saved;
                if (hash != null)
                    events.Add(ActivityType.PasswordReset);
                if (db.Entry(user).Properties.Any(p => p.IsModified && p.Metadata.Name
                    is not (nameof(User.Version) or nameof(User.Role) or nameof(User.PasswordHash))))
                    events.Add(ActivityType.UserUpdated);
            }
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            var now = clock.GetUtcNow().UtcDateTime;
            db.ActivityLogs.AddRange(events.Select(type => ActivityLog.ForUser(administrator, now, type, user.UserId)));
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return AccountResult.Stale;
        }
        if (revoke)
            await sessions.CommitAndRevokeAsync(transaction, user.UserId, cancellationToken);
        else
            await transaction.CommitAsync(cancellationToken);
        return AccountResult.Saved;
    }
}
