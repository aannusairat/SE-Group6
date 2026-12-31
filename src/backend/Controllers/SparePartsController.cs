using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mms.Api.Domain;
using Mms.Api.Dtos;
using Mms.Api.Services;

namespace Mms.Api.Controllers;

[ApiController]
[Route("api/spare-parts")]
[Authorize(Roles = nameof(UserRole.Administrator) + "," + nameof(UserRole.Supervisor) + "," + nameof(UserRole.Technician))]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class SparePartsController(AdministrationService administration) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PageResult<SparePartResponse>>> List([FromQuery] SparePartQuery query,
        CancellationToken cancellationToken)
    {
        var result = await administration.ListSparePartsAsync(User, query, cancellationToken);
        return result is null ? Forbid() : Ok(result);
    }

    [HttpGet("{id:int:min(1)}")]
    [Authorize(Roles = nameof(UserRole.Administrator) + "," + nameof(UserRole.Supervisor))]
    public async Task<ActionResult<SparePartResponse>> Get(int id, CancellationToken cancellationToken)
    {
        var item = await administration.GetSparePartAsync(User, id, cancellationToken);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost]
    [Authorize(Roles = nameof(UserRole.Administrator))]
    public async Task<IActionResult> Create(SaveSparePartRequest input, CancellationToken cancellationToken)
    {
        var result = await administration.CreateSparePartAsync(User, input, cancellationToken);
        return result.Result == SparePartResult.Saved ? CreatedAtAction(nameof(List), new { page = 1 }, result.Item)
            : Result(result.Result);
    }

    [HttpPut("{id:int:min(1)}")]
    [Authorize(Roles = nameof(UserRole.Administrator))]
    public async Task<IActionResult> Update(int id, UpdateSparePartRequest input, CancellationToken cancellationToken) =>
        Result(await administration.UpdateSparePartAsync(User, id, input.ExpectedVersion, input, cancellationToken));

    private IActionResult Result(SparePartResult result) => result switch
    {
        SparePartResult.Saved => NoContent(),
        SparePartResult.Unauthorized => Forbid(),
        SparePartResult.Missing => NotFound(),
        SparePartResult.Stale => Problem(statusCode: 409, title: "The spare part changed. Refresh before retrying.",
            type: "urn:mms:stale-version"),
        _ => throw new InvalidOperationException()
    };
}
