using DbptcSpms.Api.Common;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Services.AssetMgmt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DbptcSpms.Api.Controllers;

[ApiController]
[Route("api/assets")]
[Authorize]
public sealed class AssetsController(
    AssetService assetService,
    AssetFinanceService assetFinanceService) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = nameof(Role.STORE_OFFICER))]
    public async Task<ActionResult<ApiResponse<AssetResponse>>> Register(
        [FromBody] RegisterAssetRequest request,
        CancellationToken ct)
    {
        var created = await assetService.RegisterAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, ApiResponse<AssetResponse>.Ok(created, "Asset registered"));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<ApiResponse<AssetResponse>>> GetById(long id, CancellationToken ct)
    {
        var asset = await assetService.GetByIdAsync(id, ct);
        return Ok(ApiResponse<AssetResponse>.Ok(asset));
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<PageResponse<AssetResponse>>>> Search(
        [FromQuery] AssetStatus? status,
        [FromQuery] AssetCondition? condition,
        [FromQuery] long? departmentId,
        [FromQuery] string? search,
        [FromQuery] int page = 0,
        [FromQuery] int size = 20,
        CancellationToken ct = default)
    {
        var result = await assetService.SearchAsync(status, condition, departmentId, search, page, size, ct);
        return Ok(ApiResponse<PageResponse<AssetResponse>>.Ok(result));
    }

    [HttpPost("{id:long}/assign")]
    [Authorize(Roles = nameof(Role.STORE_OFFICER))]
    public async Task<ActionResult<ApiResponse<AssetResponse>>> Assign(
        long id,
        [FromBody] AssignAssetRequest request,
        CancellationToken ct)
    {
        var assigned = await assetService.AssignAsync(id, request, ct);
        return Ok(ApiResponse<AssetResponse>.Ok(assigned, "Asset assigned"));
    }

    [HttpPost("{id:long}/transfer")]
    [Authorize(Roles = nameof(Role.STORE_OFFICER))]
    public async Task<ActionResult<ApiResponse<AssetTransferResponse>>> Transfer(
        long id,
        [FromBody] TransferAssetRequest request,
        CancellationToken ct)
    {
        var transfer = await assetService.TransferAsync(id, request, ct);
        return Ok(ApiResponse<AssetTransferResponse>.Ok(transfer, "Asset transferred"));
    }

    [HttpPost("{id:long}/condition-reports")]
    [Authorize(Roles = $"{nameof(Role.STREAM)},{nameof(Role.SHOP_ASSISTANT)},{nameof(Role.DEPARTMENT_HEAD)},{nameof(Role.STORE_OFFICER)}")]
    public async Task<ActionResult<ApiResponse<PropertyConditionReportResponse>>> ReportCondition(
        long id,
        [FromBody] ReportConditionRequest request,
        CancellationToken ct)
    {
        var report = await assetService.ReportConditionAsync(id, request, ct);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<PropertyConditionReportResponse>.Ok(report, "Condition report recorded"));
    }

    [HttpPost("{id:long}/return")]
    [Authorize(Roles = nameof(Role.STORE_OFFICER))]
    public async Task<ActionResult<ApiResponse<AssetReturnResponse>>> ReturnAsset(
        long id,
        [FromBody] ReturnAssetRequest request,
        CancellationToken ct)
    {
        var assetReturn = await assetService.ReturnAssetAsync(id, request, ct);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<AssetReturnResponse>.Ok(assetReturn, "Asset return recorded"));
    }

    [HttpPost("returns/{returnId:long}/inspect")]
    [Authorize(Roles = nameof(Role.STORE_OFFICER))]
    public async Task<ActionResult<ApiResponse<AssetReturnResponse>>> InspectReturn(
        long returnId,
        [FromBody] InspectAssetReturnRequest request,
        CancellationToken ct)
    {
        var inspected = await assetService.InspectReturnAsync(returnId, request, ct);
        return Ok(ApiResponse<AssetReturnResponse>.Ok(inspected, "Asset return inspected"));
    }

    [HttpPost("depreciation")]
    [Authorize(Roles = $"{nameof(Role.STORE_OFFICER)},{nameof(Role.FINANCE_OFFICER)}")]
    public async Task<ActionResult<ApiResponse<DepreciationRecordResponse>>> CalculateDepreciation(
        [FromBody] CalculateDepreciationRequest request,
        CancellationToken ct)
    {
        var record = await assetFinanceService.CalculateDepreciationAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<DepreciationRecordResponse>.Ok(record, "Depreciation calculated"));
    }

    [HttpGet("{id:long}/depreciation")]
    [Authorize(Roles = $"{nameof(Role.STORE_OFFICER)},{nameof(Role.FINANCE_OFFICER)},{nameof(Role.DEAN)}")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<DepreciationRecordResponse>>>> GetDepreciationHistory(
        long id,
        CancellationToken ct)
    {
        var history = await assetFinanceService.GetDepreciationHistoryAsync(id, ct);
        return Ok(ApiResponse<IReadOnlyList<DepreciationRecordResponse>>.Ok(history));
    }

    [HttpPost("compensations")]
    [Authorize(Roles = $"{nameof(Role.STORE_OFFICER)},{nameof(Role.FINANCE_OFFICER)}")]
    public async Task<ActionResult<ApiResponse<CompensationRecordResponse>>> AssessCompensation(
        [FromBody] AssessCompensationRequest request,
        CancellationToken ct)
    {
        var record = await assetFinanceService.AssessCompensationAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<CompensationRecordResponse>.Ok(record, "Compensation assessed"));
    }

    [HttpPost("compensations/{id:long}/payment")]
    [Authorize(Roles = nameof(Role.FINANCE_OFFICER))]
    public async Task<ActionResult<ApiResponse<CompensationRecordResponse>>> RecordCompensationPayment(
        long id,
        [FromBody] CompensationPaymentRequest request,
        CancellationToken ct)
    {
        var updated = await assetFinanceService.RecordPaymentAsync(id, request, ct);
        return Ok(ApiResponse<CompensationRecordResponse>.Ok(updated, "Compensation payment recorded"));
    }

    [HttpPost("compensations/{id:long}/waive")]
    [Authorize(Roles = nameof(Role.DEAN))]
    public async Task<ActionResult<ApiResponse<CompensationRecordResponse>>> WaiveCompensation(
        long id,
        [FromQuery] string? notes,
        CancellationToken ct)
    {
        var updated = await assetFinanceService.WaiveAsync(id, notes, ct);
        return Ok(ApiResponse<CompensationRecordResponse>.Ok(updated, "Compensation waived"));
    }

    [HttpGet("compensations")]
    [Authorize(Roles = $"{nameof(Role.STORE_OFFICER)},{nameof(Role.FINANCE_OFFICER)},{nameof(Role.DEAN)}")]
    public async Task<ActionResult<ApiResponse<PageResponse<CompensationRecordResponse>>>> SearchCompensations(
        [FromQuery] CompensationStatus? status,
        [FromQuery] int page = 0,
        [FromQuery] int size = 20,
        CancellationToken ct = default)
    {
        var result = await assetFinanceService.SearchCompensationsAsync(status, page, size, ct);
        return Ok(ApiResponse<PageResponse<CompensationRecordResponse>>.Ok(result));
    }

    [HttpPost("{id:long}/valuations")]
    [Authorize(Roles = nameof(Role.FINANCE_OFFICER))]
    public async Task<ActionResult<ApiResponse<AssetValuationResponse>>> RecordValuation(
        long id,
        [FromBody] CreateAssetValuationRequest request,
        CancellationToken ct)
    {
        var created = await assetFinanceService.RecordValuationAsync(id, request, ct);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<AssetValuationResponse>.Ok(created, "Asset valuation recorded"));
    }

    [HttpGet("{id:long}/valuations")]
    [Authorize(Roles = $"{nameof(Role.FINANCE_OFFICER)},{nameof(Role.DEAN)},{nameof(Role.STORE_OFFICER)}")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AssetValuationResponse>>>> GetValuationHistory(
        long id,
        CancellationToken ct)
    {
        var history = await assetFinanceService.GetValuationHistoryAsync(id, ct);
        return Ok(ApiResponse<IReadOnlyList<AssetValuationResponse>>.Ok(history));
    }
}
