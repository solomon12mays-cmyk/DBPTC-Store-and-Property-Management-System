using DbptcSpms.Api.Common;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Services.Planning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DbptcSpms.Api.Controllers;

[ApiController]
[Route("api/planning")]
[Authorize]
public sealed class PlanningController(ConsumablePlanningService planningService) : ControllerBase
{
    [HttpPost("standards")]
    [Authorize(Roles = nameof(Role.DEAN))]
    public async Task<ActionResult<ApiResponse<AllocationStandardResponse>>> ConfigureStandard(
        [FromBody] AllocationStandardRequest request,
        CancellationToken ct)
    {
        var created = await planningService.ConfigureStandardAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<AllocationStandardResponse>.Ok(created, "Allocation standard configured"));
    }

    [HttpGet("standards")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AllocationStandardResponse>>>> GetActiveStandards(
        CancellationToken ct)
    {
        var standards = await planningService.GetActiveStandardsAsync(ct);
        return Ok(ApiResponse<IReadOnlyList<AllocationStandardResponse>>.Ok(standards));
    }

    [HttpPost("calculate")]
    [Authorize(Roles = $"{nameof(Role.DEAN)},{nameof(Role.FINANCE_OFFICER)},{nameof(Role.STORE_OFFICER)}")]
    public async Task<ActionResult<ApiResponse<MonthlyConsumablePlanResponse>>> CalculatePlan(
        [FromBody] CalculateMonthlyPlanRequest request,
        CancellationToken ct)
    {
        var plan = await planningService.CalculatePlanAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = plan.Id },
            ApiResponse<MonthlyConsumablePlanResponse>.Ok(plan, "Monthly consumable plan calculated"));
    }

    [HttpPost("{id:long}/authorize")]
    [Authorize(Roles = nameof(Role.FINANCE_OFFICER))]
    public async Task<ActionResult<ApiResponse<MonthlyConsumablePlanResponse>>> AuthorizePlan(
        long id,
        [FromBody] AuthorizeMonthlyPlanRequest? request,
        CancellationToken ct)
    {
        var authorized = await planningService.AuthorizePlanAsync(id, request, ct);
        return Ok(ApiResponse<MonthlyConsumablePlanResponse>.Ok(authorized, "Monthly plan authorized"));
    }

    [HttpPost("{id:long}/generate-distribution-order")]
    [Authorize(Roles = $"{nameof(Role.FINANCE_OFFICER)},{nameof(Role.STORE_OFFICER)}")]
    public async Task<ActionResult<ApiResponse<MonthlyConsumablePlanResponse>>> GenerateDistributionOrder(
        long id,
        CancellationToken ct)
    {
        var ordered = await planningService.GenerateDistributionOrderAsync(id, ct);
        return Ok(ApiResponse<MonthlyConsumablePlanResponse>.Ok(ordered, "Distribution order generated"));
    }

    [HttpPost("{id:long}/fulfill")]
    [Authorize(Roles = nameof(Role.STORE_OFFICER))]
    public async Task<ActionResult<ApiResponse<MonthlyConsumablePlanResponse>>> SyncFulfillment(
        long id,
        CancellationToken ct)
    {
        var fulfilled = await planningService.SyncFulfillmentAsync(id, ct);
        return Ok(ApiResponse<MonthlyConsumablePlanResponse>.Ok(fulfilled, "Monthly plan marked fulfilled"));
    }

    [HttpGet("{id:long}")]
    [Authorize(Roles = $"{nameof(Role.DEAN)},{nameof(Role.FINANCE_OFFICER)},{nameof(Role.STORE_OFFICER)},{nameof(Role.DEPARTMENT_HEAD)}")]
    public async Task<ActionResult<ApiResponse<MonthlyConsumablePlanResponse>>> GetById(long id, CancellationToken ct)
    {
        var plan = await planningService.GetByIdAsync(id, ct);
        return Ok(ApiResponse<MonthlyConsumablePlanResponse>.Ok(plan));
    }

    [HttpGet]
    [Authorize(Roles = $"{nameof(Role.DEAN)},{nameof(Role.FINANCE_OFFICER)},{nameof(Role.STORE_OFFICER)},{nameof(Role.DEPARTMENT_HEAD)}")]
    public async Task<ActionResult<ApiResponse<PageResponse<MonthlyConsumablePlanResponse>>>> Search(
        [FromQuery] int? year,
        [FromQuery] int? month,
        [FromQuery] long? departmentId,
        [FromQuery] MonthlyPlanStatus? status,
        [FromQuery] int page = 0,
        [FromQuery] int size = 20,
        CancellationToken ct = default)
    {
        var result = await planningService.SearchPlansAsync(year, month, departmentId, status, page, size, ct);
        return Ok(ApiResponse<PageResponse<MonthlyConsumablePlanResponse>>.Ok(result));
    }
}
