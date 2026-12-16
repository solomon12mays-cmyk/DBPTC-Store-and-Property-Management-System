using DbptcSpms.Api.Common;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Services.Store;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DbptcSpms.Api.Controllers;

[ApiController]
[Route("api/clearances")]
[Authorize]
public sealed class ClearancesController(EmployeeClearanceService clearanceService) : ControllerBase
{
    [HttpGet("employees/{employeeId:long}/user-card")]
    public async Task<ActionResult<ApiResponse<EmployeeUserCardResponse>>> GetEmployeeUserCard(
        long employeeId,
        CancellationToken ct)
    {
        var card = await clearanceService.GetEmployeeUserCardAsync(employeeId, ct);
        return Ok(ApiResponse<EmployeeUserCardResponse>.Ok(card));
    }

    [HttpPost("employees/{employeeId:long}")]
    [Authorize(Roles = nameof(Role.STORE_OFFICER))]
    public async Task<ActionResult<ApiResponse<EmployeeClearanceResponse>>> InitiateClearance(
        long employeeId,
        [FromBody] CreateEmployeeClearanceRequest? request,
        CancellationToken ct)
    {
        var clearance = await clearanceService.InitiateOrVerifyClearanceAsync(employeeId, request, ct);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<EmployeeClearanceResponse>.Ok(clearance, $"Employee clearance {clearance.Status}"));
    }

    [HttpPost("{id:long}/reverify")]
    [Authorize(Roles = nameof(Role.STORE_OFFICER))]
    public async Task<ActionResult<ApiResponse<EmployeeClearanceResponse>>> Reverify(long id, CancellationToken ct)
    {
        var updated = await clearanceService.ReverifyClearanceAsync(id, ct);
        return Ok(ApiResponse<EmployeeClearanceResponse>.Ok(updated, $"Employee clearance {updated.Status}"));
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<PageResponse<EmployeeClearanceResponse>>>> Search(
        [FromQuery] ClearanceStatus? status,
        [FromQuery] long? employeeId,
        [FromQuery] int page = 0,
        [FromQuery] int size = 20,
        CancellationToken ct = default)
    {
        var result = await clearanceService.SearchAsync(status, employeeId, page, size, ct);
        return Ok(ApiResponse<PageResponse<EmployeeClearanceResponse>>.Ok(result));
    }
}
