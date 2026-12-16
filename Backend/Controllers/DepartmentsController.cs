using DbptcSpms.Api.Common;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Services.Org;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DbptcSpms.Api.Controllers;

[ApiController]
[Route("api/departments")]
[Authorize]
public sealed class DepartmentsController(DepartmentService departmentService) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = nameof(Role.SYSTEM_ADMIN))]
    public async Task<ActionResult<ApiResponse<DepartmentResponse>>> Create(
        [FromBody] DepartmentRequest request,
        CancellationToken ct)
    {
        var created = await departmentService.CreateAsync(request, ct);
        return CreatedAtAction(
            nameof(GetById),
            new { id = created.Id },
            ApiResponse<DepartmentResponse>.Ok(created, "Department created"));
    }

    [HttpPut("{id:long}")]
    [Authorize(Roles = nameof(Role.SYSTEM_ADMIN))]
    public async Task<ActionResult<ApiResponse<DepartmentResponse>>> Update(
        long id,
        [FromBody] DepartmentRequest request,
        CancellationToken ct)
    {
        var updated = await departmentService.UpdateAsync(id, request, ct);
        return Ok(ApiResponse<DepartmentResponse>.Ok(updated, "Department updated"));
    }

    [HttpPatch("{id:long}/staff-count")]
    [Authorize(Roles = $"{nameof(Role.DEAN)},{nameof(Role.SYSTEM_ADMIN)}")]
    public async Task<ActionResult<ApiResponse<DepartmentResponse>>> UpdateStaffCount(
        long id,
        [FromBody] UpdateStaffCountRequest request,
        CancellationToken ct)
    {
        var updated = await departmentService.UpdateStaffCountAsync(id, request, ct);
        return Ok(ApiResponse<DepartmentResponse>.Ok(updated, "Department staff count updated"));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<ApiResponse<DepartmentResponse>>> GetById(long id, CancellationToken ct)
    {
        var department = await departmentService.GetByIdAsync(id, ct);
        return Ok(ApiResponse<DepartmentResponse>.Ok(department));
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<PageResponse<DepartmentResponse>>>> Search(
        [FromQuery] string? search,
        [FromQuery] bool? active,
        [FromQuery] int page = 0,
        [FromQuery] int size = 20,
        CancellationToken ct = default)
    {
        var result = await departmentService.SearchAsync(search, active, page, size, ct);
        return Ok(ApiResponse<PageResponse<DepartmentResponse>>.Ok(result));
    }
}
