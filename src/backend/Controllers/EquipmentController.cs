using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mms.Api.Domain;
using Mms.Api.Dtos;
using Mms.Api.Services;

namespace Mms.Api.Controllers;

[ApiController]
[Route("api/equipment")]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class EquipmentController(AdministrationService administration) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<EquipmentResponse[]>> List(CancellationToken cancellationToken)
    {
        var items = await administration.ListEquipmentAsync(cancellationToken);
        return Ok(items.Select(EquipmentResponse.From).ToArray());
    }

    [HttpGet("{id:int:min(1)}")]
    public async Task<ActionResult<EquipmentResponse>> Get(int id, CancellationToken cancellationToken)
    {
        var item = await administration.GetEquipmentAsync(id, cancellationToken);
        return item is null ? NotFound() : Ok(EquipmentResponse.From(item));
    }

    [HttpPost]
    [Authorize(Roles = nameof(UserRole.Administrator))]
    public async Task<IActionResult> Register(RegisterEquipmentRequest request, CancellationToken cancellationToken) =>
        Result(await administration.RegisterEquipmentAsync(User, request.AssetTag, request.Changes(), cancellationToken));

    [HttpPut("{id:int:min(1)}")]
    [Authorize(Roles = nameof(UserRole.Administrator))]
    public async Task<IActionResult> Update(int id, EquipmentRequest request, CancellationToken cancellationToken) =>
        Result(await administration.UpdateEquipmentAsync(User, id, request.Changes(), cancellationToken));

    private IActionResult Result(AssetResult result) => result switch
    {
        AssetResult.Saved => NoContent(),
        AssetResult.Missing => NotFound(),
        AssetResult.Unauthorized => Unauthorized(),
        AssetResult.DuplicateTag => Problem(statusCode: 409, title: "Asset tag already in use.", type: "urn:mms:duplicate-tag"),
        _ => throw new InvalidOperationException()
    };
}
