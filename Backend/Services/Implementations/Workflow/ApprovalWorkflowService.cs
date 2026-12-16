using DbptcSpms.Api.Configuration;
using DbptcSpms.Api.Data;
using DbptcSpms.Api.Domain.Entities;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Exceptions;
using DbptcSpms.Api.Mappers;
using DbptcSpms.Api.Security;
using DbptcSpms.Api.Services.Admin;
using DbptcSpms.Api.Services.System;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DbptcSpms.Api.Services.Workflow;

public sealed class ApprovalWorkflowService(
    AppDbContext dbContext,
    RequisitionService requisitionService,
    CurrentUserService currentUserService,
    AuditLogService auditLogService,
    NotificationService notificationService,
    SecurityPolicyService securityPolicyService,
    IOptions<PolicyOptions> policyOptions,
    WorkflowConfigService? workflowConfigService = null)
{
    private readonly WorkflowConfigService _workflowConfig =
        workflowConfigService ?? new WorkflowConfigService(dbContext, currentUserService, auditLogService);

    public async Task<RequisitionResponse> DepartmentReviewAsync(
        long requisitionId,
        DepartmentReviewRequest request,
        CancellationToken ct = default)
    {
        var actor = await currentUserService.GetCurrentUserAsync(ct);
        var step = await _workflowConfig.GetRequiredEnabledStepForActorAsync(
            WorkflowConfigService.RequisitionWorkflow, "DEPT_HEAD_REVIEW", actor, ct);

        var requisition = await requisitionService.FindEntityWithDetailsAsync(requisitionId, ct);
        if (actor.Role == Role.DEPARTMENT_HEAD && (!actor.DepartmentId.HasValue || requisition.DepartmentId != actor.DepartmentId.Value))
        {
            throw new UnauthorizedActionException("Department Head may only review requisitions in their own department");
        }
        if (requisition.Status != RequisitionStatus.SUBMITTED || requisition.IsConsolidated)
        {
            throw new BusinessRuleException(
                $"Requisition {requisition.RequisitionNumber} is not eligible for department review (status: {requisition.Status})");
        }

        if (step.RequiresComment && request.Action != DepartmentReviewAction.REJECT && string.IsNullOrWhiteSpace(request.Comment))
        {
            throw new BusinessRuleException("A review comment is required by the current workflow configuration");
        }

        var deanStep = await _workflowConfig.GetStepAsync(WorkflowConfigService.RequisitionWorkflow, "DEAN_APPROVAL", ct);

        ApprovalDecision decision;
        switch (request.Action)
        {
            case DepartmentReviewAction.FORWARD:
                ApplyQuantityAdjustments(requisition, request.Adjustments);
                bool skipDean = deanStep is not null && !deanStep.Enabled;
                requisition.Status = skipDean ? RequisitionStatus.DEAN_APPROVED : RequisitionStatus.DEPT_HEAD_REVIEWED;
                decision = request.Adjustments is { Count: > 0 }
                    ? ApprovalDecision.MODIFIED
                    : ApprovalDecision.FORWARDED;

                await notificationService.QueueForRoleAsync(
                    skipDean ? Role.STORE_OFFICER : (deanStep?.AssignedRole ?? Role.DEAN),
                    skipDean ? "Requisition Ready for Store Check" : "Department Requisition Ready for Approval",
                    $"Requisition {requisition.RequisitionNumber} was forwarded by {actor.FullName}.",
                    NotificationType.REQUISITION_SUBMITTED,
                    "Requisition",
                    requisition.Id,
                    ct);
                break;

            case DepartmentReviewAction.RETURN_TO_STREAM:
                if (string.IsNullOrWhiteSpace(request.Comment))
                {
                    throw new BusinessRuleException("Comment is required when returning a requisition to Stream");
                }
                requisition.Status = RequisitionStatus.DRAFT;
                decision = ApprovalDecision.RETURNED;
                notificationService.QueueForUser(
                    requisition.RequestedById,
                    "Requisition Returned for Revision",
                    $"Requisition {requisition.RequisitionNumber} was returned: {request.Comment}",
                    NotificationType.REQUISITION_REJECTED,
                    "Requisition",
                    requisition.Id);
                break;

            case DepartmentReviewAction.REJECT:
                if (!step.CanReject)
                {
                    throw new BusinessRuleException("Rejection is disabled on Department Head Review by workflow policy");
                }
                await securityPolicyService.ValidateRejectionReasonAsync(request.Comment, ct);
                requisition.Status = RequisitionStatus.CANCELLED;
                foreach (var item in requisition.Items)
                {
                    item.OutstandingQuantity = 0m;
                }
                decision = ApprovalDecision.REJECTED;
                notificationService.QueueForUser(
                    requisition.RequestedById,
                    "Requisition Rejected by Department Head",
                    $"Requisition {requisition.RequisitionNumber} was rejected: {request.Comment}",
                    NotificationType.REQUISITION_REJECTED,
                    "Requisition",
                    requisition.Id);
                break;

            default:
                throw new BusinessRuleException("Unsupported department review action");
        }

        dbContext.RequisitionApprovals.Add(new RequisitionApproval
        {
            RequisitionId = requisition.Id,
            Stage = ApprovalStage.DEPT_HEAD_REVIEW,
            Decision = decision,
            ActorId = actor.Id,
            ActorRole = actor.Role,
            Comment = request.Comment?.Trim()
        });

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(actor, $"REQUISITION_DEPT_{decision}", "Requisition", requisition.Id,
            new { status = requisition.Status.ToString() }, ct);

        return WorkflowMapper.ToRequisitionResponse(requisition);
    }

    public async Task<RequisitionResponse> DeanDecisionAsync(
        long requisitionId,
        DeanRequisitionDecisionRequest request,
        CancellationToken ct = default)
    {
        var dean = await currentUserService.GetCurrentUserAsync(ct);
        var step = await _workflowConfig.GetRequiredEnabledStepForActorAsync(
            WorkflowConfigService.RequisitionWorkflow, "DEAN_APPROVAL", dean, ct);
        bool deptReviewEnabled = await _workflowConfig.IsStepEnabledAsync(
            WorkflowConfigService.RequisitionWorkflow, "DEPT_HEAD_REVIEW", ct);

        var requisition = await requisitionService.FindEntityWithDetailsAsync(requisitionId, ct);
        bool eligible = requisition.Status == RequisitionStatus.DEPT_HEAD_REVIEWED
            || (!deptReviewEnabled && requisition.Status == RequisitionStatus.SUBMITTED);
        if (!eligible)
        {
            throw new BusinessRuleException(
                $"Only DEPT_HEAD_REVIEWED requisitions may be decided by the Dean (current: {requisition.Status})");
        }

        if (step.RequiresComment && request.Action == DeanDecision.APPROVE && string.IsNullOrWhiteSpace(request.Comment))
        {
            throw new BusinessRuleException("An approval comment is required by the current workflow configuration");
        }

        if (!policyOptions.Value.AllowStandaloneStreamRequisition
            && !requisition.IsConsolidated
            && requisition.StreamId.HasValue)
        {
            throw new BusinessRuleException(
                "Institutional policy requires stream requisitions to be consolidated by Department Head before Dean approval");
        }

        ApprovalDecision decision;
        if (request.Action == DeanDecision.APPROVE)
        {
            ApplyQuantityAdjustments(requisition, request.Adjustments);
            requisition.Status = RequisitionStatus.DEAN_APPROVED;
            decision = ApprovalDecision.APPROVED;

            var finStep = await _workflowConfig.GetStepAsync(WorkflowConfigService.RequisitionWorkflow, "FINANCE_VERIFICATION", ct);
            var storeStep = await _workflowConfig.GetStepAsync(WorkflowConfigService.RequisitionWorkflow, "STORE_AVAILABILITY_CHECK", ct);

            await notificationService.QueueForRoleAsync(
                finStep?.AssignedRole ?? Role.FINANCE_OFFICER,
                "Requisition Approved by Dean",
                $"Requisition {requisition.RequisitionNumber} is ready for Finance verification/authorization.",
                NotificationType.REQUISITION_APPROVED,
                "Requisition",
                requisition.Id,
                ct);
            await notificationService.QueueForRoleAsync(
                storeStep?.AssignedRole ?? Role.STORE_OFFICER,
                "Requisition Approved by Dean",
                $"Requisition {requisition.RequisitionNumber} is ready for stock availability check.",
                NotificationType.REQUISITION_APPROVED,
                "Requisition",
                requisition.Id,
                ct);
            notificationService.QueueForUser(
                requisition.RequestedById,
                "Requisition Approved by Dean",
                $"Requisition {requisition.RequisitionNumber} was approved by the Dean.",
                NotificationType.REQUISITION_APPROVED,
                "Requisition",
                requisition.Id);
        }
        else
        {
            if (!step.CanReject)
            {
                throw new BusinessRuleException("Rejection is disabled on Dean Approval by workflow policy");
            }
            await securityPolicyService.ValidateRejectionReasonAsync(request.Comment, ct);
            requisition.Status = RequisitionStatus.DEAN_REJECTED;
            foreach (var item in requisition.Items)
            {
                item.OutstandingQuantity = 0m;
            }
            decision = ApprovalDecision.REJECTED;
            notificationService.QueueForUser(
                requisition.RequestedById,
                "Requisition Rejected by Dean",
                $"Requisition {requisition.RequisitionNumber} was rejected: {request.Comment}",
                NotificationType.REQUISITION_REJECTED,
                "Requisition",
                requisition.Id);
        }

        dbContext.RequisitionApprovals.Add(new RequisitionApproval
        {
            RequisitionId = requisition.Id,
            Stage = ApprovalStage.DEAN_APPROVAL,
            Decision = decision,
            ActorId = dean.Id,
            ActorRole = dean.Role,
            Comment = request.Comment?.Trim()
        });

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(dean, $"REQUISITION_DEAN_{decision}", "Requisition", requisition.Id,
            new { status = requisition.Status.ToString() }, ct);

        return WorkflowMapper.ToRequisitionResponse(requisition);
    }

    public async Task<RequisitionResponse> CheckAvailabilityAsync(
        long requisitionId,
        WorkflowActionRequest? request,
        CancellationToken ct = default)
    {
        var storeOfficer = await currentUserService.GetCurrentUserAsync(ct);
        var step = await _workflowConfig.GetRequiredEnabledStepForActorAsync(
            WorkflowConfigService.RequisitionWorkflow, "STORE_AVAILABILITY_CHECK", storeOfficer, ct);

        var requisition = await requisitionService.FindEntityWithDetailsAsync(requisitionId, ct);
        if (requisition.Status is not (RequisitionStatus.DEAN_APPROVED or RequisitionStatus.FINANCE_VERIFIED))
        {
            throw new BusinessRuleException(
                $"Availability can only be checked for DEAN_APPROVED or FINANCE_VERIFIED requisitions (current: {requisition.Status})");
        }

        bool anyShortage = await RefreshItemAvailabilityAsync(requisition, ct);
        bool allUnavailable = requisition.Items.All(i => i.AvailabilityStatus == AvailabilityStatus.UNAVAILABLE);
        string branchChoice = allUnavailable
            ? $"Availability=NO -> {step.NoNextStepKey ?? "PURCHASE_REQUISITION"}"
            : $"Availability=YES ({(anyShortage ? "PARTIAL" : "FULL")}) -> {step.YesNextStepKey ?? "FINANCE_VERIFICATION"}";

        dbContext.RequisitionApprovals.Add(new RequisitionApproval
        {
            RequisitionId = requisition.Id,
            Stage = ApprovalStage.STORE_AVAILABILITY_CHECK,
            Decision = ApprovalDecision.VERIFIED,
            ActorId = storeOfficer.Id,
            ActorRole = storeOfficer.Role,
            Comment = string.IsNullOrWhiteSpace(request?.Comment)
                ? branchChoice
                : $"{request.Comment.Trim()} ({branchChoice})"
        });

        if (anyShortage)
        {
            await notificationService.QueueForRoleAsync(
                Role.FINANCE_OFFICER,
                allUnavailable ? "Stock Availability NO – Purchase Required" : "Partial Stock Availability",
                $"Requisition {requisition.RequisitionNumber}: {branchChoice}.",
                NotificationType.PURCHASE_REQUEST,
                "Requisition",
                requisition.Id,
                ct);
        }
        else if (!string.IsNullOrWhiteSpace(step.YesNextStepKey))
        {
            var yesStep = await _workflowConfig.GetStepAsync(WorkflowConfigService.RequisitionWorkflow, step.YesNextStepKey, ct);
            if (yesStep is { Enabled: true })
            {
                await notificationService.QueueForRoleAsync(
                    yesStep.AssignedRole,
                    "Stock Availability YES – Ready for Next Step",
                    $"Requisition {requisition.RequisitionNumber} confirmed available ({branchChoice}).",
                    NotificationType.REQUISITION_APPROVED,
                    "Requisition",
                    requisition.Id,
                    ct);
            }
        }

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(storeOfficer, "REQUISITION_AVAILABILITY_CHECKED", "Requisition", requisition.Id,
            new { anyShortage, allUnavailable, branchChoice }, ct);

        return WorkflowMapper.ToRequisitionResponse(requisition);
    }

    public async Task<RequisitionResponse> FinanceVerifyAsync(
        long requisitionId,
        WorkflowActionRequest? request,
        CancellationToken ct = default)
    {
        var financeOfficer = await currentUserService.GetCurrentUserAsync(ct);
        await _workflowConfig.GetRequiredEnabledStepForActorAsync(
            WorkflowConfigService.RequisitionWorkflow, "FINANCE_VERIFICATION", financeOfficer, ct);

        var requisition = await requisitionService.FindEntityWithDetailsAsync(requisitionId, ct);
        if (requisition.Status != RequisitionStatus.DEAN_APPROVED)
        {
            throw new BusinessRuleException(
                $"Only DEAN_APPROVED requisitions can be verified by Finance (current: {requisition.Status})");
        }

        requisition.Status = RequisitionStatus.FINANCE_VERIFIED;
        dbContext.RequisitionApprovals.Add(new RequisitionApproval
        {
            RequisitionId = requisition.Id,
            Stage = ApprovalStage.FINANCE_VERIFICATION,
            Decision = ApprovalDecision.VERIFIED,
            ActorId = financeOfficer.Id,
            ActorRole = financeOfficer.Role,
            Comment = request?.Comment?.Trim() ?? "Requisition details verified by Finance"
        });

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(financeOfficer, "REQUISITION_FINANCE_VERIFIED", "Requisition", requisition.Id, null, ct);

        return WorkflowMapper.ToRequisitionResponse(requisition);
    }

    public async Task<RequisitionResponse> FinanceAuthorizeIssuanceAsync(
        long requisitionId,
        WorkflowActionRequest? request,
        CancellationToken ct = default)
    {
        var financeOfficer = await currentUserService.GetCurrentUserAsync(ct);
        await _workflowConfig.GetRequiredEnabledStepForActorAsync(
            WorkflowConfigService.RequisitionWorkflow, "FINANCE_AUTHORIZATION", financeOfficer, ct);

        var requisition = await requisitionService.FindEntityWithDetailsAsync(requisitionId, ct);
        if (requisition.Status is not (RequisitionStatus.DEAN_APPROVED or RequisitionStatus.FINANCE_VERIFIED))
        {
            throw new BusinessRuleException(
                $"Requisition {requisition.RequisitionNumber} must be DEAN_APPROVED or FINANCE_VERIFIED before issuance authorization (current: {requisition.Status})");
        }

        await RefreshItemAvailabilityAsync(requisition, ct);
        bool anyStockAvailable = requisition.Items.Any(i => i.AvailabilityStatus != AvailabilityStatus.UNAVAILABLE);
        if (!anyStockAvailable)
        {
            throw new BusinessRuleException(
                "No requested items are available in stock. Prepare a purchase requisition instead of authorizing issuance.");
        }

        requisition.Status = RequisitionStatus.ISSUANCE_AUTHORIZED;
        dbContext.RequisitionApprovals.Add(new RequisitionApproval
        {
            RequisitionId = requisition.Id,
            Stage = ApprovalStage.FINANCE_AUTHORIZATION,
            Decision = ApprovalDecision.AUTHORIZED,
            ActorId = financeOfficer.Id,
            ActorRole = financeOfficer.Role,
            Comment = request?.Comment?.Trim() ?? "Issuance authorized by Finance Officer"
        });

        await notificationService.QueueForRoleAsync(
            Role.STORE_OFFICER,
            "Issuance Authorized",
            $"Requisition {requisition.RequisitionNumber} is authorized for Model 22 issuance.",
            NotificationType.ISSUANCE_AUTHORIZED,
            "Requisition",
            requisition.Id,
            ct);

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(financeOfficer, "REQUISITION_ISSUANCE_AUTHORIZED", "Requisition", requisition.Id, null, ct);

        return WorkflowMapper.ToRequisitionResponse(requisition);
    }

    public async Task<RequisitionResponse> RequestStockVerificationAsync(
        long requisitionId,
        WorkflowActionRequest? request,
        CancellationToken ct = default)
    {
        var financeOfficer = await currentUserService.GetCurrentUserAsync(ct);
        if (financeOfficer.Role != Role.FINANCE_OFFICER)
        {
            throw new UnauthorizedActionException("Only the Finance Officer may request stock verification");
        }

        var requisition = await requisitionService.FindEntityWithDetailsAsync(requisitionId, ct);
        if (requisition.Status is not (RequisitionStatus.DEAN_APPROVED or RequisitionStatus.FINANCE_VERIFIED))
        {
            throw new BusinessRuleException(
                $"Stock verification can only be requested for DEAN_APPROVED or FINANCE_VERIFIED requisitions (current: {requisition.Status})");
        }

        requisition.FinanceVerificationRequestedAt = DateTimeOffset.UtcNow;
        await notificationService.QueueForRoleAsync(
            Role.STORE_OFFICER,
            "Finance Requested Stock Verification",
            $"Finance Officer requested stock verification for requisition {requisition.RequisitionNumber}.",
            NotificationType.REQUISITION_SUBMITTED,
            "Requisition",
            requisition.Id,
            ct);

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(financeOfficer, "FINANCE_STOCK_VERIFICATION_REQUESTED", "Requisition", requisition.Id,
            new { note = request?.Comment }, ct);

        return WorkflowMapper.ToRequisitionResponse(requisition);
    }

    public async Task<RequisitionResponse> RespondToStockVerificationAsync(
        long requisitionId,
        WorkflowActionRequest? request,
        CancellationToken ct = default)
    {
        var storeOfficer = await currentUserService.GetCurrentUserAsync(ct);
        if (storeOfficer.Role != Role.STORE_OFFICER)
        {
            throw new UnauthorizedActionException("Only the Store Officer may respond to stock verification requests");
        }

        var requisition = await requisitionService.FindEntityWithDetailsAsync(requisitionId, ct);
        if (requisition.Status is not (RequisitionStatus.DEAN_APPROVED or RequisitionStatus.FINANCE_VERIFIED))
        {
            throw new BusinessRuleException(
                $"Cannot respond to stock verification for requisition in status {requisition.Status}");
        }

        bool anyShortage = await RefreshItemAvailabilityAsync(requisition, ct);
        requisition.StoreVerificationRespondedAt = DateTimeOffset.UtcNow;
        requisition.StoreVerificationNote = request?.Comment?.Trim()
            ?? (anyShortage ? "Partial or zero stock available" : "Full stock confirmed available");

        dbContext.RequisitionApprovals.Add(new RequisitionApproval
        {
            RequisitionId = requisition.Id,
            Stage = ApprovalStage.STORE_AVAILABILITY_CHECK,
            Decision = ApprovalDecision.VERIFIED,
            ActorId = storeOfficer.Id,
            ActorRole = storeOfficer.Role,
            Comment = requisition.StoreVerificationNote
        });

        await notificationService.QueueForRoleAsync(
            Role.FINANCE_OFFICER,
            "Store Responded to Stock Verification",
            $"Store Officer confirmed availability for requisition {requisition.RequisitionNumber}: {requisition.StoreVerificationNote}",
            NotificationType.REQUISITION_APPROVED,
            "Requisition",
            requisition.Id,
            ct);

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(storeOfficer, "STORE_STOCK_VERIFICATION_RESPONDED", "Requisition", requisition.Id,
            new { anyShortage, note = requisition.StoreVerificationNote }, ct);

        return WorkflowMapper.ToRequisitionResponse(requisition);
    }

    public async Task<IReadOnlyList<RequisitionApprovalResponse>> GetApprovalHistoryAsync(
        long requisitionId,
        CancellationToken ct = default)
    {
        var requisition = await requisitionService.FindEntityWithDetailsAsync(requisitionId, ct);
        requisitionService.EnforceReadAccess(requisition);

        var history = await dbContext.RequisitionApprovals
            .AsNoTracking()
            .Include(a => a.Actor)
            .Where(a => a.RequisitionId == requisitionId)
            .OrderBy(a => a.DecidedAt)
            .ThenBy(a => a.Id)
            .ToListAsync(ct);

        return history.Select(WorkflowMapper.ToApprovalResponse).ToList();
    }

    private async Task<bool> RefreshItemAvailabilityAsync(Requisition requisition, CancellationToken ct)
    {
        bool anyShortage = false;
        foreach (var item in requisition.Items)
        {
            var required = item.OutstandingQuantity > 0m
                ? item.OutstandingQuantity
                : (item.ApprovedQuantity ?? item.RequestedQuantity);

            var available = await dbContext.InventoryStocks
                .Where(s => s.ItemId == item.ItemId)
                .SumAsync(s => s.QuantityOnHand - s.ReservedQuantity, ct);

            if (available >= required)
            {
                item.AvailabilityStatus = AvailabilityStatus.AVAILABLE;
            }
            else if (available > 0m)
            {
                item.AvailabilityStatus = AvailabilityStatus.PARTIALLY_AVAILABLE;
                anyShortage = true;
            }
            else
            {
                item.AvailabilityStatus = AvailabilityStatus.UNAVAILABLE;
                anyShortage = true;
            }
        }
        return anyShortage;
    }

    private static void ApplyQuantityAdjustments(
        Requisition requisition,
        IReadOnlyList<RequisitionItemQuantityAdjustment>? adjustments)
    {
        var adjMap = (adjustments ?? []).ToDictionary(a => a.ItemId, a => a);
        foreach (var item in requisition.Items)
        {
            decimal approvedQty = adjMap.TryGetValue(item.ItemId, out var adj)
                ? adj.ApprovedQuantity
                : (item.ApprovedQuantity ?? item.RequestedQuantity);

            item.ApprovedQuantity = approvedQty;
            item.OutstandingQuantity = Math.Max(0m, approvedQty - item.IssuedQuantity);
            if (adj?.Remarks is not null)
            {
                item.Remarks = adj.Remarks.Trim();
            }
        }
    }
}
