using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mms.Api.Domain;
using Mms.Api.Dtos;
using Mms.Api.Services;

namespace Mms.Api.Controllers;

[ApiController]
[Route("api/monitoring")]
[Authorize(Roles = nameof(UserRole.Administrator) + "," + nameof(UserRole.Supervisor))]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class MonitoringController(MonitoringService monitoring) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PageResult<ReadingResponse>>> List([FromQuery] ReadingQuery query, CancellationToken cancellationToken)
    {
        var result = await monitoring.ListReadingsAsync(User, query, cancellationToken);
        return result is null ? Unauthorized() : Ok(result);
    }

    [HttpGet("summary")]
    public async Task<ActionResult<ReadingCounts>> Summary(CancellationToken cancellationToken)
    {
        var counts = await monitoring.CountReadingsAsync(User, cancellationToken);
        return counts is null ? Unauthorized() : Ok(counts);
    }

    [HttpGet("equipment/{id:int:min(1)}")]
    public async Task<ActionResult<List<SensorResponse>>> Equipment(int id, CancellationToken cancellationToken)
    {
        var sensors = await monitoring.ListEquipmentSensorsAsync(User, id, cancellationToken);
        return sensors is null ? NotFound() : Ok(sensors);
    }
}
