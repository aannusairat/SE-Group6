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
    public async Task<ActionResult<PageResult<UserResponse>>> List([FromQuery] UserQuery query, CancellationToken cancellationToken)
    {
        var result = await administration.ListAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("summary")]
    public async Task<ActionResult<UserCounts>> Summary(CancellationToken cancellationToken) =>
        Ok(await administration.CountUsersAsync(cancellationToken));

    [HttpGet("{id:int:min(1)}")]
    public async Task<ActionResult<UserResponse>> Get(int id, CancellationToken cancellationToken)
    {
        var user = await administration.GetUserAsync(id, cancellationToken);
        return user is null ? NotFound() : Ok(user);
    }

    [HttpPost]
    public async Task<IActionResult> Create(AccountRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Password))
            return Problem(statusCode: 400, title: "A password is required.");

        return Result(await administration.SaveAsync(User, null, null, request.Changes(), cancellationToken));
    }

    [HttpPut("{id:int:min(1)}")]
    public async Task<IActionResult> Update(int id, UpdateAccountRequest request, CancellationToken cancellationToken) =>
        Result(await administration.SaveAsync(User, id, request.ExpectedVersion, request.Changes(), cancellationToken));

    [HttpPost("{id:int:min(1)}/deactivate")]
    public async Task<IActionResult> Deactivate(int id, AccountStateRequest request, CancellationToken cancellationToken) =>
        Result(await administration.SaveAsync(User, id, request.ExpectedVersion, null, cancellationToken));

    [HttpPost("{id:int:min(1)}/reactivate")]
    public async Task<IActionResult> Reactivate(int id, AccountStateRequest request, CancellationToken cancellationToken) =>
        Result(await administration.SaveAsync(User, id, request.ExpectedVersion, null, cancellationToken, reactivate: true));

    private IActionResult Result(AccountResult result) => result switch
    {
        AccountResult.Saved => NoContent(),
        AccountResult.Missing => NotFound(),
        AccountResult.Unauthorized => Unauthorized(),
        AccountResult.Stale => Problem(statusCode: 409, title: "The record changed. Refresh before retrying.",
            type: "urn:mms:stale-version"),
        AccountResult.InvalidState => Problem(statusCode: 409, title: "The account already has this status.",
            type: "urn:mms:account-state"),
        AccountResult.OwnPassword => Problem(statusCode: 400, title: "Change your own password under My account.",
            type: "urn:mms:own-password"),
        AccountResult.DuplicateEmail => Problem(statusCode: 409, title: "Email already in use."),
        AccountResult.OpenAssignments => Problem(statusCode: 409, title: "Reassign the open work orders of this technician first.",
            type: "urn:mms:open-assignments"),
        AccountResult.LastAdministrator => Problem(statusCode: 409, title: "Keep at least one active administrator.",
            type: "urn:mms:last-administrator"),
        _ => throw new InvalidOperationException()
    };
}
