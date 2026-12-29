using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Mms.Api.Domain;
using Mms.Api.Services;

namespace Mms.Api.Dtos;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class LoginRequest
{
    [Required, AccountEmail, MaxLength(254)]
    public required string Email { get; init; }

    [Required, MaxLength(128)]
    public required string Password { get; init; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class AccountRequest
{
    [Required, MaxLength(100), RegularExpression(@"[^\p{Cc}]+")]
    public required string FullName { get; init; }

    [Required, AccountEmail, MaxLength(254)]
    public required string Email { get; init; }

    [Required, AllowedValues("Administrator", "Supervisor", "Technician")]
    public required string Role { get; init; }

    [StringLength(128, MinimumLength = 12), RegularExpression(@"[\s\S]*\S[\s\S]*")]
    public string? Password { get; init; }

    public AccountChanges Changes() => new(FullName, Email, Enum.Parse<UserRole>(Role), Password);
}

public sealed class AccountEmailAttribute : ValidationAttribute
{
    // Match the browser's email input syntax, including its DNS label length limit.
    private static readonly Regex Email = new(
        @"\A[a-zA-Z0-9.!#$%&'*+/=?^_`{|}~-]+@[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?(?:\.[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?)*\z",
        RegexOptions.NonBacktracking);

    public override bool IsValid(object? value) =>
        value is string email && email.Length <= 254 && Email.IsMatch(email.Trim());
}

public sealed record UserResponse(int UserId, string FullName, string Email, string Role, bool IsActive)
{
    public static UserResponse From(User user) =>
        new(user.UserId, user.FullName, user.Email, user.Role.ToString(), user.IsActive);
}
