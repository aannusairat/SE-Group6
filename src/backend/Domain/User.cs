namespace Mms.Api.Domain;

// CD01 account shape for password hashing. Persistence is introduced with FR-02.
public sealed class User
{
    public int UserId { get; init; }
    public required string FullName { get; set; }
    public required string Email { get; set; }
    public required string PasswordHash { get; set; }
    public required UserRole Role { get; set; }
    public bool IsActive { get; set; }
}

public enum UserRole
{
    Administrator,
    Supervisor,
    Technician
}
