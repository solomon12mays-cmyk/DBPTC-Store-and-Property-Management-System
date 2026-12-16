using DbptcSpms.Api.Common;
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

public sealed class PurchaseRequisitionService(
    AppDbContext dbContext,
    CurrentUserService currentUserService,
    AuditLogService auditLogService,
    NotificationService notificationService,
    SecurityPolicyService securityPolicyService,
    IOptions<PolicyOptions> policyOptions)
{
    public async Task<PurchaseRequisitionResponse> CreateAsync(
        CreatePurchaseRequisitionRequest request,
        CancellationToken ct = default)
    {
        var financeOfficer = await currentUserService.GetCurrentUserAsync(ct);
        if (financeOfficer.Role != Role.FINANCE_OFFICER)
        {
            throw new UnauthorizedActionException("Only the Finance Officer may prepare purchase requisitions");
        }

        Requisition? source = null;
        if (request.SourceRequisitionId.HasValue)
        {
            source = await dbContext.Requisitions.FirstOrDefaultAsync(r => r.Id == request.SourceRequisitionId.Value, ct)
                ?? throw new ResourceNotFoundException("Requisition", request.SourceRequisitionId.Value);

            if (source.Status is not (RequisitionStatus.DEAN_APPROVED
                or RequisitionStatus.FINANCE_VERIFIED
                or RequisitionStatus.ISSUANCE_AUTHORIZED
                or RequisitionStatus.PARTIALLY_ISSUED))
            {
                throw new BusinessRuleException(
                    $"Purchase requisition cannot be linked to requisition {source.RequisitionNumber} in status {source.Status}");
            }
        }

        var itemsById = await LoadAndValidateItemsAsync(request.Items, ct);

        var purchase = new PurchaseRequisition
        {
            PurchaseNumber = $"PR-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
            SourceRequisitionId = source?.Id,
            SourceRequisition = source,
            PreparedById = financeOfficer.Id,
            PreparedBy = financeOfficer,
            Status = PurchaseRequisitionStatus.DRAFT,
            Justification = request.Justification.Trim()
        };

        decimal estimatedTotal = 0m;
        foreach (var line in request.Items)
        {
            var item = itemsById[line.ItemId];
            estimatedTotal += decimal.Round(line.RequestedQuantity * line.EstimatedUnitCost, 4, MidpointRounding.AwayFromZero);
            purchase.Items.Add(new PurchaseRequisitionItem
            {
                PurchaseRequisition = purchase,
                ItemId = item.Id,
                Item = item,
                RequestedQuantity = line.RequestedQuantity,
                ReceivedQuantity = 0m,
                EstimatedUnitCost = line.EstimatedUnitCost,
                Specifications = line.Specifications?.Trim()
            });
        }
        purchase.EstimatedTotal = estimatedTotal;

        if (source is not null && source.Status is RequisitionStatus.DEAN_APPROVED or RequisitionStatus.FINANCE_VERIFIED)
        {
            source.Status = RequisitionStatus.PURCHASE_REQUESTED;
        }

        dbContext.PurchaseRequisitions.Add(purchase);

        if (request.SubmitImmediately)
        {
            await ApplySubmissionTransitionAsync(purchase, financeOfficer, ct);
        }

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(financeOfficer, "PURCHASE_REQUISITION_CREATED", "PurchaseRequisition", purchase.Id,
            new { purchaseNumber = purchase.PurchaseNumber, estimatedTotal = purchase.EstimatedTotal, status = purchase.Status.ToString() }, ct);

        return WorkflowMapper.ToPurchaseResponse(purchase);
    }

    public async Task<PurchaseRequisitionResponse> SubmitAsync(long id, CancellationToken ct = default)
    {
        var financeOfficer = await currentUserService.GetCurrentUserAsync(ct);
        if (financeOfficer.Role != Role.FINANCE_OFFICER)
        {
            throw new UnauthorizedActionException("Only the Finance Officer may submit purchase requisitions");
        }

        var purchase = await FindEntityAsync(id, ct);
        if (purchase.Status != PurchaseRequisitionStatus.DRAFT)
        {
            throw new BusinessRuleException($"Only DRAFT purchase requisitions can be submitted (current: {purchase.Status})");
        }

        await ApplySubmissionTransitionAsync(purchase, financeOfficer, ct);
        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(financeOfficer, "PURCHASE_REQUISITION_SUBMITTED", "PurchaseRequisition", purchase.Id,
            new { status = purchase.Status.ToString() }, ct);

        return WorkflowMapper.ToPurchaseResponse(purchase);
    }

    public async Task<PurchaseRequisitionResponse> DecideAsync(
        long id,
        PurchaseRequisitionDecisionRequest request,
        CancellationToken ct = default)
    {
        var dean = await currentUserService.GetCurrentUserAsync(ct);
        if (dean.Role != Role.DEAN)
        {
            throw new UnauthorizedActionException("Only the Dean of the College may approve or reject purchase requisitions");
        }

        var purchase = await FindEntityAsync(id, ct);
        if (purchase.Status != PurchaseRequisitionStatus.SUBMITTED)
        {
            throw new BusinessRuleException(
                $"Only SUBMITTED purchase requisitions can be reviewed by the Dean (current: {purchase.Status})");
        }

        if (request.Action == DeanDecision.REJECT)
        {
            await securityPolicyService.ValidateRejectionReasonAsync(request.Comment, ct);
        }

        purchase.ApprovedById = dean.Id;
        purchase.ApprovedBy = dean;
        purchase.DecidedAt = DateTimeOffset.UtcNow;
        purchase.DecisionComment = request.Comment?.Trim();
        purchase.Status = request.Action == DeanDecision.APPROVE
            ? PurchaseRequisitionStatus.DEAN_APPROVED
            : PurchaseRequisitionStatus.DEAN_REJECTED;

        notificationService.QueueForUser(
            purchase.PreparedById,
            $"Purchase Requisition {purchase.Status}",
            $"Purchase requisition {purchase.PurchaseNumber} was {purchase.Status} by {dean.FullName}.",
            NotificationType.PURCHASE_REQUEST,
            "PurchaseRequisition",
            purchase.Id);

        if (purchase.Status == PurchaseRequisitionStatus.DEAN_APPROVED)
        {
            await notificationService.QueueForRoleAsync(
                Role.STORE_OFFICER,
                "Purchase Requisition Approved",
                $"Purchase requisition {purchase.PurchaseNumber} was approved by the Dean.",
                NotificationType.PURCHASE_REQUEST,
                "PurchaseRequisition",
                purchase.Id,
                ct);
        }

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(dean, $"PURCHASE_REQUISITION_{purchase.Status}", "PurchaseRequisition", purchase.Id,
            new { comment = purchase.DecisionComment }, ct);

        return WorkflowMapper.ToPurchaseResponse(purchase);
    }

    public async Task<PurchaseRequisitionResponse> MarkOrderedAsync(long id, CancellationToken ct = default)
    {
        var financeOfficer = await currentUserService.GetCurrentUserAsync(ct);
        if (financeOfficer.Role != Role.FINANCE_OFFICER)
        {
            throw new UnauthorizedActionException("Only the Finance Officer may mark a purchase requisition as ORDERED");
        }

        var purchase = await FindEntityAsync(id, ct);
        if (purchase.Status != PurchaseRequisitionStatus.DEAN_APPROVED)
        {
            throw new BusinessRuleException(
                $"Only DEAN_APPROVED purchase requisitions can be marked ORDERED (current: {purchase.Status})");
        }

        purchase.Status = PurchaseRequisitionStatus.ORDERED;
        await notificationService.QueueForRoleAsync(
            Role.STORE_OFFICER,
            "Purchase Order Placed",
            $"Purchase requisition {purchase.PurchaseNumber} has been ordered and is awaiting Model 19 delivery.",
            NotificationType.PURCHASE_REQUEST,
            "PurchaseRequisition",
            purchase.Id,
            ct);

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(financeOfficer, "PURCHASE_REQUISITION_ORDERED", "PurchaseRequisition", purchase.Id, null, ct);

        return WorkflowMapper.ToPurchaseResponse(purchase);
    }

    public async Task<PurchaseRequisitionResponse> UpdateProcurementDocumentsAsync(
        long id,
        UpdateProcurementDocsRequest request,
        CancellationToken ct = default)
    {
        var financeOfficer = await currentUserService.GetCurrentUserAsync(ct);
        if (financeOfficer.Role != Role.FINANCE_OFFICER)
        {
            throw new UnauthorizedActionException("Only the Finance Officer may prepare procurement documents");
        }

        var purchase = await FindEntityAsync(id, ct);
        purchase.ProcurementDocReference = request.ProcurementDocReference.Trim();
        purchase.ProcurementNotes = request.ProcurementNotes?.Trim();

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(financeOfficer, "PROCUREMENT_DOCS_UPDATED", "PurchaseRequisition", purchase.Id,
            new { purchase.ProcurementDocReference }, ct);

        return WorkflowMapper.ToPurchaseResponse(purchase);
    }

    public async Task<PurchaseRequisitionResponse> AuthorizeBudgetSourceAsync(
        long id,
        AuthorizeBudgetRequest request,
        CancellationToken ct = default)
    {
        var dean = await currentUserService.GetCurrentUserAsync(ct);
        if (dean.Role != Role.DEAN)
        {
            throw new UnauthorizedActionException("Only the Dean may authorize procurement and budget source");
        }

        var purchase = await FindEntityAsync(id, ct);
        if (purchase.Status is PurchaseRequisitionStatus.DEAN_REJECTED or PurchaseRequisitionStatus.CANCELLED)
        {
            throw new BusinessRuleException($"Cannot authorize budget on {purchase.Status} purchase requisition");
        }

        purchase.BudgetSource = request.BudgetSource.Trim();
        purchase.BudgetAuthorizedById = dean.Id;
        purchase.BudgetAuthorizedBy = dean;
        purchase.BudgetAuthorizedAt = DateTimeOffset.UtcNow;
        if (!string.IsNullOrWhiteSpace(request.Comment))
        {
            purchase.DecisionComment = request.Comment.Trim();
        }

        await notificationService.QueueForRoleAsync(
            Role.FINANCE_OFFICER,
            "Budget Source Authorized",
            $"Dean authorized budget source '{purchase.BudgetSource}' for {purchase.PurchaseNumber}.",
            NotificationType.PURCHASE_REQUEST,
            "PurchaseRequisition",
            purchase.Id,
            ct);

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(dean, "PROCUREMENT_BUDGET_AUTHORIZED", "PurchaseRequisition", purchase.Id,
            new { purchase.BudgetSource }, ct);

        return WorkflowMapper.ToPurchaseResponse(purchase);
    }

    public async Task<PurchaseRequisitionResponse> GetByIdAsync(long id, CancellationToken ct = default) =>
        WorkflowMapper.ToPurchaseResponse(await FindEntityAsync(id, ct));

    public async Task<PageResponse<PurchaseRequisitionResponse>> SearchAsync(
        PurchaseRequisitionStatus? status,
        string? search,
        int page,
        int size,
        CancellationToken ct = default)
    {
        var query = dbContext.PurchaseRequisitions
            .AsNoTracking()
            .Include(p => p.SourceRequisition)
            .Include(p => p.PreparedBy)
            .Include(p => p.ApprovedBy)
            .Include(p => p.BudgetAuthorizedBy)
            .Include(p => p.Items).ThenInclude(i => i.Item)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(p => p.Status == status.Value);
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(p =>
                p.PurchaseNumber.ToLower().Contains(term)
                || p.Justification.ToLower().Contains(term));
        }

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderByDescending(p => p.CreatedAt)
            .Skip(page * size)
            .Take(size)
            .ToListAsync(ct);

        return PageResponse<PurchaseRequisitionResponse>.From(
            items.Select(WorkflowMapper.ToPurchaseResponse).ToList(),
            page,
            size,
            total);
    }

    private async Task ApplySubmissionTransitionAsync(
        PurchaseRequisition purchase,
        User financeOfficer,
        CancellationToken ct)
    {
        purchase.SubmittedAt = DateTimeOffset.UtcNow;
        var threshold = policyOptions.Value.PurchaseApprovalThreshold;

        if (threshold > 0m && purchase.EstimatedTotal <= threshold)
        {
            purchase.Status = PurchaseRequisitionStatus.DEAN_APPROVED;
            purchase.DecidedAt = DateTimeOffset.UtcNow;
            purchase.DecisionComment = $"Auto-approved under policy threshold ({threshold})";
            return;
        }

        purchase.Status = PurchaseRequisitionStatus.SUBMITTED;
        await notificationService.QueueForRoleAsync(
            Role.DEAN,
            "Purchase Requisition Pending Approval",
            $"Purchase requisition {purchase.PurchaseNumber} (Est. {purchase.EstimatedTotal}) was submitted by {financeOfficer.FullName}.",
            NotificationType.PURCHASE_REQUEST,
            "PurchaseRequisition",
            purchase.Id,
            ct);
    }

    private async Task<PurchaseRequisition> FindEntityAsync(long id, CancellationToken ct) =>
        await dbContext.PurchaseRequisitions
            .Include(p => p.SourceRequisition)
            .Include(p => p.PreparedBy)
            .Include(p => p.ApprovedBy)
            .Include(p => p.BudgetAuthorizedBy)
            .Include(p => p.Items).ThenInclude(i => i.Item)
            .FirstOrDefaultAsync(p => p.Id == id, ct)
        ?? throw new ResourceNotFoundException("PurchaseRequisition", id);

    private async Task<Dictionary<long, Item>> LoadAndValidateItemsAsync(
        IReadOnlyList<PurchaseRequisitionItemRequest> lines,
        CancellationToken ct)
    {
        var itemIds = lines.Select(l => l.ItemId).ToList();
        if (itemIds.Distinct().Count() != itemIds.Count)
        {
            throw new BusinessRuleException("Duplicate items are not allowed within a single purchase requisition");
        }

        var items = await dbContext.Items.Where(i => itemIds.Contains(i.Id)).ToDictionaryAsync(i => i.Id, ct);
        if (items.Count != itemIds.Count)
        {
            throw new ResourceNotFoundException("One or more items do not exist");
        }
        return items;
    }
}
