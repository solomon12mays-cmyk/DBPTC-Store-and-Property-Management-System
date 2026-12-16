using DbptcSpms.Api.Common;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Services.AssetMgmt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DbptcSpms.Api.Controllers;

[ApiController]
[Route("api/stock-taking")]
[Authorize(Roles = $"{nameof(Role.STORE_OFFICER)},{nameof(Role.DEAN)}")]
public sealed class StockTakingController(StockTakingService stockTakingService) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = nameof(Role.STORE_OFFICER))]
    public async Task<ActionResult<ApiResponse<StockTakingSessionResponse>>> CreateSession(
        [FromBody] CreateStockTakingSessionRequest request,
        CancellationToken ct)
    {
        var created = await stockTakingService.CreateSessionAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, ApiResponse<StockTakingSessionResponse>.Ok(created, "Stock-taking session created"));
    }

    [HttpPost("{id:long}/counts")]
    [Authorize(Roles = nameof(Role.STORE_OFFICER))]
    public async Task<ActionResult<ApiResponse<StockTakingSessionResponse>>> RecordCounts(
        long id,
        [FromBody] RecordStockTakingCountsRequest request,
        CancellationToken ct)
    {
        var updated = await stockTakingService.RecordCountsAsync(id, request, ct);
        return Ok(ApiResponse<StockTakingSessionResponse>.Ok(updated, "Stock counts recorded"));
    }

    [HttpPost("{id:long}/complete")]
    [Authorize(Roles = nameof(Role.STORE_OFFICER))]
    public async Task<ActionResult<ApiResponse<StockTakingSessionResponse>>> Complete(long id, CancellationToken ct)
    {
        var completed = await stockTakingService.CompleteSessionAsync(id, ct);
        return Ok(ApiResponse<StockTakingSessionResponse>.Ok(completed, "Stock-taking session completed"));
    }

    [HttpPost("{id:long}/approve")]
    [Authorize(Roles = nameof(Role.DEAN))]
    public async Task<ActionResult<ApiResponse<StockTakingSessionResponse>>> Approve(
        long id,
        [FromBody] ApproveStockTakingRequest request,
        CancellationToken ct)
    {
        var approved = await stockTakingService.ApproveSessionAsync(id, request, ct);
        return Ok(ApiResponse<StockTakingSessionResponse>.Ok(approved, "Stock-taking session approved"));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<ApiResponse<StockTakingSessionResponse>>> GetById(long id, CancellationToken ct)
    {
        var session = await stockTakingService.GetByIdAsync(id, ct);
        return Ok(ApiResponse<StockTakingSessionResponse>.Ok(session));
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<PageResponse<StockTakingSessionResponse>>>> Search(
        [FromQuery] int? fiscalYear,
        [FromQuery] StockTakingStatus? status,
        [FromQuery] int page = 0,
        [FromQuery] int size = 20,
        CancellationToken ct = default)
    {
        var result = await stockTakingService.SearchAsync(fiscalYear, status, page, size, ct);
        return Ok(ApiResponse<PageResponse<StockTakingSessionResponse>>.Ok(result));
    }
}
