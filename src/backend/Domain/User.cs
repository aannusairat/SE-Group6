using System.Linq.Expressions;

namespace Mms.Api.Domain;

public sealed record UserProfile(string? PhoneNumber, string? Specialization);

public sealed class User
{
    public int Version { get; private set; } = 1;
    public int UserId { get; init; }
    public required string FullName { get; set; }
    public required string Email { get; set; }
    public required string PasswordHash { get; set; }
    public required UserRole Role { get; set; }
    public bool IsActive { get; set; }

    public string? PhoneNumber { get; private set; }
    public string? Specialization { get; private set; }
    public DateTime? CreatedAt { get; init; }
    public DateTime? LastLoginAt { get; private set; }

    // One rule for the technician list, order creation and reassignment.
    public static readonly Expression<Func<User, bool>> CanReceiveWork = u => u.IsActive && u.Role == UserRole.Technician;

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    // Returns false and keeps the version when the normalized values are unchanged.
    public bool UpdateAccount(string name, string email, UserRole role, UserProfile profile, string? passwordHash = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        if (!Enum.IsDefined(role))
            throw new ArgumentOutOfRangeException(nameof(role));

        var before = (FullName, Email, Role, PhoneNumber, Specialization, PasswordHash);
        SetProfile(profile);
        FullName = VisibleText.Require(name, 150);
        Email = NormalizeEmail(email);
        Role = role;
        PasswordHash = passwordHash ?? PasswordHash;
        if (before == (FullName, Email, Role, PhoneNumber, Specialization, PasswordHash))
            return false;
        Version++;
        return true;
    }

    public void SetProfile(UserProfile profile)
    {
        PhoneNumber = VisibleText.Optional(profile.PhoneNumber, 30);
        Specialization = VisibleText.Optional(profile.Specialization, 100);
    }

    public void RecordLogin(DateTime utcNow) => LastLoginAt = utcNow;

    public void Reactivate()
    {
        if (IsActive)
            throw new InvalidOperationException("Account already active.");
        IsActive = true;
        Version++;
    }

    public void Deactivate()
    {
        if (!IsActive)
            throw new InvalidOperationException("Account already inactive.");
        Version++;
        IsActive = false;
    }

    public void ReplacePasswordHash(string hash)
    {
        PasswordHash = hash;
        Version++;
    }
}

public sealed record ActiveUser(int UserId, string FullName, string Email, UserRole Role, int Version,
    string? PhoneNumber, string? Specialization, DateTime? CreatedAt, DateTime? LastLoginAt);

public enum UserRole
{
    Administrator,
    Supervisor,
    Technician
}
