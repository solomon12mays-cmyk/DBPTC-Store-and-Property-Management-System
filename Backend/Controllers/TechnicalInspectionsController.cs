using DbptcSpms.Api.Common;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Services.AssetMgmt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DbptcSpms.Api.Controllers;

[ApiController]
[Route("api/technical-inspections")]
[Authorize(Roles = $"{nameof(Role.TECHNICAL_COMMITTEE)},{nameof(Role.DEAN)},{nameof(Role.STORE_OFFICER)},{nameof(Role.FINANCE_OFFICER)},{nameof(Role.DEPARTMENT_HEAD)}")]
public sealed class TechnicalInspectionsController(TechnicalInspectionService inspectionService) : ControllerBase
{
    [HttpPost("new-purchase")]
    [Authorize(Roles = nameof(Role.TECHNICAL_COMMITTEE))]
    public async Task<ActionResult<ApiResponse<TechnicalInspectionResponse>>> InspectNewPurchase(
        [FromBody] NewPurchaseInspectionRequest request,
        CancellationToken ct)
    {
        var created = await inspectionService.InspectNewPurchaseAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id },
            ApiResponse<TechnicalInspectionResponse>.Ok(created, "New purchase inspection recorded"));
    }

    [HttpPost("damaged-asset")]
    [Authorize(Roles = nameof(Role.TECHNICAL_COMMITTEE))]
    public async Task<ActionResult<ApiResponse<TechnicalInspectionResponse>>> EvaluateDamagedAsset(
        [FromBody] DamagedAssetEvaluationRequest request,
        CancellationToken ct)
    {
        var created = await inspectionService.EvaluateDamagedAssetAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id },
            ApiResponse<TechnicalInspectionResponse>.Ok(created, "Damaged asset evaluation recorded"));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<ApiResponse<TechnicalInspectionResponse>>> GetById(long id, CancellationToken ct)
    {
        var inspection = await inspectionService.GetByIdAsync(id, ct);
        return Ok(ApiResponse<TechnicalInspectionResponse>.Ok(inspection));
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<PageResponse<TechnicalInspectionResponse>>>> Search(
        [FromQuery] TechnicalInspectionType? type,
        [FromQuery] TechnicalInspectionOutcome? outcome,
        [FromQuery] int page = 0,
        [FromQuery] int size = 20,
        CancellationToken ct = default)
    {
        var result = await inspectionService.SearchAsync(type, outcome, page, size, ct);
        return Ok(ApiResponse<PageResponse<TechnicalInspectionResponse>>.Ok(result));
    }
}
