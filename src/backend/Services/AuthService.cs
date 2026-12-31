using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Mms.Api.Data;
using Mms.Api.Domain;

namespace Mms.Api.Services;

public enum PasswordResult { Saved, Unauthorized, InvalidPassword, Stale }

public sealed class AuthService(MmsDbContext db, IPasswordHasher<User> hasher, SessionStore sessions, TimeProvider clock)
{
    private const string SessionKey = "mms_session";
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(30);

    public async Task<ClaimsPrincipal?> LoginAsync(string email, string password, ClaimsPrincipal previous,
        CancellationToken cancellationToken)
    {
        var normalized = User.NormalizeEmail(email);
        var account = await db.Users.AsNoTracking()
            .SingleOrDefaultAsync(u => u.Email == normalized, cancellationToken);
        if (account is null)
        {
            // Spend comparable hashing work for an unknown account.
            hasher.HashPassword(null!, password);
            return null;
        }

        var verification = hasher.VerifyHashedPassword(account, account.PasswordHash, password);
        if (verification == PasswordVerificationResult.Failed || !account.IsActive)
            return null;

        // Serialize issuance with account changes, without holding the SQLite writer during verification.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var current = await db.Users.SingleOrDefaultAsync(u => u.UserId == account.UserId, cancellationToken);
        if (current is null || !current.IsActive || current.Email != normalized
            || current.Version != account.Version || current.PasswordHash != account.PasswordHash || current.Role != account.Role)
            return null;

        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
            current.ReplacePasswordHash(hasher.HashPassword(current, password));
        current.RecordLogin(clock.GetUtcNow().UtcDateTime);
        await db.SaveChangesAsync(cancellationToken);

        var key = await sessions.CommitAndRotateAsync(transaction, current.UserId,
            previous.FindFirstValue(SessionKey), cancellationToken);
        var identity = new ClaimsIdentity([
            new Claim(ClaimTypes.NameIdentifier, current.UserId.ToString()),
            new Claim(ClaimTypes.Role, current.Role.ToString()),
            new Claim(SessionKey, key)
        ], CookieAuthenticationDefaults.AuthenticationScheme);
        return new ClaimsPrincipal(identity);
    }

    public async Task<PasswordResult> ChangePasswordAsync(ClaimsPrincipal actor, string currentPassword,
        string replacement, int expectedVersion, CancellationToken cancellationToken)
    {
        var identity = await AuthorizeAsync(actor, cancellationToken);
        if (identity is null)
            return PasswordResult.Unauthorized;
        if (identity.Version != expectedVersion)
            return PasswordResult.Stale;

        var account = await db.Users.AsNoTracking().SingleAsync(u => u.UserId == identity.UserId, cancellationToken);
        if (account.Version != expectedVersion)
            return PasswordResult.Stale;
        if (hasher.VerifyHashedPassword(account, account.PasswordHash, currentPassword) == PasswordVerificationResult.Failed)
            return PasswordResult.InvalidPassword;
        var newHash = hasher.HashPassword(account, replacement);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (await AuthorizeAsync(actor, cancellationToken) is not { } self)
            return PasswordResult.Unauthorized;
        var current = await db.Users.SingleAsync(u => u.UserId == identity.UserId, cancellationToken);
        if (current.Version != expectedVersion || current.PasswordHash != account.PasswordHash)
            return PasswordResult.Stale;

        current.ReplacePasswordHash(newHash);
        db.ActivityLogs.Add(ActivityLog.ForUser(self, clock.GetUtcNow().UtcDateTime, ActivityType.PasswordChanged, self.UserId));
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return PasswordResult.Stale;
        }
        await sessions.CommitAndRevokeAsync(transaction, current.UserId, cancellationToken);
        return PasswordResult.Saved;
    }

    public async Task LogoutAsync(ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        if (principal.FindFirstValue(SessionKey) is { } key)
            await sessions.RevokeAsync(key, cancellationToken);
    }

    public async Task<ActiveUser?> AuthorizeAsync(ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        var key = principal.FindFirstValue(SessionKey);
        if (key is null || !int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            || !await sessions.IsLiveAsync(key, id, cancellationToken))
            return null;

        var user = await db.Users.AsNoTracking()
            .Where(u => u.UserId == id && u.IsActive)
            .Select(u => new ActiveUser(u.UserId, u.FullName, u.Email, u.Role, u.Version,
                u.PhoneNumber, u.Specialization, u.CreatedAt, u.LastLoginAt))
            .SingleOrDefaultAsync(cancellationToken);
        return user != null && principal.IsInRole(user.Role.ToString())
            && await sessions.IsLiveAsync(key, id, cancellationToken)
            ? user : null;
    }
}
