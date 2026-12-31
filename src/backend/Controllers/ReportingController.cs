using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mms.Api.Domain;
using Mms.Api.Dtos;
using Mms.Api.Services;

namespace Mms.Api.Controllers;

[ApiController]
[Route("api")]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ReportingController(ReportingService reporting) : ControllerBase
{
    private const string Readers = nameof(UserRole.Administrator) + "," + nameof(UserRole.Supervisor);

    [HttpGet("equipment/{id:int:min(1)}/history")]
    public async Task<ActionResult<PageResult<MaintenanceSummary>>> History(int id, [FromQuery] PageQuery query,
        CancellationToken cancellationToken)
    {
        var history = await reporting.GetMaintenanceHistoryAsync(User, id, query, cancellationToken);
        return history is null ? NotFound() : Ok(history);
    }

    [HttpGet("dashboard")]
    [Authorize(Roles = Readers)]
    public async Task<ActionResult<DashboardSummary>> Dashboard(CancellationToken cancellationToken)
    {
        var dashboard = await reporting.GetDashboardAsync(User, cancellationToken);
        return dashboard is null ? Unauthorized() : Ok(dashboard);
    }

    [HttpGet("reports")]
    [Authorize(Roles = Readers)]
    public async Task<ActionResult<OperationalReport>> Reports(CancellationToken cancellationToken)
    {
        var report = await reporting.GetOperationalReportAsync(User, cancellationToken);
        return report is null ? Unauthorized() : Ok(report);
    }
}
