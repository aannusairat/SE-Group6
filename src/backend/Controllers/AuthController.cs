using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Mms.Api.Dtos;
using Mms.Api.Services;

namespace Mms.Api.Controllers;

[ApiController]
[Route("api/auth")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AuthController(AuthService auth, LoginAttempts attempts) : ControllerBase
{
    [HttpGet("csrf")]
    [AllowAnonymous]
    public IActionResult Csrf([FromServices] IAntiforgery antiforgery) =>
        Ok(new { token = antiforgery.GetAndStoreTokens(HttpContext).RequestToken });

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        if (!attempts.Allow(request.Email))
            return Problem(statusCode: 429, title: "Too many attempts. Try again later.");

        var principal = await auth.LoginAsync(request.Email, request.Password, User, cancellationToken);
        if (principal is null)
            return Problem(statusCode: 401, title: "Invalid email or password.");

        await HttpContext.SignInAsync(principal);
        return NoContent();
    }

    [HttpGet("me")]
    public async Task<ActionResult<UserResponse>> Current(CancellationToken cancellationToken)
    {
        var user = await auth.AuthorizeAsync(User, cancellationToken);
        return user is null ? Unauthorized() : Ok(UserResponse.From(user));
    }

    [HttpPost("change-password")]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        var user = await auth.AuthorizeAsync(User, cancellationToken);
        if (user is null)
            return Unauthorized();
        if (!attempts.AllowPasswordChange(user.UserId))
            return Problem(statusCode: 429, title: "Too many attempts. Try again later.");

        var result = await auth.ChangePasswordAsync(User, request.CurrentPassword, request.NewPassword,
            request.ExpectedVersion, cancellationToken);
        if (result == PasswordResult.Saved)
        {
            await HttpContext.SignOutAsync();
            return NoContent();
        }
        return result switch
        {
            PasswordResult.Unauthorized => Unauthorized(),
            PasswordResult.InvalidPassword => Problem(statusCode: 400, title: "Current password is incorrect.",
                type: "urn:mms:current-password"),
            PasswordResult.Stale => Problem(statusCode: 409, title: "The account changed. Refresh before retrying.",
                type: "urn:mms:stale-version"),
            _ => throw new InvalidOperationException()
        };
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        await auth.LogoutAsync(User, cancellationToken);
        await HttpContext.SignOutAsync();
        return NoContent();
    }
}
