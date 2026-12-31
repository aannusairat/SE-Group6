using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mms.Api.Domain;
using Mms.Api.Dtos;
using Mms.Api.Services;

namespace Mms.Api.Controllers;

[ApiController]
[Route("api/schedules")]
[Authorize(Roles = nameof(UserRole.Supervisor))]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class SchedulesController(MaintenanceService maintenance) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PageResult<ScheduleSummary>>> List([FromQuery] ScheduleQuery query, CancellationToken cancellationToken)
    {
        var result = await maintenance.ListSchedulesAsync(User, query, cancellationToken);
        return result is null ? Unauthorized() : Ok(result);
    }

    [HttpGet("summary")]
    public async Task<ActionResult<ScheduleCounts>> Summary(CancellationToken cancellationToken)
    {
        var counts = await maintenance.CountSchedulesAsync(User, cancellationToken);
        return counts is null ? Unauthorized() : Ok(counts);
    }

    [HttpGet("{id:int:min(1)}")]
    public async Task<ActionResult<ScheduleResponse>> Get(int id, CancellationToken cancellationToken)
    {
        var schedule = await maintenance.GetScheduleAsync(User, id, cancellationToken);
        return schedule is null ? NotFound() : Ok(schedule);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateScheduleRequest input, CancellationToken cancellationToken)
    {
        var result = await maintenance.CreateScheduleAsync(User, input.EquipmentId, input.Details(), cancellationToken);
        return result.Result == ScheduleResult.Saved ? Ok(new { result.ScheduleId }) : Result(result.Result);
    }

    [HttpPut("{id:int:min(1)}")]
    public async Task<IActionResult> Update(int id, UpdateScheduleRequest input, CancellationToken cancellationToken) =>
        Result(await maintenance.UpdateScheduleAsync(User, id, input.ExpectedVersion, input.Details(), input.IsActive, cancellationToken));

    [HttpPost("{id:int:min(1)}/work-order")]
    public async Task<IActionResult> CreateOrder(int id, CreatePreventiveOrderRequest input, CancellationToken cancellationToken)
    {
        var result = await maintenance.CreatePreventiveOrderAsync(User, id, input.ExpectedVersion, input.ExpectedDueDate,
            input.TechnicianId, Enum.Parse<Priority>(input.Priority), cancellationToken);
        return result.Result == ScheduleResult.Saved ? Ok(new { result.WorkOrderId }) : Result(result.Result);
    }

    private IActionResult Result(ScheduleResult result) => result switch
    {
        ScheduleResult.Saved => NoContent(),
        ScheduleResult.Unauthorized => Unauthorized(),
        ScheduleResult.Missing => NotFound(),
        ScheduleResult.Stale => Problem(statusCode: 409, title: "The record changed. Refresh before retrying.",
            type: "urn:mms:stale-version"),
        ScheduleResult.Inactive => Problem(statusCode: 409, title: "Only an active schedule can create work orders.",
            type: "urn:mms:schedule-inactive"),
        ScheduleResult.InvalidDueDate => Problem(statusCode: 400, title: "Use a due date from 2000 to 2100."),
        ScheduleResult.OccurrenceExists => Problem(statusCode: 409, title: "This due date already has a work order.",
            type: "urn:mms:occurrence-exists"),
        ScheduleResult.TechnicianUnavailable => Problem(statusCode: 409, title: "Choose an active technician.",
            type: "urn:mms:technician-unavailable"),
        _ => throw new InvalidOperationException()
    };
}
