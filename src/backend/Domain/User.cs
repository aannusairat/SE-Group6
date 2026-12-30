namespace Mms.Api.Domain;

public sealed class User
{
    public int Version { get; private set; } = 1;
    public int UserId { get; init; }
    public required string FullName { get; set; }
    public required string Email { get; set; }
    public required string PasswordHash { get; set; }
    public required UserRole Role { get; set; }
    public bool IsActive { get; set; }

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    public void UpdateAccount(string name, string email, UserRole role)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        if (!Enum.IsDefined(role))
            throw new ArgumentOutOfRangeException(nameof(role));

        FullName = VisibleText.Require(name, 100);
        Email = NormalizeEmail(email);
        Role = role;
        Version++;
    }

    public void Deactivate()
    {
        Version++;
        IsActive = false;
    }

    public void ReplacePasswordHash(string hash)
    {
        PasswordHash = hash;
        Version++;
    }
}

public sealed record ActiveUser(int UserId, string FullName, string Email, UserRole Role, int Version);

public enum UserRole
{
    Administrator,
    Supervisor,
    Technician
}
