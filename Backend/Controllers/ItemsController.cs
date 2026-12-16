using DbptcSpms.Api.Common;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Services.Store;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DbptcSpms.Api.Controllers;

[ApiController]
[Route("api/items")]
[Authorize]
public sealed class ItemsController(ItemCatalogService catalogService) : ControllerBase
{
    [HttpPost("categories")]
    [Authorize(Roles = nameof(Role.STORE_OFFICER))]
    public async Task<ActionResult<ApiResponse<ItemCategoryResponse>>> CreateCategory(
        [FromBody] ItemCategoryRequest request,
        CancellationToken ct)
    {
        var created = await catalogService.CreateCategoryAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<ItemCategoryResponse>.Ok(created, "Category created"));
    }

    [HttpGet("categories")]
    public async Task<ActionResult<ApiResponse<PageResponse<ItemCategoryResponse>>>> SearchCategories(
        [FromQuery] string? search,
        [FromQuery] ItemType? itemType,
        [FromQuery] int page = 0,
        [FromQuery] int size = 20,
        CancellationToken ct = default)
    {
        var result = await catalogService.SearchCategoriesAsync(search, itemType, page, size, ct);
        return Ok(ApiResponse<PageResponse<ItemCategoryResponse>>.Ok(result));
    }

    [HttpPost]
    [Authorize(Roles = nameof(Role.STORE_OFFICER))]
    public async Task<ActionResult<ApiResponse<ItemResponse>>> CreateItem(
        [FromBody] ItemRequest request,
        CancellationToken ct)
    {
        var created = await catalogService.CreateItemAsync(request, ct);
        return CreatedAtAction(nameof(GetItemById), new { id = created.Id }, ApiResponse<ItemResponse>.Ok(created, "Item created"));
    }

    [HttpPut("{id:long}")]
    [Authorize(Roles = nameof(Role.STORE_OFFICER))]
    public async Task<ActionResult<ApiResponse<ItemResponse>>> UpdateItem(
        long id,
        [FromBody] ItemRequest request,
        CancellationToken ct)
    {
        var updated = await catalogService.UpdateItemAsync(id, request, ct);
        return Ok(ApiResponse<ItemResponse>.Ok(updated, "Item updated"));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<ApiResponse<ItemResponse>>> GetItemById(long id, CancellationToken ct)
    {
        var item = await catalogService.GetItemByIdAsync(id, ct);
        return Ok(ApiResponse<ItemResponse>.Ok(item));
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<PageResponse<ItemResponse>>>> SearchItems(
        [FromQuery] string? search,
        [FromQuery] long? categoryId,
        [FromQuery] ItemType? itemType,
        [FromQuery] bool? active,
        [FromQuery] int page = 0,
        [FromQuery] int size = 20,
        CancellationToken ct = default)
    {
        var result = await catalogService.SearchItemsAsync(search, categoryId, itemType, active, page, size, ct);
        return Ok(ApiResponse<PageResponse<ItemResponse>>.Ok(result));
    }
}
