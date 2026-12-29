using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mms.Api.Domain;
using Mms.Api.Dtos;
using Mms.Api.Services;

namespace Mms.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = nameof(UserRole.Administrator))]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class UsersController(AdministrationService administration) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<UserResponse[]>> List(CancellationToken cancellationToken)
    {
        var users = await administration.ListAsync(cancellationToken);
        return Ok(users.Select(UserResponse.From).ToArray());
    }

    [HttpPost]
    public async Task<IActionResult> Create(AccountRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Password))
            return Problem(statusCode: 400, title: "A password is required.");

        return Result(await administration.SaveAsync(User, null, request.Changes(), cancellationToken));
    }

    [HttpPut("{id:int:min(1)}")]
    public async Task<IActionResult> Update(int id, AccountRequest request, CancellationToken cancellationToken) =>
        Result(await administration.SaveAsync(User, id, request.Changes(), cancellationToken));

    [HttpPost("{id:int:min(1)}/deactivate")]
    public async Task<IActionResult> Deactivate(int id, CancellationToken cancellationToken) =>
        Result(await administration.SaveAsync(User, id, null, cancellationToken));

    private IActionResult Result(AccountResult result) => result switch
    {
        AccountResult.Saved => NoContent(),
        AccountResult.Missing => NotFound(),
        AccountResult.Unauthorized => Unauthorized(),
        AccountResult.DuplicateEmail => Problem(statusCode: 409, title: "Email already in use."),
        AccountResult.LastAdministrator => Problem(statusCode: 409, title: "Keep at least one active administrator.",
            type: "urn:mms:last-administrator"),
        _ => throw new InvalidOperationException()
    };
}
