namespace Mms.Api.Domain;

public sealed class User
{
    public int UserId { get; init; }
    public required string FullName { get; set; }
    public required string Email { get; set; }
    public required string PasswordHash { get; set; }
    public required UserRole Role { get; set; }
    public bool IsActive { get; set; }

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    public void UpdateAccount(string name, string email, UserRole role)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        if (!Enum.IsDefined(role))
            throw new ArgumentOutOfRangeException(nameof(role));

        FullName = name.Trim();
        Email = NormalizeEmail(email);
        Role = role;
    }

    public void Deactivate() => IsActive = false;
}

public enum UserRole
{
    Administrator,
    Supervisor,
    Technician
}
