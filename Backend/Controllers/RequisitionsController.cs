using DbptcSpms.Api.Common;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Services.Workflow;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DbptcSpms.Api.Controllers;

[ApiController]
[Route("api/requisitions")]
[Authorize]
public sealed class RequisitionsController(RequisitionService requisitionService) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = $"{nameof(Role.STREAM)},{nameof(Role.SHOP_ASSISTANT)},{nameof(Role.DEPARTMENT_HEAD)}")]
    public async Task<ActionResult<ApiResponse<RequisitionResponse>>> Create(
        [FromBody] CreateRequisitionRequest request,
        CancellationToken ct)
    {
        var created = await requisitionService.CreateAsync(request, ct);
        return CreatedAtAction(
            nameof(GetById),
            new { id = created.Id },
            ApiResponse<RequisitionResponse>.Ok(created, "Requisition created"));
    }

    [HttpPut("{id:long}")]
    [Authorize(Roles = $"{nameof(Role.STREAM)},{nameof(Role.SHOP_ASSISTANT)},{nameof(Role.DEPARTMENT_HEAD)}")]
    public async Task<ActionResult<ApiResponse<RequisitionResponse>>> UpdateDraft(
        long id,
        [FromBody] UpdateRequisitionRequest request,
        CancellationToken ct)
    {
        var updated = await requisitionService.UpdateDraftAsync(id, request, ct);
        return Ok(ApiResponse<RequisitionResponse>.Ok(updated, "Requisition draft updated"));
    }

    [HttpPost("{id:long}/submit")]
    [Authorize(Roles = $"{nameof(Role.STREAM)},{nameof(Role.SHOP_ASSISTANT)},{nameof(Role.DEPARTMENT_HEAD)}")]
    public async Task<ActionResult<ApiResponse<RequisitionResponse>>> Submit(long id, CancellationToken ct)
    {
        var submitted = await requisitionService.SubmitAsync(id, ct);
        return Ok(ApiResponse<RequisitionResponse>.Ok(submitted, "Requisition submitted"));
    }

    [HttpPost("{id:long}/cancel")]
    [Authorize(Roles = $"{nameof(Role.STREAM)},{nameof(Role.SHOP_ASSISTANT)},{nameof(Role.DEPARTMENT_HEAD)}")]
    public async Task<ActionResult<ApiResponse<RequisitionResponse>>> Cancel(long id, CancellationToken ct)
    {
        var cancelled = await requisitionService.CancelAsync(id, ct);
        return Ok(ApiResponse<RequisitionResponse>.Ok(cancelled, "Requisition cancelled"));
    }

    [HttpPost("consolidate")]
    [Authorize(Roles = nameof(Role.DEPARTMENT_HEAD))]
    public async Task<ActionResult<ApiResponse<RequisitionResponse>>> Consolidate(
        [FromBody] ConsolidateRequisitionsRequest request,
        CancellationToken ct)
    {
        var consolidated = await requisitionService.ConsolidateAsync(request, ct);
        return CreatedAtAction(
            nameof(GetById),
            new { id = consolidated.Id },
            ApiResponse<RequisitionResponse>.Ok(consolidated, "Requisitions consolidated and forwarded"));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<ApiResponse<RequisitionResponse>>> GetById(long id, CancellationToken ct)
    {
        var requisition = await requisitionService.GetByIdAsync(id, ct);
        return Ok(ApiResponse<RequisitionResponse>.Ok(requisition));
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<PageResponse<RequisitionResponse>>>> Search(
        [FromQuery] RequisitionStatus? status,
        [FromQuery] RequisitionType? type,
        [FromQuery] long? departmentId,
        [FromQuery] bool? consolidatedOnly,
        [FromQuery] string? search,
        [FromQuery] int page = 0,
        [FromQuery] int size = 20,
        CancellationToken ct = default)
    {
        var result = await requisitionService.SearchAsync(
            status, type, departmentId, consolidatedOnly, search, page, size, ct);
        return Ok(ApiResponse<PageResponse<RequisitionResponse>>.Ok(result));
    }
}
