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
    [Required, VisibleLabel(100)]
    public required string FullName { get; init; }

    [Required, AccountEmail]
    public required string Email { get; init; }

    [Required, AllowedValues("Administrator", "Supervisor", "Technician")]
    public required string Role { get; init; }

    [StringLength(128, MinimumLength = 12), RegularExpression(@"[\s\S]*\S[\s\S]*")]
    public string? Password { get; init; }

    public AccountChanges Changes() => new(FullName, Email, Enum.Parse<UserRole>(Role), Password);
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class UpdateAccountRequest : AccountRequest
{
    [Range(1, int.MaxValue), JsonNumberHandling(JsonNumberHandling.Strict)]
    public required int ExpectedVersion { get; init; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class DeactivateRequest
{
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
        value is string email && email.Trim().Length <= 254 && Email.IsMatch(email.Trim());
}

public sealed record UserResponse(int UserId, string FullName, string Email, string Role, bool IsActive, int Version)
{
    public static UserResponse From(ActiveUser user) =>
        new(user.UserId, user.FullName, user.Email, user.Role.ToString(), true, user.Version);
}
