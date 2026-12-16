using DbptcSpms.Api.Common;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Services.Store;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DbptcSpms.Api.Controllers;

[ApiController]
[Route("api/issuing")]
[Authorize]
public sealed class IssuingController(GoodsIssuingService issuingService) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = nameof(Role.STORE_OFFICER))]
    public async Task<ActionResult<ApiResponse<GoodsIssuingVoucherResponse>>> PostModel22(
        [FromBody] CreateGoodsIssuingRequest request,
        CancellationToken ct)
    {
        var created = await issuingService.PostModel22Async(request, ct);
        return CreatedAtAction(
            nameof(GetById),
            new { id = created.Id },
            ApiResponse<GoodsIssuingVoucherResponse>.Ok(created, "Model 22 issuing voucher posted"));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<ApiResponse<GoodsIssuingVoucherResponse>>> GetById(
        long id,
        CancellationToken ct)
    {
        var voucher = await issuingService.GetByIdAsync(id, ct);
        return Ok(ApiResponse<GoodsIssuingVoucherResponse>.Ok(voucher));
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<PageResponse<GoodsIssuingVoucherResponse>>>> Search(
        [FromQuery] long? requisitionId,
        [FromQuery] string? search,
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        [FromQuery] int page = 0,
        [FromQuery] int size = 20,
        CancellationToken ct = default)
    {
        var result = await issuingService.SearchAsync(requisitionId, search, fromDate, toDate, page, size, ct);
        return Ok(ApiResponse<PageResponse<GoodsIssuingVoucherResponse>>.Ok(result));
    }
}
