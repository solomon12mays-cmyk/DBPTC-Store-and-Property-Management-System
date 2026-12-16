using DbptcSpms.Api.Common;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Services.Store;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DbptcSpms.Api.Controllers;

[ApiController]
[Route("api/inventory")]
[Authorize]
public sealed class InventoryController(InventoryService inventoryService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PageResponse<InventoryStockResponse>>>> SearchStock(
        [FromQuery] long? itemId,
        [FromQuery] long? shelfId,
        [FromQuery] bool? lowStockOnly,
        [FromQuery] string? search,
        [FromQuery] int page = 0,
        [FromQuery] int size = 20,
        CancellationToken ct = default)
    {
        var result = await inventoryService.SearchStockAsync(itemId, shelfId, lowStockOnly, search, page, size, ct);
        return Ok(ApiResponse<PageResponse<InventoryStockResponse>>.Ok(result));
    }

    [HttpGet("bin-cards")]
    [Authorize(Roles = $"{nameof(Role.STORE_OFFICER)},{nameof(Role.FINANCE_OFFICER)},{nameof(Role.DEAN)}")]
    public async Task<ActionResult<ApiResponse<PageResponse<BinCardEntryResponse>>>> GetBinCards(
        [FromQuery] long? itemId,
        [FromQuery] long? shelfId,
        [FromQuery] int page = 0,
        [FromQuery] int size = 20,
        CancellationToken ct = default)
    {
        var result = await inventoryService.GetBinCardsAsync(itemId, shelfId, page, size, ct);
        return Ok(ApiResponse<PageResponse<BinCardEntryResponse>>.Ok(result));
    }

    [HttpGet("stock-record-cards")]
    [Authorize(Roles = $"{nameof(Role.STORE_OFFICER)},{nameof(Role.FINANCE_OFFICER)},{nameof(Role.DEAN)}")]
    public async Task<ActionResult<ApiResponse<PageResponse<StockRecordCardEntryResponse>>>> GetStockRecordCards(
        [FromQuery] long? itemId,
        [FromQuery] int page = 0,
        [FromQuery] int size = 20,
        CancellationToken ct = default)
    {
        var result = await inventoryService.GetStockRecordCardsAsync(itemId, page, size, ct);
        return Ok(ApiResponse<PageResponse<StockRecordCardEntryResponse>>.Ok(result));
    }
}
