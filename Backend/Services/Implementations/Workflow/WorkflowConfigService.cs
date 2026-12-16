using DbptcSpms.Api.Data;
using DbptcSpms.Api.Domain.Entities;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Exceptions;
using DbptcSpms.Api.Security;
using DbptcSpms.Api.Services.System;
using Microsoft.EntityFrameworkCore;

namespace DbptcSpms.Api.Services.Workflow;

public sealed class WorkflowConfigService(
    AppDbContext dbContext,
    CurrentUserService currentUserService,
    AuditLogService auditLogService)
{
    public const string RequisitionWorkflow = "REQUISITION";

    public static IReadOnlyList<WorkflowStepConfig> CreateDefaultSteps(string workflowType = RequisitionWorkflow)
    {
        var normalized = NormalizeWorkflowType(workflowType);
        return
        [
            new WorkflowStepConfig
            {
                WorkflowType = normalized,
                StepKey = "STREAM_SUBMISSION",
                StepName = "Stream / Shop Requisition Submission",
                StepOrder = 1,
                AssignedRole = Role.STREAM,
                Enabled = true,
                CanReject = false,
                RequiresComment = false,
                HasAvailabilityBranch = false
            },
            new WorkflowStepConfig
            {
                WorkflowType = normalized,
                StepKey = "DEPT_HEAD_REVIEW",
                StepName = "Department Head Review",
                StepOrder = 2,
                AssignedRole = Role.DEPARTMENT_HEAD,
                Enabled = true,
                CanReject = true,
                RequiresComment = false,
                HasAvailabilityBranch = false
            },
            new WorkflowStepConfig
            {
                WorkflowType = normalized,
                StepKey = "DEAN_APPROVAL",
                StepName = "Dean Final Approval",
                StepOrder = 3,
                AssignedRole = Role.DEAN,
                Enabled = true,
                CanReject = true,
                RequiresComment = false,
                HasAvailabilityBranch = false
            },
            new WorkflowStepConfig
            {
                WorkflowType = normalized,
                StepKey = "STORE_AVAILABILITY_CHECK",
                StepName = "Store Availability Check (Yes / No)",
                StepOrder = 4,
                AssignedRole = Role.STORE_OFFICER,
                Enabled = true,
                CanReject = false,
                RequiresComment = false,
                HasAvailabilityBranch = true,
                YesNextStepKey = "FINANCE_VERIFICATION",
                NoNextStepKey = "PURCHASE_REQUISITION"
            },
            new WorkflowStepConfig
            {
                WorkflowType = normalized,
                StepKey = "FINANCE_VERIFICATION",
                StepName = "Finance Verification",
                StepOrder = 5,
                AssignedRole = Role.FINANCE_OFFICER,
                Enabled = true,
                CanReject = false,
                RequiresComment = false,
                HasAvailabilityBranch = false
            },
            new WorkflowStepConfig
            {
                WorkflowType = normalized,
                StepKey = "FINANCE_AUTHORIZATION",
                StepName = "Finance Issuance Authorization",
                StepOrder = 6,
                AssignedRole = Role.FINANCE_OFFICER,
                Enabled = true,
                CanReject = false,
                RequiresComment = false,
                HasAvailabilityBranch = false
            },
            new WorkflowStepConfig
            {
                WorkflowType = normalized,
                StepKey = "STORE_ISSUANCE",
                StepName = "Store Goods Issuance (Model 22)",
                StepOrder = 7,
                AssignedRole = Role.STORE_OFFICER,
                Enabled = true,
                CanReject = false,
                RequiresComment = false,
                HasAvailabilityBranch = false
            }
        ];
    }

    public async Task<WorkflowDefinitionResponse> GetWorkflowAsync(
        string workflowType = RequisitionWorkflow,
        CancellationToken ct = default)
    {
        var steps = await EnsureStepsInitializedAsync(workflowType, ct);
        return new WorkflowDefinitionResponse(NormalizeWorkflowType(workflowType), steps.Select(ToResponse).ToList());
    }

    public async Task<WorkflowDefinitionResponse> UpdateWorkflowAsync(
        string workflowType,
        UpdateWorkflowConfigRequest request,
        CancellationToken ct = default)
    {
        var actor = await currentUserService.GetCurrentUserAsync(ct);
        var normalized = NormalizeWorkflowType(workflowType);
        var existing = await EnsureStepsInitializedAsync(normalized, ct);

        var distinctKeys = request.Steps.Select(s => s.StepKey.Trim().ToUpperInvariant()).Distinct().ToList();
        if (distinctKeys.Count != request.Steps.Count)
        {
            throw new BusinessRuleException("Duplicate workflow step keys are not allowed");
        }

        var existingByKey = existing.ToDictionary(s => s.StepKey, StringComparer.OrdinalIgnoreCase);
        foreach (var item in request.Steps)
        {
            var key = item.StepKey.Trim().ToUpperInvariant();
            if (!existingByKey.TryGetValue(key, out var entity))
            {
                entity = new WorkflowStepConfig
                {
                    WorkflowType = normalized,
                    StepKey = key
                };
                dbContext.WorkflowStepConfigs.Add(entity);
                existing.Add(entity);
                existingByKey[key] = entity;
            }

            if (key is "STREAM_SUBMISSION" or "STORE_ISSUANCE" && !item.Enabled)
            {
                throw new BusinessRuleException($"Core workflow step '{key}' cannot be disabled");
            }

            entity.StepName = item.StepName.Trim();
            entity.StepOrder = item.StepOrder;
            entity.AssignedRole = item.AssignedRole;
            entity.Enabled = item.Enabled;
            entity.CanReject = item.CanReject;
            entity.RequiresComment = item.RequiresComment;
            entity.HasAvailabilityBranch = item.HasAvailabilityBranch;
            entity.YesNextStepKey = string.IsNullOrWhiteSpace(item.YesNextStepKey) ? null : item.YesNextStepKey.Trim().ToUpperInvariant();
            entity.NoNextStepKey = string.IsNullOrWhiteSpace(item.NoNextStepKey) ? null : item.NoNextStepKey.Trim().ToUpperInvariant();
            entity.UpdatedById = actor.Id;
            entity.UpdatedBy = actor;
        }

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(actor, "WORKFLOW_CONFIG_UPDATED", "WorkflowStepConfig", null,
            new
            {
                workflowType = normalized,
                steps = existing.OrderBy(s => s.StepOrder).Select(s => new
                {
                    s.StepOrder,
                    s.StepKey,
                    role = s.AssignedRole.ToString(),
                    s.Enabled,
                    s.YesNextStepKey,
                    s.NoNextStepKey
                })
            }, ct);

        var ordered = existing.OrderBy(s => s.StepOrder).ThenBy(s => s.Id).ToList();
        return new WorkflowDefinitionResponse(normalized, ordered.Select(ToResponse).ToList());
    }

    public async Task<WorkflowDefinitionResponse> ResetWorkflowAsync(
        string workflowType = RequisitionWorkflow,
        CancellationToken ct = default)
    {
        var actor = await currentUserService.GetCurrentUserAsync(ct);
        var normalized = NormalizeWorkflowType(workflowType);
        var existing = await dbContext.WorkflowStepConfigs
            .Where(s => s.WorkflowType == normalized)
            .ToListAsync(ct);

        dbContext.WorkflowStepConfigs.RemoveRange(existing);
        await dbContext.SaveChangesAsync(ct);

        var defaults = CreateDefaultSteps(normalized);
        foreach (var step in defaults)
        {
            step.UpdatedById = actor.Id;
            step.UpdatedBy = actor;
        }
        dbContext.WorkflowStepConfigs.AddRange(defaults);
        await dbContext.SaveChangesAsync(ct);

        await auditLogService.RecordAsync(actor, "WORKFLOW_CONFIG_RESET", "WorkflowStepConfig", null,
            new { workflowType = normalized }, ct);

        return new WorkflowDefinitionResponse(normalized, defaults.OrderBy(s => s.StepOrder).Select(ToResponse).ToList());
    }

    public async Task<WorkflowStepConfig> GetRequiredEnabledStepForActorAsync(
        string workflowType,
        string stepKey,
        User actor,
        CancellationToken ct = default)
    {
        var steps = await EnsureStepsInitializedAsync(workflowType, ct);
        var step = steps.FirstOrDefault(s => s.StepKey.Equals(stepKey, StringComparison.OrdinalIgnoreCase))
            ?? throw new BusinessRuleException($"Workflow step '{stepKey}' is not configured");

        if (!step.Enabled)
        {
            throw new BusinessRuleException($"Workflow step '{step.StepName}' is currently disabled by System Admin");
        }

        if (actor.Role != step.AssignedRole)
        {
            throw new UnauthorizedActionException(
                $"Step '{step.StepName}' is assigned to {step.AssignedRole}, not {actor.Role}");
        }

        return step;
    }

    public async Task<bool> IsStepEnabledAsync(
        string workflowType,
        string stepKey,
        CancellationToken ct = default)
    {
        var steps = await EnsureStepsInitializedAsync(workflowType, ct);
        return steps.Any(s => s.StepKey.Equals(stepKey, StringComparison.OrdinalIgnoreCase) && s.Enabled);
    }

    public async Task<WorkflowStepConfig?> GetStepAsync(
        string workflowType,
        string stepKey,
        CancellationToken ct = default)
    {
        var steps = await EnsureStepsInitializedAsync(workflowType, ct);
        return steps.FirstOrDefault(s => s.StepKey.Equals(stepKey, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<List<WorkflowStepConfig>> EnsureStepsInitializedAsync(
        string workflowType = RequisitionWorkflow,
        CancellationToken ct = default)
    {
        var normalized = NormalizeWorkflowType(workflowType);
        var steps = await dbContext.WorkflowStepConfigs
            .Include(s => s.UpdatedBy)
            .Where(s => s.WorkflowType == normalized)
            .OrderBy(s => s.StepOrder)
            .ThenBy(s => s.Id)
            .ToListAsync(ct);

        if (steps.Count > 0)
        {
            return steps;
        }

        steps = CreateDefaultSteps(normalized).ToList();
        dbContext.WorkflowStepConfigs.AddRange(steps);
        await dbContext.SaveChangesAsync(ct);
        return steps;
    }

    private static string NormalizeWorkflowType(string workflowType) =>
        string.IsNullOrWhiteSpace(workflowType) ? RequisitionWorkflow : workflowType.Trim().ToUpperInvariant();

    private static WorkflowStepConfigResponse ToResponse(WorkflowStepConfig s) => new(
        s.Id,
        s.WorkflowType,
        s.StepKey,
        s.StepName,
        s.StepOrder,
        s.AssignedRole,
        s.Enabled,
        s.CanReject,
        s.RequiresComment,
        s.HasAvailabilityBranch,
        s.YesNextStepKey,
        s.NoNextStepKey,
        s.UpdatedById,
        s.UpdatedBy?.Username,
        s.UpdatedAt);
}
