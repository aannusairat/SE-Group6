using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mms.Api.Domain;
using Mms.Api.Dtos;
using Mms.Api.Services;

namespace Mms.Api.Controllers;

[ApiController]
[Route("api/activity")]
[Authorize(Roles = nameof(UserRole.Administrator))]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ActivityController(AdministrationService administration) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PageResult<ActivityResponse>>> List([FromQuery] ActivityQuery query,
        CancellationToken cancellationToken)
    {
        var result = await administration.ListActivityAsync(User, query, cancellationToken);
        return result is null ? Unauthorized() : Ok(result);
    }
}
