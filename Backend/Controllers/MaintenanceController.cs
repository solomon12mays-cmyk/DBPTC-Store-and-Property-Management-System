using DbptcSpms.Api.Common;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Services.AssetMgmt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DbptcSpms.Api.Controllers;

[ApiController]
[Route("api/maintenance")]
[Authorize(Roles = $"{nameof(Role.STORE_OFFICER)},{nameof(Role.DEAN)},{nameof(Role.FINANCE_OFFICER)}")]
public sealed class MaintenanceController(MaintenanceService maintenanceService) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = nameof(Role.STORE_OFFICER))]
    public async Task<ActionResult<ApiResponse<MaintenanceResponse>>> Create(
        [FromBody] CreateMaintenanceRequest request,
        CancellationToken ct)
    {
        var created = await maintenanceService.CreateAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<MaintenanceResponse>.Ok(created, "Maintenance record created"));
    }

    [HttpPost("{id:long}/complete")]
    [Authorize(Roles = nameof(Role.STORE_OFFICER))]
    public async Task<ActionResult<ApiResponse<MaintenanceResponse>>> Complete(
        long id,
        [FromBody] CompleteMaintenanceRequest? request,
        CancellationToken ct)
    {
        var completed = await maintenanceService.CompleteAsync(id, request, ct);
        return Ok(ApiResponse<MaintenanceResponse>.Ok(completed, "Maintenance completed"));
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<PageResponse<MaintenanceResponse>>>> Search(
        [FromQuery] long? assetId,
        [FromQuery] MaintenanceStatus? status,
        [FromQuery] int page = 0,
        [FromQuery] int size = 20,
        CancellationToken ct = default)
    {
        var result = await maintenanceService.SearchAsync(assetId, status, page, size, ct);
        return Ok(ApiResponse<PageResponse<MaintenanceResponse>>.Ok(result));
    }
}
