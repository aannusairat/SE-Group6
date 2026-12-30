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
    public async Task<ActionResult<PageResult<RequestSummary>>> List([FromQuery] RequestQuery query, CancellationToken cancellationToken)
    {
        var result = await maintenance.ListAsync(User, query, cancellationToken);
        return result is null ? Unauthorized() : Ok(result);
    }

    [HttpGet("{id:int:min(1)}")]
    public async Task<ActionResult<RequestResponse>> Get(int id, CancellationToken cancellationToken)
    {
        var request = await maintenance.GetAsync(User, id, cancellationToken);
        return request is null ? NotFound() : Ok(request);
    }

    [HttpPost]
    [Authorize(Roles = nameof(UserRole.Technician))]
    public async Task<IActionResult> Submit(SubmitRequest input, CancellationToken cancellationToken)
    {
        if (input.SubmissionId == Guid.Empty)
            return Problem(statusCode: 400, title: "A submission ID is required.");

        var result = await maintenance.SubmitAsync(User, input.EquipmentId, input.SubmissionId,
            input.Description, cancellationToken);
        return result.Result == RequestResult.Saved ? Ok(new { result.RequestId }) : Result(result.Result);
    }

    [HttpPost("{id:int:min(1)}/approve")]
    [Authorize(Roles = nameof(UserRole.Supervisor))]
    public async Task<IActionResult> Approve(int id, ApproveRequest input, CancellationToken cancellationToken) =>
        Result(await maintenance.RespondAsync(User, id, input.ExpectedVersion, input.ExpectedCycle, null, cancellationToken));

    [HttpPost("{id:int:min(1)}/reject")]
    [Authorize(Roles = nameof(UserRole.Supervisor))]
    public async Task<IActionResult> Reject(int id, RejectRequest input, CancellationToken cancellationToken) =>
        Result(await maintenance.RespondAsync(User, id, input.ExpectedVersion, input.ExpectedCycle, input.Reason, cancellationToken));

    private IActionResult Result(RequestResult result) => result switch
    {
        RequestResult.Saved => NoContent(),
        RequestResult.Unauthorized => Unauthorized(),
        RequestResult.Stale => Problem(statusCode: 409, title: "The record changed. Refresh before retrying.",
            type: "urn:mms:stale-version"),
        RequestResult.Missing => NotFound(),
        RequestResult.SubmissionConflict => Problem(statusCode: 409, title: "Submission ID already used for different content.",
            type: "urn:mms:submission-conflict"),
        RequestResult.AlreadyReviewed => Problem(statusCode: 409, title: "This request has already been reviewed.",
            type: "urn:mms:request-reviewed"),
        _ => throw new InvalidOperationException()
    };
}
