using DbptcSpms.Api.Common;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Services.Workflow;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DbptcSpms.Api.Controllers;

[ApiController]
[Route("api/approvals")]
[Authorize]
public sealed class ApprovalsController(
    ApprovalWorkflowService approvalService,
    WorkflowConfigService workflowConfigService) : ControllerBase
{
    [HttpGet("workflow-config")]
    public async Task<ActionResult<ApiResponse<WorkflowDefinitionResponse>>> GetDefaultWorkflowConfig(CancellationToken ct)
    {
        var config = await workflowConfigService.GetWorkflowAsync(WorkflowConfigService.RequisitionWorkflow, ct);
        return Ok(ApiResponse<WorkflowDefinitionResponse>.Ok(config));
    }

    [HttpGet("workflow-config/{workflowType}")]
    public async Task<ActionResult<ApiResponse<WorkflowDefinitionResponse>>> GetWorkflowConfig(
        string workflowType,
        CancellationToken ct)
    {
        var config = await workflowConfigService.GetWorkflowAsync(workflowType, ct);
        return Ok(ApiResponse<WorkflowDefinitionResponse>.Ok(config));
    }

    [HttpPost("requisitions/{id:long}/department-review")]
    public async Task<ActionResult<ApiResponse<RequisitionResponse>>> DepartmentReview(
        long id,
        [FromBody] DepartmentReviewRequest request,
        CancellationToken ct)
    {
        var result = await approvalService.DepartmentReviewAsync(id, request, ct);
        return Ok(ApiResponse<RequisitionResponse>.Ok(result, "Department Head review recorded"));
    }

    [HttpPost("requisitions/{id:long}/dean-decision")]
    public async Task<ActionResult<ApiResponse<RequisitionResponse>>> DeanDecision(
        long id,
        [FromBody] DeanRequisitionDecisionRequest request,
        CancellationToken ct)
    {
        var result = await approvalService.DeanDecisionAsync(id, request, ct);
        return Ok(ApiResponse<RequisitionResponse>.Ok(result, "Dean decision recorded"));
    }

    [HttpPost("requisitions/{id:long}/availability-check")]
    public async Task<ActionResult<ApiResponse<RequisitionResponse>>> CheckAvailability(
        long id,
        [FromBody] WorkflowActionRequest? request,
        CancellationToken ct)
    {
        var result = await approvalService.CheckAvailabilityAsync(id, request, ct);
        return Ok(ApiResponse<RequisitionResponse>.Ok(result, "Stock availability status recorded"));
    }

    [HttpPost("requisitions/{id:long}/finance-verify")]
    public async Task<ActionResult<ApiResponse<RequisitionResponse>>> FinanceVerify(
        long id,
        [FromBody] WorkflowActionRequest? request,
        CancellationToken ct)
    {
        var result = await approvalService.FinanceVerifyAsync(id, request, ct);
        return Ok(ApiResponse<RequisitionResponse>.Ok(result, "Requisition verified by Finance Officer"));
    }

    [HttpPost("requisitions/{id:long}/finance-authorize")]
    public async Task<ActionResult<ApiResponse<RequisitionResponse>>> FinanceAuthorize(
        long id,
        [FromBody] WorkflowActionRequest? request,
        CancellationToken ct)
    {
        var result = await approvalService.FinanceAuthorizeIssuanceAsync(id, request, ct);
        return Ok(ApiResponse<RequisitionResponse>.Ok(result, "Issuance authorized by Finance Officer"));
    }

    [HttpPost("requisitions/{id:long}/request-stock-verification")]
    public async Task<ActionResult<ApiResponse<RequisitionResponse>>> RequestStockVerification(
        long id,
        [FromBody] WorkflowActionRequest? request,
        CancellationToken ct)
    {
        var result = await approvalService.RequestStockVerificationAsync(id, request, ct);
        return Ok(ApiResponse<RequisitionResponse>.Ok(result, "Stock verification requested from Store Officer"));
    }

    [HttpPost("requisitions/{id:long}/respond-stock-verification")]
    public async Task<ActionResult<ApiResponse<RequisitionResponse>>> RespondStockVerification(
        long id,
        [FromBody] WorkflowActionRequest? request,
        CancellationToken ct)
    {
        var result = await approvalService.RespondToStockVerificationAsync(id, request, ct);
        return Ok(ApiResponse<RequisitionResponse>.Ok(result, "Stock verification response recorded"));
    }

    [HttpGet("requisitions/{id:long}/history")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<RequisitionApprovalResponse>>>> GetHistory(
        long id,
        CancellationToken ct)
    {
        var result = await approvalService.GetApprovalHistoryAsync(id, ct);
        return Ok(ApiResponse<IReadOnlyList<RequisitionApprovalResponse>>.Ok(result));
    }
}
