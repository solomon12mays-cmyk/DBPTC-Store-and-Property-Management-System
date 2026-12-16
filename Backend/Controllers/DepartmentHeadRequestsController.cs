using DbptcSpms.Api.Common;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Services.Org;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DbptcSpms.Api.Controllers;

[ApiController]
[Route("api/department-head-requests")]
[Authorize]
public sealed class DepartmentHeadRequestsController(
    DepartmentHeadChangeService departmentHeadChangeService) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = nameof(Role.DEAN))]
    public async Task<ActionResult<ApiResponse<DepartmentHeadChangeRequestResponse>>> Submit(
        [FromBody] CreateDepartmentHeadChangeRequest request,
        CancellationToken ct)
    {
        var created = await departmentHeadChangeService.SubmitRequestAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<DepartmentHeadChangeRequestResponse>.Ok(created, "Department Head change request submitted to System Admin"));
    }

    [HttpGet]
    [Authorize(Roles = $"{nameof(Role.DEAN)},{nameof(Role.SYSTEM_ADMIN)}")]
    public async Task<ActionResult<ApiResponse<PageResponse<DepartmentHeadChangeRequestResponse>>>> Search(
        [FromQuery] DepartmentHeadChangeStatus? status,
        [FromQuery] long? departmentId,
        [FromQuery] int page = 0,
        [FromQuery] int size = 30,
        CancellationToken ct = default)
    {
        var result = await departmentHeadChangeService.SearchAsync(status, departmentId, page, size, ct);
        return Ok(ApiResponse<PageResponse<DepartmentHeadChangeRequestResponse>>.Ok(result));
    }

    [HttpPost("{id:long}/decision")]
    [Authorize(Roles = nameof(Role.SYSTEM_ADMIN))]
    public async Task<ActionResult<ApiResponse<DepartmentHeadChangeDecisionResponse>>> ReviewDecision(
        long id,
        [FromBody] ReviewDepartmentHeadChangeRequest request,
        CancellationToken ct)
    {
        var result = await departmentHeadChangeService.ReviewDecisionAsync(id, request, ct);
        return Ok(ApiResponse<DepartmentHeadChangeDecisionResponse>.Ok(result, "Department Head change decision processed"));
    }
}
