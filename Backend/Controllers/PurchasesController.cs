using DbptcSpms.Api.Common;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Services.Workflow;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DbptcSpms.Api.Controllers;

[ApiController]
[Route("api/purchases")]
[Authorize(Roles = $"{nameof(Role.FINANCE_OFFICER)},{nameof(Role.DEAN)},{nameof(Role.STORE_OFFICER)}")]
public sealed class PurchasesController(PurchaseRequisitionService purchaseService) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = nameof(Role.FINANCE_OFFICER))]
    public async Task<ActionResult<ApiResponse<PurchaseRequisitionResponse>>> Create(
        [FromBody] CreatePurchaseRequisitionRequest request,
        CancellationToken ct)
    {
        var created = await purchaseService.CreateAsync(request, ct);
        return CreatedAtAction(
            nameof(GetById),
            new { id = created.Id },
            ApiResponse<PurchaseRequisitionResponse>.Ok(created, "Purchase requisition created"));
    }

    [HttpPost("{id:long}/submit")]
    [Authorize(Roles = nameof(Role.FINANCE_OFFICER))]
    public async Task<ActionResult<ApiResponse<PurchaseRequisitionResponse>>> Submit(long id, CancellationToken ct)
    {
        var submitted = await purchaseService.SubmitAsync(id, ct);
        return Ok(ApiResponse<PurchaseRequisitionResponse>.Ok(submitted, "Purchase requisition submitted"));
    }

    [HttpPost("{id:long}/decision")]
    [Authorize(Roles = nameof(Role.DEAN))]
    public async Task<ActionResult<ApiResponse<PurchaseRequisitionResponse>>> Decide(
        long id,
        [FromBody] PurchaseRequisitionDecisionRequest request,
        CancellationToken ct)
    {
        var decided = await purchaseService.DecideAsync(id, request, ct);
        return Ok(ApiResponse<PurchaseRequisitionResponse>.Ok(decided, "Purchase requisition decision recorded"));
    }

    [HttpPost("{id:long}/order")]
    [Authorize(Roles = nameof(Role.FINANCE_OFFICER))]
    public async Task<ActionResult<ApiResponse<PurchaseRequisitionResponse>>> MarkOrdered(long id, CancellationToken ct)
    {
        var ordered = await purchaseService.MarkOrderedAsync(id, ct);
        return Ok(ApiResponse<PurchaseRequisitionResponse>.Ok(ordered, "Purchase requisition marked as ORDERED"));
    }

    [HttpPut("{id:long}/procurement-docs")]
    [Authorize(Roles = nameof(Role.FINANCE_OFFICER))]
    public async Task<ActionResult<ApiResponse<PurchaseRequisitionResponse>>> UpdateProcurementDocs(
        long id,
        [FromBody] UpdateProcurementDocsRequest request,
        CancellationToken ct)
    {
        var updated = await purchaseService.UpdateProcurementDocumentsAsync(id, request, ct);
        return Ok(ApiResponse<PurchaseRequisitionResponse>.Ok(updated, "Procurement documents recorded"));
    }

    [HttpPost("{id:long}/authorize-budget")]
    [Authorize(Roles = nameof(Role.DEAN))]
    public async Task<ActionResult<ApiResponse<PurchaseRequisitionResponse>>> AuthorizeBudget(
        long id,
        [FromBody] AuthorizeBudgetRequest request,
        CancellationToken ct)
    {
        var updated = await purchaseService.AuthorizeBudgetSourceAsync(id, request, ct);
        return Ok(ApiResponse<PurchaseRequisitionResponse>.Ok(updated, "Procurement and budget source authorized"));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<ApiResponse<PurchaseRequisitionResponse>>> GetById(long id, CancellationToken ct)
    {
        var purchase = await purchaseService.GetByIdAsync(id, ct);
        return Ok(ApiResponse<PurchaseRequisitionResponse>.Ok(purchase));
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<PageResponse<PurchaseRequisitionResponse>>>> Search(
        [FromQuery] PurchaseRequisitionStatus? status,
        [FromQuery] string? search,
        [FromQuery] int page = 0,
        [FromQuery] int size = 20,
        CancellationToken ct = default)
    {
        var result = await purchaseService.SearchAsync(status, search, page, size, ct);
        return Ok(ApiResponse<PageResponse<PurchaseRequisitionResponse>>.Ok(result));
    }
}
