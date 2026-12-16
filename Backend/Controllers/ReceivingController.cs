using DbptcSpms.Api.Common;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Services.Store;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DbptcSpms.Api.Controllers;

[ApiController]
[Route("api/receiving")]
[Authorize(Roles = $"{nameof(Role.STORE_OFFICER)},{nameof(Role.FINANCE_OFFICER)},{nameof(Role.DEAN)}")]
public sealed class ReceivingController(GoodsReceivingService receivingService) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = nameof(Role.STORE_OFFICER))]
    public async Task<ActionResult<ApiResponse<GoodsReceivingVoucherResponse>>> PostModel19(
        [FromBody] CreateGoodsReceivingRequest request,
        CancellationToken ct)
    {
        var created = await receivingService.PostModel19Async(request, ct);
        return CreatedAtAction(
            nameof(GetById),
            new { id = created.Id },
            ApiResponse<GoodsReceivingVoucherResponse>.Ok(created, "Model 19 receiving voucher posted"));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<ApiResponse<GoodsReceivingVoucherResponse>>> GetById(
        long id,
        CancellationToken ct)
    {
        var voucher = await receivingService.GetByIdAsync(id, ct);
        return Ok(ApiResponse<GoodsReceivingVoucherResponse>.Ok(voucher));
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<PageResponse<GoodsReceivingVoucherResponse>>>> Search(
        [FromQuery] string? search,
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        [FromQuery] int page = 0,
        [FromQuery] int size = 20,
        CancellationToken ct = default)
    {
        var result = await receivingService.SearchAsync(search, fromDate, toDate, page, size, ct);
        return Ok(ApiResponse<PageResponse<GoodsReceivingVoucherResponse>>.Ok(result));
    }
}
