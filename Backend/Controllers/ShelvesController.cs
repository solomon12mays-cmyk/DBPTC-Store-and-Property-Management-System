using DbptcSpms.Api.Common;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Services.Store;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DbptcSpms.Api.Controllers;

[ApiController]
[Route("api/shelves")]
[Authorize]
public sealed class ShelvesController(ShelfService shelfService) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = nameof(Role.STORE_OFFICER))]
    public async Task<ActionResult<ApiResponse<ShelfResponse>>> Create(
        [FromBody] ShelfRequest request,
        CancellationToken ct)
    {
        var created = await shelfService.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, ApiResponse<ShelfResponse>.Ok(created, "Shelf created in DRAFT status"));
    }

    [HttpPut("{id:long}")]
    [Authorize(Roles = nameof(Role.STORE_OFFICER))]
    public async Task<ActionResult<ApiResponse<ShelfResponse>>> Update(
        long id,
        [FromBody] ShelfRequest request,
        CancellationToken ct)
    {
        var updated = await shelfService.UpdateAsync(id, request, ct);
        return Ok(ApiResponse<ShelfResponse>.Ok(updated, "Shelf updated"));
    }

    [HttpPost("{id:long}/submit")]
    [Authorize(Roles = nameof(Role.STORE_OFFICER))]
    public async Task<ActionResult<ApiResponse<ShelfResponse>>> Submit(long id, CancellationToken ct)
    {
        var submitted = await shelfService.SubmitForApprovalAsync(id, ct);
        return Ok(ApiResponse<ShelfResponse>.Ok(submitted, "Shelf submitted for Dean approval"));
    }

    [HttpPost("{id:long}/review")]
    [Authorize(Roles = nameof(Role.DEAN))]
    public async Task<ActionResult<ApiResponse<ShelfResponse>>> Review(
        long id,
        [FromBody] ShelfReviewRequest request,
        CancellationToken ct)
    {
        var reviewed = await shelfService.ReviewAsync(id, request, ct);
        return Ok(ApiResponse<ShelfResponse>.Ok(reviewed, "Shelf review recorded"));
    }

    [HttpPost("{id:long}/activate")]
    [Authorize(Roles = nameof(Role.STORE_OFFICER))]
    public async Task<ActionResult<ApiResponse<ShelfResponse>>> Activate(long id, CancellationToken ct)
    {
        var activated = await shelfService.ActivateAsync(id, ct);
        return Ok(ApiResponse<ShelfResponse>.Ok(activated, "Shelf activated"));
    }

    [HttpPost("{id:long}/deactivate")]
    [Authorize(Roles = nameof(Role.STORE_OFFICER))]
    public async Task<ActionResult<ApiResponse<ShelfResponse>>> Deactivate(long id, CancellationToken ct)
    {
        var deactivated = await shelfService.DeactivateAsync(id, ct);
        return Ok(ApiResponse<ShelfResponse>.Ok(deactivated, "Shelf deactivated"));
    }

    [HttpGet("{id:long}")]
    [Authorize(Roles = $"{nameof(Role.STORE_OFFICER)},{nameof(Role.DEAN)}")]
    public async Task<ActionResult<ApiResponse<ShelfResponse>>> GetById(long id, CancellationToken ct)
    {
        var shelf = await shelfService.GetByIdAsync(id, ct);
        return Ok(ApiResponse<ShelfResponse>.Ok(shelf));
    }

    [HttpGet("{id:long}/history")]
    [Authorize(Roles = $"{nameof(Role.STORE_OFFICER)},{nameof(Role.DEAN)}")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ShelfApprovalHistoryResponse>>>> History(
        long id,
        CancellationToken ct)
    {
        var history = await shelfService.GetHistoryAsync(id, ct);
        return Ok(ApiResponse<IReadOnlyList<ShelfApprovalHistoryResponse>>.Ok(history));
    }

    [HttpGet]
    [Authorize(Roles = $"{nameof(Role.STORE_OFFICER)},{nameof(Role.DEAN)}")]
    public async Task<ActionResult<ApiResponse<PageResponse<ShelfResponse>>>> Search(
        [FromQuery] string? search,
        [FromQuery] ShelfStatus? status,
        [FromQuery] int page = 0,
        [FromQuery] int size = 20,
        CancellationToken ct = default)
    {
        var result = await shelfService.SearchAsync(search, status, page, size, ct);
        return Ok(ApiResponse<PageResponse<ShelfResponse>>.Ok(result));
    }
}
