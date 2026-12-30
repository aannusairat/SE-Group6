using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Mms.Api.Domain;
using Mms.Api.Services;

namespace Mms.Api.Dtos;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class LoginRequest
{
    [Required, AccountEmail]
    public required string Email { get; init; }

    [Required, MaxLength(128)]
    public required string Password { get; init; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class AccountRequest
{
    [Required, VisibleLabel(150)]
    public required string FullName { get; init; }

    [Required, AccountEmail]
    public required string Email { get; init; }

    [Required, AllowedValues("Administrator", "Supervisor", "Technician")]
    public required string Role { get; init; }

    [StringLength(128, MinimumLength = 12), RegularExpression(@"[\s\S]*\S[\s\S]*")]
    public string? Password { get; init; }

    [OptionalLabel(30)]
    public string? PhoneNumber { get; init; }

    [OptionalLabel(100)]
    public string? Specialization { get; init; }

    public AccountChanges Changes() => new(FullName, Email, Enum.Parse<UserRole>(Role), Password,
        new UserProfile(PhoneNumber, Specialization));
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class UpdateAccountRequest : AccountRequest
{
    [Range(1, int.MaxValue), JsonNumberHandling(JsonNumberHandling.Strict)]
    public required int ExpectedVersion { get; init; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class AccountStateRequest
{
    [Range(1, int.MaxValue), JsonNumberHandling(JsonNumberHandling.Strict)]
    public required int ExpectedVersion { get; init; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class ChangePasswordRequest
{
    [Required, MaxLength(128)]
    public required string CurrentPassword { get; init; }

    [Required, StringLength(128, MinimumLength = 12), RegularExpression(@"[\s\S]*\S[\s\S]*")]
    public required string NewPassword { get; init; }

    [Required, Compare(nameof(NewPassword))]
    public required string Confirmation { get; init; }

    [Range(1, int.MaxValue), JsonNumberHandling(JsonNumberHandling.Strict)]
    public required int ExpectedVersion { get; init; }
}

public sealed class AccountEmailAttribute : ValidationAttribute
{
    // Match the browser's email input syntax, including its DNS label length limit.
    private static readonly Regex Email = new(
        @"\A[a-zA-Z0-9.!#$%&'*+/=?^_`{|}~-]+@[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?(?:\.[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?)*\z",
        RegexOptions.NonBacktracking);

    public override bool IsValid(object? value) =>
        value is null || value is string email && (string.IsNullOrWhiteSpace(email) || email.Trim().Length <= 254 && Email.IsMatch(email.Trim()));
}

public sealed record UserCounts(int Total, int Active, int Inactive);

public sealed record UserResponse(int UserId, string FullName, string Email, string Role, bool IsActive, int Version,
    string? PhoneNumber, string? Specialization, DateTime? CreatedAt, DateTime? LastLoginAt)
{
    public static UserResponse From(ActiveUser user) =>
        new(user.UserId, user.FullName, user.Email, user.Role.ToString(), true, user.Version,
            user.PhoneNumber, user.Specialization, user.CreatedAt, user.LastLoginAt);
}
