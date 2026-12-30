using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mms.Api.Domain;
using Mms.Api.Dtos;
using Mms.Api.Services;

namespace Mms.Api.Controllers;

[ApiController]
[Route("api/facility")]
[Authorize(Roles = nameof(UserRole.Administrator))]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class FacilityController(AdministrationService administration) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<FacilityResponse>> Get(CancellationToken cancellationToken)
    {
        var facility = await administration.GetFacilityAsync(cancellationToken);
        return facility is null ? NotFound() : Ok(new FacilityResponse(facility.FacilityId, facility.Name, facility.Location, facility.Version));
    }

    [HttpPut]
    public async Task<IActionResult> Update(FacilityRequest request, CancellationToken cancellationToken)
    {
        var result = await administration.UpdateFacilityAsync(User, request.Name, request.Location, request.ExpectedVersion, cancellationToken);
        return result switch
        {
            AssetResult.Saved => NoContent(),
            AssetResult.Missing => NotFound(),
            AssetResult.Unauthorized => Unauthorized(),
        AssetResult.Stale => Problem(statusCode: 409, title: "The record changed. Refresh before retrying.",
            type: "urn:mms:stale-version"),
            _ => throw new InvalidOperationException()
        };
    }
}
