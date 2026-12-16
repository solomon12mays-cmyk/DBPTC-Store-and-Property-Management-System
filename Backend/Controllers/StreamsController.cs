using DbptcSpms.Api.Common;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Services.Org;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DbptcSpms.Api.Controllers;

[ApiController]
[Route("api/streams")]
[Authorize]
public sealed class StreamsController(StreamService streamService) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = nameof(Role.SYSTEM_ADMIN))]
    public async Task<ActionResult<ApiResponse<StreamResponse>>> Create(
        [FromBody] StreamRequest request,
        CancellationToken ct)
    {
        var created = await streamService.CreateAsync(request, ct);
        return CreatedAtAction(
            nameof(GetById),
            new { id = created.Id },
            ApiResponse<StreamResponse>.Ok(created, "Stream created"));
    }

    [HttpPut("{id:long}")]
    [Authorize(Roles = nameof(Role.SYSTEM_ADMIN))]
    public async Task<ActionResult<ApiResponse<StreamResponse>>> Update(
        long id,
        [FromBody] StreamRequest request,
        CancellationToken ct)
    {
        var updated = await streamService.UpdateAsync(id, request, ct);
        return Ok(ApiResponse<StreamResponse>.Ok(updated, "Stream updated"));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<ApiResponse<StreamResponse>>> GetById(long id, CancellationToken ct)
    {
        var stream = await streamService.GetByIdAsync(id, ct);
        return Ok(ApiResponse<StreamResponse>.Ok(stream));
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<PageResponse<StreamResponse>>>> Search(
        [FromQuery] long? departmentId,
        [FromQuery] string? search,
        [FromQuery] bool? active,
        [FromQuery] int page = 0,
        [FromQuery] int size = 20,
        CancellationToken ct = default)
    {
        var result = await streamService.SearchAsync(departmentId, search, active, page, size, ct);
        return Ok(ApiResponse<PageResponse<StreamResponse>>.Ok(result));
    }
}
