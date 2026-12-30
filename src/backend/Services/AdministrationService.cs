using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Mms.Api.Data;
using Mms.Api.Domain;
using Mms.Api.Dtos;

namespace Mms.Api.Services;

public sealed class AccountChanges(string fullName, string email, UserRole role, string? password)
{
    public string FullName { get; } = fullName;
    public string Email { get; } = email;
    public UserRole Role { get; } = role;
    public string? Password { get; } = password;
}

public enum AccountResult { Saved, Missing, DuplicateEmail, Unauthorized, LastAdministrator, Stale }

public sealed partial class AdministrationService(MmsDbContext db, IPasswordHasher<User> hasher,
    AuthService auth, SessionStore sessions)
{
    public Task<PageResult<UserResponse>> ListAsync(UserQuery page, CancellationToken cancellationToken)
    {
        var users = db.Users.AsNoTracking();
        if (page.Search?.Trim() is { Length: > 0 } search)
            users = users.Where(u => u.FullName.Contains(search) || u.Email.Contains(search));
        if (page.Role != null)
        {
            var role = Enum.Parse<UserRole>(page.Role);
            users = users.Where(u => u.Role == role);
        }
        if (page.IsActive.HasValue)
            users = users.Where(u => u.IsActive == page.IsActive.Value);

        var rows = users.OrderBy(u => u.FullName).ThenBy(u => u.UserId)
            .Select(u => new UserResponse(u.UserId, u.FullName, u.Email, u.Role.ToString(), u.IsActive, u.Version));
        return page.ReadAsync(rows, cancellationToken);
    }

    public Task<UserResponse?> GetUserAsync(int id, CancellationToken cancellationToken) =>
        db.Users.AsNoTracking().Where(u => u.UserId == id)
            .Select(u => new UserResponse(u.UserId, u.FullName, u.Email, u.Role.ToString(), u.IsActive, u.Version))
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
            FullName = VisibleText.Require(changes.FullName, 100),
            Email = User.NormalizeEmail(changes.Email),
            Role = changes.Role,
            IsActive = true,
            PasswordHash = string.Empty
        };
        user.PasswordHash = hasher.HashPassword(user, changes.Password);
        return user;
    }

    public async Task<AccountResult> SaveAsync(ClaimsPrincipal actor, int? id, int? expectedVersion, AccountChanges? changes,
        CancellationToken cancellationToken)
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

        if (changes != null)
        {
            var email = User.NormalizeEmail(changes.Email);
            if (await db.Users.AnyAsync(u => u.Email == email && u.UserId != id, cancellationToken))
                return AccountResult.DuplicateEmail;
        }

        var revoke = false;
        if (user is null)
        {
            db.Users.Add(Create(changes!));
        }
        else
        {
            // SQLite serializes writers from BeginTransactionAsync through commit.
            if (user.IsActive && user.Role == UserRole.Administrator && changes?.Role != UserRole.Administrator
                && !await db.Users.AnyAsync(u => u.IsActive && u.Role == UserRole.Administrator
                    && u.UserId != user.UserId, cancellationToken))
                return AccountResult.LastAdministrator;

            revoke = changes is null || changes.Role != user.Role || changes.Password != null;
            if (changes is null)
                user.Deactivate();
            else
            {
                user.UpdateAccount(changes.FullName, changes.Email, changes.Role);
                if (changes.Password != null)
                    user.PasswordHash = hasher.HashPassword(user, changes.Password);
            }
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return AccountResult.Stale;
        }
        if (revoke)
            await sessions.CommitAndRevokeAsync(transaction, user!.UserId, cancellationToken);
        else
            await transaction.CommitAsync(cancellationToken);
        return AccountResult.Saved;
    }
}
