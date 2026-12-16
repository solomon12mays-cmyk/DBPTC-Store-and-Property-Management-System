using DbptcSpms.Api.Common;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Services.AssetMgmt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DbptcSpms.Api.Controllers;

[ApiController]
[Route("api/disposals")]
[Authorize(Roles = $"{nameof(Role.DEPARTMENT_HEAD)},{nameof(Role.TECHNICAL_COMMITTEE)},{nameof(Role.DEAN)},{nameof(Role.STORE_OFFICER)},{nameof(Role.FINANCE_OFFICER)}")]
public sealed class DisposalsController(DisposalService disposalService) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = $"{nameof(Role.DEPARTMENT_HEAD)},{nameof(Role.TECHNICAL_COMMITTEE)}")]
    public async Task<ActionResult<ApiResponse<DisposalRequestResponse>>> Create(
        [FromBody] CreateDisposalRequest request,
        CancellationToken ct)
    {
        var created = await disposalService.CreateRequestAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id },
            ApiResponse<DisposalRequestResponse>.Ok(created, "Maintenance/disposal request created"));
    }

    [HttpPost("{id:long}/evaluate")]
    [Authorize(Roles = nameof(Role.TECHNICAL_COMMITTEE))]
    public async Task<ActionResult<ApiResponse<DisposalRequestResponse>>> Evaluate(
        long id,
        [FromBody] EvaluateDisposalRequest request,
        CancellationToken ct)
    {
        var evaluated = await disposalService.EvaluateAsync(id, request, ct);
        return Ok(ApiResponse<DisposalRequestResponse>.Ok(evaluated, "Technical recommendation recorded"));
    }

    [HttpPost("{id:long}/decision")]
    [Authorize(Roles = nameof(Role.DEAN))]
    public async Task<ActionResult<ApiResponse<DisposalRequestResponse>>> DeanDecision(
        long id,
        [FromBody] DisposalDecisionRequest request,
        CancellationToken ct)
    {
        var decided = await disposalService.DeanDecisionAsync(id, request, ct);
        return Ok(ApiResponse<DisposalRequestResponse>.Ok(decided, "Dean disposal decision recorded"));
    }

    [HttpPost("{id:long}/execute")]
    [Authorize(Roles = nameof(Role.STORE_OFFICER))]
    public async Task<ActionResult<ApiResponse<DisposalRequestResponse>>> Execute(long id, CancellationToken ct)
    {
        var executed = await disposalService.ExecuteAsync(id, ct);
        return Ok(ApiResponse<DisposalRequestResponse>.Ok(executed, "Approved maintenance/disposal decision executed"));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<ApiResponse<DisposalRequestResponse>>> GetById(long id, CancellationToken ct)
    {
        var disposal = await disposalService.GetByIdAsync(id, ct);
        return Ok(ApiResponse<DisposalRequestResponse>.Ok(disposal));
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<PageResponse<DisposalRequestResponse>>>> Search(
        [FromQuery] DisposalStatus? status,
        [FromQuery] DisposalAction? action,
        [FromQuery] int page = 0,
        [FromQuery] int size = 20,
        CancellationToken ct = default)
    {
        var result = await disposalService.SearchAsync(status, action, page, size, ct);
        return Ok(ApiResponse<PageResponse<DisposalRequestResponse>>.Ok(result));
    }
}
