using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mms.Api.Domain;
using Mms.Api.Dtos;
using Mms.Api.Services;

namespace Mms.Api.Controllers;

[ApiController]
[Route("api/requests")]
[Authorize(Roles = nameof(UserRole.Technician) + "," + nameof(UserRole.Supervisor))]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class MaintenanceRequestsController(MaintenanceService maintenance) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<RequestResponse[]>> List(CancellationToken cancellationToken)
    {
        var requests = await maintenance.ListAsync(User, cancellationToken);
        return requests is null ? Unauthorized() : Ok(requests.Select(RequestResponse.From).ToArray());
    }

    [HttpGet("{id:int:min(1)}")]
    public async Task<ActionResult<RequestResponse>> Get(int id, CancellationToken cancellationToken)
    {
        var request = await maintenance.GetAsync(User, id, cancellationToken);
        return request is null ? NotFound() : Ok(RequestResponse.From(request));
    }

    [HttpPost]
    [Authorize(Roles = nameof(UserRole.Technician))]
    public async Task<IActionResult> Submit(SubmitRequest input, CancellationToken cancellationToken) =>
        Result(await maintenance.SubmitAsync(User, input.EquipmentId, input.Description, cancellationToken));

    [HttpPost("{id:int:min(1)}/approve")]
    [Authorize(Roles = nameof(UserRole.Supervisor))]
    public async Task<IActionResult> Approve(int id, ApproveRequest input, CancellationToken cancellationToken) =>
        Result(await maintenance.RespondAsync(User, id, null, cancellationToken));

    [HttpPost("{id:int:min(1)}/reject")]
    [Authorize(Roles = nameof(UserRole.Supervisor))]
    public async Task<IActionResult> Reject(int id, RejectRequest input, CancellationToken cancellationToken) =>
        Result(await maintenance.RespondAsync(User, id, input.Reason, cancellationToken));

    private IActionResult Result(RequestResult result) => result switch
    {
        RequestResult.Saved => NoContent(),
        RequestResult.Unauthorized => Unauthorized(),
        RequestResult.Missing => NotFound(),
        RequestResult.AlreadyReviewed => Problem(statusCode: 409, title: "This request has already been reviewed.",
            type: "urn:mms:request-reviewed"),
        _ => throw new InvalidOperationException()
    };
}
