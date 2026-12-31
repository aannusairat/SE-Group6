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
    public async Task<ActionResult<PageResult<EquipmentSummary>>> List([FromQuery] EquipmentQuery query, CancellationToken cancellationToken)
    {
        var result = await administration.ListEquipmentAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("summary")]
    public async Task<ActionResult<EquipmentCounts>> Summary(CancellationToken cancellationToken) =>
        Ok(await administration.CountEquipmentAsync(cancellationToken));

    [HttpGet("options")]
    public async Task<ActionResult<PageResult<EquipmentOption>>> Options([FromQuery] PageQuery query, CancellationToken cancellationToken) =>
        Ok(await administration.ListEquipmentOptionsAsync(query, cancellationToken));

    [HttpGet("suggestions")]
    [Authorize(Roles = nameof(UserRole.Administrator))]
    public async Task<ActionResult<List<string>>> Suggestions([FromQuery] SuggestionQuery query, CancellationToken cancellationToken) =>
        Ok(await administration.SuggestEquipmentValuesAsync(query, cancellationToken));

    [HttpGet("{id:int:min(1)}")]
    public async Task<ActionResult<EquipmentResponse>> Get(int id, CancellationToken cancellationToken)
    {
        var item = await administration.GetEquipmentAsync(id, cancellationToken);
        return item is null ? NotFound() : Ok(EquipmentResponse.From(item));
    }

    [HttpPost]
    [Authorize(Roles = nameof(UserRole.Administrator))]
    public async Task<IActionResult> Register(RegisterEquipmentRequest request, CancellationToken cancellationToken)
    {
        var result = await administration.RegisterEquipmentAsync(User, request.Changes(), cancellationToken);
        return result.Item is { } item ? Ok(EquipmentResponse.From(item)) : Result(result.Result);
    }

    [HttpPut("{id:int:min(1)}")]
    [Authorize(Roles = nameof(UserRole.Administrator))]
    public async Task<IActionResult> Update(int id, UpdateEquipmentRequest request, CancellationToken cancellationToken) =>
        Result(await administration.UpdateEquipmentAsync(User, id, request.Changes(), request.ExpectedVersion, cancellationToken));

    private IActionResult Result(AssetResult result) => result switch
    {
        AssetResult.Saved => NoContent(),
        AssetResult.Missing => NotFound(),
        AssetResult.Unauthorized => Unauthorized(),
        AssetResult.Stale => Problem(statusCode: 409, title: "The record changed. Refresh before retrying.",
            type: "urn:mms:stale-version"),
        AssetResult.InvalidProfile => Problem(statusCode: 400, title: "Category and location cannot be cleared."),
        AssetResult.TagExhausted => Problem(statusCode: 409, title: "No further asset tags are available.",
            type: "urn:mms:tag-exhausted"),
        _ => throw new InvalidOperationException()
    };
}
