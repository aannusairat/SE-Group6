using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mms.Api.Domain;
using Mms.Api.Dtos;
using Mms.Api.Services;

namespace Mms.Api.Controllers;

// MaintenanceRequestsController creates corrective orders from their request.
[ApiController]
[Route("api/work-orders")]
[Authorize(Roles = nameof(UserRole.Technician) + "," + nameof(UserRole.Supervisor))]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class WorkOrdersController(WorkOrderService orders) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PageResult<WorkOrderSummary>>> List([FromQuery] WorkOrderQuery query, CancellationToken cancellationToken)
    {
        var result = await orders.ListAsync(User, query, cancellationToken);
        return result is null ? Unauthorized() : Ok(result);
    }

    [HttpGet("summary")]
    public async Task<ActionResult<WorkOrderCounts>> Summary(CancellationToken cancellationToken)
    {
        var counts = await orders.CountAsync(User, cancellationToken);
        return counts is null ? Unauthorized() : Ok(counts);
    }

    [HttpGet("technicians")]
    [Authorize(Roles = nameof(UserRole.Supervisor))]
    public async Task<ActionResult<List<TechnicianSummary>>> Technicians(CancellationToken cancellationToken)
    {
        var technicians = await orders.ListActiveTechniciansAsync(User, cancellationToken);
        return technicians is null ? Unauthorized() : Ok(technicians);
    }

    [HttpGet("{id:int:min(1)}")]
    public async Task<ActionResult<WorkOrderResponse>> Get(int id, CancellationToken cancellationToken)
    {
        var order = await orders.GetAsync(User, id, cancellationToken);
        return order is null ? NotFound() : Ok(order);
    }

    [HttpPost("{id:int:min(1)}/start")]
    [Authorize(Roles = nameof(UserRole.Technician))]
    public async Task<IActionResult> Start(int id, WorkOrderCommand input, CancellationToken cancellationToken) =>
        Result(await orders.StartAsync(User, id, input.ExpectedVersion, cancellationToken));

    [HttpPost("{id:int:min(1)}/complete")]
    [Authorize(Roles = nameof(UserRole.Technician))]
    public async Task<IActionResult> Complete(int id, CompleteRequest input, CancellationToken cancellationToken) =>
        Result(await orders.CompleteAsync(User, id, input, cancellationToken));

    [HttpPost("{id:int:min(1)}/review")]
    [Authorize(Roles = nameof(UserRole.Supervisor))]
    public async Task<IActionResult> Review(int id, WorkOrderCommand input, CancellationToken cancellationToken) =>
        Result(await orders.ReviewAsync(User, id, input.ExpectedVersion, cancellationToken));

    [HttpPost("{id:int:min(1)}/reassign")]
    [Authorize(Roles = nameof(UserRole.Supervisor))]
    public async Task<IActionResult> Reassign(int id, ReassignRequest input, CancellationToken cancellationToken) =>
        Result(await orders.ReassignAsync(User, id, input.ExpectedVersion, input.TechnicianId, input.Reason, cancellationToken));

    private IActionResult Result(WorkOrderResult result) => result switch
    {
        WorkOrderResult.Saved => NoContent(),
        WorkOrderResult.Unauthorized => Unauthorized(),
        WorkOrderResult.Missing => NotFound(),
        WorkOrderResult.Stale => Problem(statusCode: 409, title: "The record changed. Refresh before retrying.",
            type: "urn:mms:stale-version"),
        WorkOrderResult.StalePart => Problem(statusCode: 409, title: "Spare part stock changed. Refresh the inventory before retrying.",
            type: "urn:mms:stale-part-version"),
        WorkOrderResult.WrongStatus => Problem(statusCode: 409, title: "The work order status does not allow this action.",
            type: "urn:mms:order-status"),
        WorkOrderResult.TechnicianUnavailable => Problem(statusCode: 409, title: "Choose a different active technician.",
            type: "urn:mms:technician-unavailable"),
        WorkOrderResult.InvalidDowntime => Problem(statusCode: 400,
            title: "Send both shutdown times in UTC, in order and not in the future, or neither.", type: "urn:mms:downtime"),
        WorkOrderResult.ClockBehind => Problem(statusCode: 409, title: "The server clock is behind the last recorded change.",
            type: "urn:mms:server-clock"),
        WorkOrderResult.InvalidParts => Problem(statusCode: 400,
            title: "Choose each spare part once and enter a positive quantity.", type: "urn:mms:part-quantity"),
        WorkOrderResult.InsufficientStock => Problem(statusCode: 409,
            title: "There is not enough stock for the selected quantity.", type: "urn:mms:insufficient-stock"),
        _ => throw new InvalidOperationException()
    };
}
