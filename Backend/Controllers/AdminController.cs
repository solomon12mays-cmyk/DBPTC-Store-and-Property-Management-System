using DbptcSpms.Api.Common;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Services.Admin;
using DbptcSpms.Api.Services.System;
using DbptcSpms.Api.Services.Workflow;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DbptcSpms.Api.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = nameof(Role.SYSTEM_ADMIN))]
public sealed class AdminController(
    SecurityPolicyService securityPolicyService,
    SecurityAdminService securityAdminService,
    AuditLogService auditLogService,
    WorkflowConfigService workflowConfigService) : ControllerBase
{
    [HttpGet("security-settings")]
    public async Task<ActionResult<ApiResponse<SecuritySettingsResponse>>> GetSecuritySettings(CancellationToken ct)
    {
        var settings = await securityPolicyService.GetSettingsAsync(ct);
        return Ok(ApiResponse<SecuritySettingsResponse>.Ok(settings));
    }

    [HttpPut("security-settings")]
    public async Task<ActionResult<ApiResponse<SecuritySettingsResponse>>> UpdateSecuritySettings(
        [FromBody] UpdateSecuritySettingsRequest request,
        CancellationToken ct)
    {
        var updated = await securityPolicyService.UpdateSettingsAsync(request, ct);
        return Ok(ApiResponse<SecuritySettingsResponse>.Ok(updated, "Security settings updated"));
    }

    [HttpPost("users/{id:long}/lock")]
    public async Task<ActionResult<ApiResponse<UserResponse>>> LockUser(long id, CancellationToken ct)
    {
        var locked = await securityAdminService.LockUserAsync(id, ct);
        return Ok(ApiResponse<UserResponse>.Ok(locked, "User account locked"));
    }

    [HttpPost("users/{id:long}/unlock")]
    public async Task<ActionResult<ApiResponse<UserResponse>>> UnlockUser(long id, CancellationToken ct)
    {
        var unlocked = await securityAdminService.UnlockUserAsync(id, ct);
        return Ok(ApiResponse<UserResponse>.Ok(unlocked, "User account unlocked"));
    }

    [HttpGet("password-resets")]
    public async Task<ActionResult<ApiResponse<PageResponse<PasswordResetRequestResponse>>>> SearchPasswordResets(
        [FromQuery] PasswordResetStatus? status,
        [FromQuery] int page = 0,
        [FromQuery] int size = 20,
        CancellationToken ct = default)
    {
        var result = await securityAdminService.SearchPasswordResetRequestsAsync(status, page, size, ct);
        return Ok(ApiResponse<PageResponse<PasswordResetRequestResponse>>.Ok(result));
    }

    [HttpPost("password-resets/{id:long}/decision")]
    public async Task<ActionResult<ApiResponse<PasswordResetDecisionResponse>>> ReviewPasswordReset(
        long id,
        [FromBody] ReviewPasswordResetRequest request,
        CancellationToken ct)
    {
        var result = await securityAdminService.ReviewPasswordResetAsync(id, request, ct);
        return Ok(ApiResponse<PasswordResetDecisionResponse>.Ok(result, "Password reset decision recorded"));
    }

    [HttpGet("audit-logs")]
    public async Task<ActionResult<ApiResponse<PageResponse<AuditLogResponse>>>> GetAuditLogs(
        [FromQuery] string? actorUsername,
        [FromQuery] string? action,
        [FromQuery] string? entityType,
        [FromQuery] long? entityId,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        [FromQuery] int page = 0,
        [FromQuery] int size = 20,
        CancellationToken ct = default)
    {
        var result = await auditLogService.SearchAsync(
            actorUsername, action, entityType, entityId, from, to, page, size, ct);
        return Ok(ApiResponse<PageResponse<AuditLogResponse>>.Ok(result));
    }

    [HttpGet("workflows")]
    public async Task<ActionResult<ApiResponse<WorkflowDefinitionResponse>>> GetDefaultWorkflow(CancellationToken ct)
    {
        var wf = await workflowConfigService.GetWorkflowAsync(WorkflowConfigService.RequisitionWorkflow, ct);
        return Ok(ApiResponse<WorkflowDefinitionResponse>.Ok(wf));
    }

    [HttpGet("workflows/{workflowType}")]
    public async Task<ActionResult<ApiResponse<WorkflowDefinitionResponse>>> GetWorkflow(
        string workflowType,
        CancellationToken ct)
    {
        var wf = await workflowConfigService.GetWorkflowAsync(workflowType, ct);
        return Ok(ApiResponse<WorkflowDefinitionResponse>.Ok(wf));
    }

    [HttpPut("workflows/{workflowType}")]
    public async Task<ActionResult<ApiResponse<WorkflowDefinitionResponse>>> UpdateWorkflow(
        string workflowType,
        [FromBody] UpdateWorkflowConfigRequest request,
        CancellationToken ct)
    {
        var updated = await workflowConfigService.UpdateWorkflowAsync(workflowType, request, ct);
        return Ok(ApiResponse<WorkflowDefinitionResponse>.Ok(updated, "Workflow configuration updated"));
    }

    [HttpPost("workflows/{workflowType}/reset")]
    public async Task<ActionResult<ApiResponse<WorkflowDefinitionResponse>>> ResetWorkflow(
        string workflowType,
        CancellationToken ct)
    {
        var reset = await workflowConfigService.ResetWorkflowAsync(workflowType, ct);
        return Ok(ApiResponse<WorkflowDefinitionResponse>.Ok(reset, "Workflow reset to institutional defaults"));
    }
}
