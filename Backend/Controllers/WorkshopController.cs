using DbptcSpms.Api.Common;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Services.Workshop;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DbptcSpms.Api.Controllers;

[ApiController]
[Route("api/workshop")]
[Authorize(Roles = $"{nameof(Role.SHOP_ASSISTANT)},{nameof(Role.STREAM)},{nameof(Role.DEPARTMENT_HEAD)},{nameof(Role.DEAN)},{nameof(Role.STORE_OFFICER)}")]
public sealed class WorkshopController(WorkshopService workshopService) : ControllerBase
{
    [HttpPost("requests")]
    [Authorize(Roles = $"{nameof(Role.SHOP_ASSISTANT)},{nameof(Role.STREAM)}")]
    public async Task<ActionResult<ApiResponse<WorkshopTransactionResponse>>> RecordRequest(
        [FromBody] CreateWorkshopRequest request,
        CancellationToken ct)
    {
        var created = await workshopService.RecordRequestAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id },
            ApiResponse<WorkshopTransactionResponse>.Ok(created, "Workshop request recorded"));
    }

    [HttpPost("{id:long}/issue")]
    [Authorize(Roles = $"{nameof(Role.SHOP_ASSISTANT)},{nameof(Role.STREAM)}")]
    public async Task<ActionResult<ApiResponse<WorkshopTransactionResponse>>> Issue(
        long id,
        [FromBody] WorkshopIssueRequest request,
        CancellationToken ct)
    {
        var issued = await workshopService.IssueAsync(id, request, ct);
        return Ok(ApiResponse<WorkshopTransactionResponse>.Ok(issued, "Workshop item issued"));
    }

    [HttpPost("{id:long}/return")]
    [Authorize(Roles = $"{nameof(Role.SHOP_ASSISTANT)},{nameof(Role.STREAM)}")]
    public async Task<ActionResult<ApiResponse<WorkshopTransactionResponse>>> RecordReturn(
        long id,
        [FromBody] WorkshopReturnRequest request,
        CancellationToken ct)
    {
        var returned = await workshopService.RecordReturnAsync(id, request, ct);
        return Ok(ApiResponse<WorkshopTransactionResponse>.Ok(returned, "Workshop return recorded"));
    }

    [HttpPost("{id:long}/report-damage")]
    [Authorize(Roles = $"{nameof(Role.SHOP_ASSISTANT)},{nameof(Role.STREAM)}")]
    public async Task<ActionResult<ApiResponse<WorkshopTransactionResponse>>> ReportDamage(
        long id,
        [FromBody] WorkshopDamageReportRequest request,
        CancellationToken ct)
    {
        var updated = await workshopService.ReportDamageOrLossAsync(id, request, ct);
        return Ok(ApiResponse<WorkshopTransactionResponse>.Ok(updated, "Damage/loss reported"));
    }

    [HttpGet("user-card")]
    [Authorize(Roles = $"{nameof(Role.SHOP_ASSISTANT)},{nameof(Role.STREAM)}")]
    public async Task<ActionResult<ApiResponse<ShopUserCardResponse>>> GetMyShopUserCard(CancellationToken ct)
    {
        var card = await workshopService.GetMyShopUserCardAsync(ct);
        return Ok(ApiResponse<ShopUserCardResponse>.Ok(card));
    }

    [HttpGet("report")]
    public async Task<ActionResult<ApiResponse<ShopReportResponse>>> GetShopReport(
        [FromQuery] long? departmentId,
        CancellationToken ct)
    {
        var report = await workshopService.GetShopReportAsync(departmentId, ct);
        return Ok(ApiResponse<ShopReportResponse>.Ok(report));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<ApiResponse<WorkshopTransactionResponse>>> GetById(long id, CancellationToken ct)
    {
        var tx = await workshopService.GetByIdAsync(id, ct);
        return Ok(ApiResponse<WorkshopTransactionResponse>.Ok(tx));
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<PageResponse<WorkshopTransactionResponse>>>> Search(
        [FromQuery] WorkshopTransactionStatus? status,
        [FromQuery] string? search,
        [FromQuery] int page = 0,
        [FromQuery] int size = 20,
        CancellationToken ct = default)
    {
        var result = await workshopService.SearchAsync(status, search, page, size, ct);
        return Ok(ApiResponse<PageResponse<WorkshopTransactionResponse>>.Ok(result));
    }
}
