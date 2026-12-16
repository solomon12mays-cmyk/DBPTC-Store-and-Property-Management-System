using DbptcSpms.Api.Common;
using DbptcSpms.Api.Data;
using DbptcSpms.Api.Domain.Entities;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Exceptions;
using DbptcSpms.Api.Mappers;
using DbptcSpms.Api.Security;
using DbptcSpms.Api.Services.System;
using Microsoft.EntityFrameworkCore;

namespace DbptcSpms.Api.Services.Workflow;

public sealed class RequisitionService(
    AppDbContext dbContext,
    CurrentUserService currentUserService,
    AuditLogService auditLogService,
    NotificationService notificationService,
    WorkflowConfigService? workflowConfigService = null)
{
    private readonly WorkflowConfigService _workflowConfig =
        workflowConfigService ?? new WorkflowConfigService(dbContext, currentUserService, auditLogService);
    public async Task<RequisitionResponse> CreateAsync(CreateRequisitionRequest request, CancellationToken ct = default)
    {
        var actor = await currentUserService.GetCurrentUserAsync(ct);
        if (actor.Role is not (Role.STREAM or Role.SHOP_ASSISTANT or Role.DEPARTMENT_HEAD))
        {
            throw new UnauthorizedActionException("Only Shop Assistants / Stream Coordinators or Department Heads may create requisitions");
        }
        if (!actor.DepartmentId.HasValue)
        {
            throw new BusinessRuleException("Requester must belong to a department");
        }

        var itemsById = await LoadAndValidateItemsAsync(request.RequisitionType, request.Items, ct);

        var requisition = new Requisition
        {
            RequisitionNumber = $"REQ-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
            RequisitionType = request.RequisitionType,
            DepartmentId = actor.DepartmentId.Value,
            Department = actor.Department!,
            StreamId = actor.StreamId,
            Stream = actor.Stream,
            RequestedById = actor.Id,
            RequestedBy = actor,
            IsConsolidated = false,
            Status = request.SubmitImmediately ? RequisitionStatus.SUBMITTED : RequisitionStatus.DRAFT,
            Purpose = request.Purpose.Trim(),
            NeededByDate = request.NeededByDate,
            SubmittedAt = request.SubmitImmediately ? DateTimeOffset.UtcNow : null
        };

        foreach (var line in request.Items)
        {
            var item = itemsById[line.ItemId];
            requisition.Items.Add(new RequisitionItem
            {
                Requisition = requisition,
                ItemId = item.Id,
                Item = item,
                RequestedQuantity = line.RequestedQuantity,
                OutstandingQuantity = line.RequestedQuantity,
                AvailabilityStatus = AvailabilityStatus.UNCHECKED,
                Remarks = line.Remarks?.Trim()
            });
        }

        dbContext.Requisitions.Add(requisition);
        await dbContext.SaveChangesAsync(ct);

        if (request.SubmitImmediately)
        {
            await RecordSubmissionAsync(requisition, actor, ct);
        }

        await auditLogService.RecordAsync(actor, "REQUISITION_CREATED", "Requisition", requisition.Id,
            new { requisitionNumber = requisition.RequisitionNumber, status = requisition.Status.ToString() }, ct);

        return WorkflowMapper.ToRequisitionResponse(requisition);
    }

    public async Task<RequisitionResponse> UpdateDraftAsync(
        long id,
        UpdateRequisitionRequest request,
        CancellationToken ct = default)
    {
        var requisition = await FindEntityWithDetailsAsync(id, ct);
        var actor = await currentUserService.GetCurrentUserAsync(ct);

        if (requisition.RequestedById != actor.Id)
        {
            throw new UnauthorizedActionException("Only the requisition creator may modify this draft");
        }
        if (requisition.Status != RequisitionStatus.DRAFT)
        {
            throw new BusinessRuleException($"Only DRAFT requisitions can be edited (current: {requisition.Status})");
        }

        var itemsById = await LoadAndValidateItemsAsync(request.RequisitionType, request.Items, ct);

        requisition.RequisitionType = request.RequisitionType;
        requisition.Purpose = request.Purpose.Trim();
        requisition.NeededByDate = request.NeededByDate;
        requisition.Items.Clear();

        foreach (var line in request.Items)
        {
            var item = itemsById[line.ItemId];
            requisition.Items.Add(new RequisitionItem
            {
                Requisition = requisition,
                ItemId = item.Id,
                Item = item,
                RequestedQuantity = line.RequestedQuantity,
                OutstandingQuantity = line.RequestedQuantity,
                AvailabilityStatus = AvailabilityStatus.UNCHECKED,
                Remarks = line.Remarks?.Trim()
            });
        }

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(actor, "REQUISITION_UPDATED", "Requisition", requisition.Id, null, ct);

        return WorkflowMapper.ToRequisitionResponse(requisition);
    }

    public async Task<RequisitionResponse> SubmitAsync(long id, CancellationToken ct = default)
    {
        var requisition = await FindEntityWithDetailsAsync(id, ct);
        var actor = await currentUserService.GetCurrentUserAsync(ct);

        if (requisition.RequestedById != actor.Id)
        {
            throw new UnauthorizedActionException("Only the requisition creator may submit it");
        }
        if (requisition.Status != RequisitionStatus.DRAFT)
        {
            throw new BusinessRuleException($"Only DRAFT requisitions can be submitted (current: {requisition.Status})");
        }

        requisition.Status = RequisitionStatus.SUBMITTED;
        requisition.SubmittedAt = DateTimeOffset.UtcNow;

        await RecordSubmissionAsync(requisition, actor, ct);
        await auditLogService.RecordAsync(actor, "REQUISITION_SUBMITTED", "Requisition", requisition.Id, null, ct);

        return WorkflowMapper.ToRequisitionResponse(requisition);
    }

    public async Task<RequisitionResponse> CancelAsync(long id, CancellationToken ct = default)
    {
        var requisition = await FindEntityWithDetailsAsync(id, ct);
        var actor = await currentUserService.GetCurrentUserAsync(ct);

        if (requisition.RequestedById != actor.Id)
        {
            throw new UnauthorizedActionException("Only the requisition creator may cancel it");
        }
        if (requisition.Status is not (RequisitionStatus.DRAFT or RequisitionStatus.SUBMITTED))
        {
            throw new BusinessRuleException($"Requisition cannot be cancelled in status {requisition.Status}");
        }

        requisition.Status = RequisitionStatus.CANCELLED;
        foreach (var item in requisition.Items)
        {
            item.OutstandingQuantity = 0m;
        }

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(actor, "REQUISITION_CANCELLED", "Requisition", requisition.Id, null, ct);

        return WorkflowMapper.ToRequisitionResponse(requisition);
    }

    public async Task<RequisitionResponse> ConsolidateAsync(
        ConsolidateRequisitionsRequest request,
        CancellationToken ct = default)
    {
        var deptHead = await currentUserService.GetCurrentUserAsync(ct);
        if (deptHead.Role != Role.DEPARTMENT_HEAD || !deptHead.DepartmentId.HasValue)
        {
            throw new UnauthorizedActionException("Only a Department Head may consolidate department requisitions");
        }

        var distinctIds = request.RequisitionIds.Distinct().ToList();
        var children = await dbContext.Requisitions
            .Include(r => r.Department)
            .Include(r => r.RequestedBy)
            .Include(r => r.Items).ThenInclude(i => i.Item)
            .Where(r => distinctIds.Contains(r.Id))
            .ToListAsync(ct);

        if (children.Count != distinctIds.Count)
        {
            throw new ResourceNotFoundException("One or more requisitions to consolidate were not found");
        }

        var reqType = children[0].RequisitionType;
        foreach (var child in children)
        {
            if (child.DepartmentId != deptHead.DepartmentId.Value)
            {
                throw new UnauthorizedActionException(
                    $"Requisition {child.RequisitionNumber} does not belong to your department");
            }
            if (child.IsConsolidated)
            {
                throw new BusinessRuleException($"Requisition {child.RequisitionNumber} is already consolidated");
            }
            if (child.Status is not (RequisitionStatus.SUBMITTED or RequisitionStatus.DEPT_HEAD_REVIEWED))
            {
                throw new BusinessRuleException(
                    $"Requisition {child.RequisitionNumber} must be SUBMITTED or DEPT_HEAD_REVIEWED to consolidate (current: {child.Status})");
            }
            if (child.RequisitionType != reqType)
            {
                throw new BusinessRuleException("All consolidated requisitions must share the same requisition type");
            }
        }

        var adjustments = (request.Adjustments ?? [])
            .ToDictionary(a => a.ItemId, a => a);

        var consolidated = new Requisition
        {
            RequisitionNumber = $"CREQ-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
            RequisitionType = reqType,
            DepartmentId = deptHead.DepartmentId.Value,
            Department = deptHead.Department!,
            RequestedById = deptHead.Id,
            RequestedBy = deptHead,
            IsConsolidated = true,
            Status = RequisitionStatus.DEPT_HEAD_REVIEWED,
            Purpose = request.Purpose.Trim(),
            NeededByDate = request.NeededByDate,
            SubmittedAt = DateTimeOffset.UtcNow
        };

        var aggregated = children
            .SelectMany(c => c.Items)
            .GroupBy(i => i.ItemId);

        foreach (var group in aggregated)
        {
            var sampleItem = group.First().Item;
            var totalRequested = group.Sum(x => x.ApprovedQuantity ?? x.RequestedQuantity);
            var adjustedQty = adjustments.TryGetValue(sampleItem.Id, out var adj)
                ? adj.ApprovedQuantity
                : totalRequested;

            consolidated.Items.Add(new RequisitionItem
            {
                Requisition = consolidated,
                ItemId = sampleItem.Id,
                Item = sampleItem,
                RequestedQuantity = totalRequested,
                ApprovedQuantity = adjustedQty,
                OutstandingQuantity = adjustedQty,
                AvailabilityStatus = AvailabilityStatus.UNCHECKED,
                Remarks = adj?.Remarks?.Trim()
            });
        }

        dbContext.Requisitions.Add(consolidated);
        await dbContext.SaveChangesAsync(ct);

        foreach (var child in children)
        {
            child.ParentConsolidatedId = consolidated.Id;
            child.ParentConsolidated = consolidated;
            child.Status = RequisitionStatus.CONSOLIDATED;

            dbContext.RequisitionApprovals.Add(new RequisitionApproval
            {
                RequisitionId = child.Id,
                Stage = ApprovalStage.DEPT_HEAD_REVIEW,
                Decision = ApprovalDecision.CONSOLIDATED,
                ActorId = deptHead.Id,
                ActorRole = deptHead.Role,
                Comment = $"Consolidated into {consolidated.RequisitionNumber}"
            });
        }

        dbContext.RequisitionApprovals.Add(new RequisitionApproval
        {
            RequisitionId = consolidated.Id,
            Stage = ApprovalStage.DEPT_HEAD_REVIEW,
            Decision = ApprovalDecision.FORWARDED,
            ActorId = deptHead.Id,
            ActorRole = deptHead.Role,
            Comment = request.Comment?.Trim() ?? "Consolidated department request forwarded to Dean"
        });

        await notificationService.QueueForRoleAsync(
            Role.DEAN,
            "Consolidated Requisition Awaiting Approval",
            $"Consolidated requisition {consolidated.RequisitionNumber} from {deptHead.Department!.Name} requires your review.",
            NotificationType.REQUISITION_SUBMITTED,
            "Requisition",
            consolidated.Id,
            ct);

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(deptHead, "REQUISITIONS_CONSOLIDATED", "Requisition", consolidated.Id,
            new { consolidatedNumber = consolidated.RequisitionNumber, childIds = distinctIds }, ct);

        return WorkflowMapper.ToRequisitionResponse(consolidated);
    }

    public async Task<RequisitionResponse> GetByIdAsync(long id, CancellationToken ct = default)
    {
        var requisition = await FindEntityWithDetailsAsync(id, ct);
        EnforceReadAccess(requisition);
        return WorkflowMapper.ToRequisitionResponse(requisition);
    }

    public async Task<PageResponse<RequisitionResponse>> SearchAsync(
        RequisitionStatus? status,
        RequisitionType? type,
        long? departmentId,
        bool? consolidatedOnly,
        string? search,
        int page,
        int size,
        CancellationToken ct = default)
    {
        var query = dbContext.Requisitions
            .AsNoTracking()
            .Include(r => r.Department)
            .Include(r => r.Stream)
            .Include(r => r.RequestedBy)
            .Include(r => r.Items).ThenInclude(i => i.Item)
            .AsQueryable();

        if (currentUserService.UserRole is Role.STREAM or Role.SHOP_ASSISTANT)
        {
            var userId = currentUserService.UserId;
            query = query.Where(r => r.RequestedById == userId);
        }
        else if (currentUserService.UserRole == Role.DEPARTMENT_HEAD)
        {
            var deptId = currentUserService.DepartmentId
                ?? throw new UnauthorizedActionException("Department Head is not assigned to a department");
            query = query.Where(r => r.DepartmentId == deptId);
        }
        else if (departmentId.HasValue)
        {
            query = query.Where(r => r.DepartmentId == departmentId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(r => r.Status == status.Value);
        }
        if (type.HasValue)
        {
            query = query.Where(r => r.RequisitionType == type.Value);
        }
        if (consolidatedOnly.HasValue)
        {
            query = query.Where(r => r.IsConsolidated == consolidatedOnly.Value);
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(r =>
                r.RequisitionNumber.ToLower().Contains(term)
                || r.Purpose.ToLower().Contains(term));
        }

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderByDescending(r => r.CreatedAt)
            .Skip(page * size)
            .Take(size)
            .ToListAsync(ct);

        return PageResponse<RequisitionResponse>.From(
            items.Select(WorkflowMapper.ToRequisitionResponse).ToList(),
            page,
            size,
            total);
    }

    public async Task<Requisition> FindEntityWithDetailsAsync(long id, CancellationToken ct = default) =>
        await dbContext.Requisitions
            .Include(r => r.Department)
            .Include(r => r.Stream)
            .Include(r => r.RequestedBy)
            .Include(r => r.Items).ThenInclude(i => i.Item)
            .FirstOrDefaultAsync(r => r.Id == id, ct)
        ?? throw new ResourceNotFoundException("Requisition", id);

    public void EnforceReadAccess(Requisition requisition)
    {
        switch (currentUserService.UserRole)
        {
            case Role.DEAN:
            case Role.FINANCE_OFFICER:
            case Role.STORE_OFFICER:
                return;
            case Role.DEPARTMENT_HEAD:
                if (currentUserService.DepartmentId != requisition.DepartmentId)
                {
                    throw new UnauthorizedActionException("Department Head may only view requisitions in their department");
                }
                return;
            case Role.STREAM:
            case Role.SHOP_ASSISTANT:
                if (requisition.RequestedById != currentUserService.UserId)
                {
                    throw new UnauthorizedActionException("Shop/Stream users may only view their own requisitions");
                }
                return;
        }
    }

    private async Task<Dictionary<long, Item>> LoadAndValidateItemsAsync(
        RequisitionType reqType,
        IReadOnlyList<RequisitionItemRequest> lines,
        CancellationToken ct)
    {
        var itemIds = lines.Select(l => l.ItemId).ToList();
        if (itemIds.Distinct().Count() != itemIds.Count)
        {
            throw new BusinessRuleException("Duplicate items are not allowed within a single requisition");
        }

        var items = await dbContext.Items
            .Where(i => itemIds.Contains(i.Id))
            .ToDictionaryAsync(i => i.Id, ct);

        if (items.Count != itemIds.Count)
        {
            throw new ResourceNotFoundException("One or more requested items do not exist");
        }

        var expectedItemType = reqType == RequisitionType.MATERIAL ? ItemType.CONSUMABLE : ItemType.FIXED_ASSET;
        foreach (var item in items.Values)
        {
            if (!item.Active)
            {
                throw new BusinessRuleException($"Item {item.ItemCode} is inactive");
            }
            if (item.ItemType != expectedItemType)
            {
                throw new BusinessRuleException(
                    $"Item {item.ItemCode} ({item.ItemType}) is incompatible with {reqType} requisition");
            }
        }

        return items;
    }

    private async Task RecordSubmissionAsync(Requisition requisition, User actor, CancellationToken ct)
    {
        dbContext.RequisitionApprovals.Add(new RequisitionApproval
        {
            RequisitionId = requisition.Id,
            Stage = ApprovalStage.STREAM_SUBMISSION,
            Decision = ApprovalDecision.SUBMITTED,
            ActorId = actor.Id,
            ActorRole = actor.Role,
            Comment = "Requisition submitted"
        });

        var deptStep = await _workflowConfig.GetStepAsync(WorkflowConfigService.RequisitionWorkflow, "DEPT_HEAD_REVIEW", ct);
        var deanStep = await _workflowConfig.GetStepAsync(WorkflowConfigService.RequisitionWorkflow, "DEAN_APPROVAL", ct);

        if (deptStep is not null && !deptStep.Enabled)
        {
            if (deanStep is not null && !deanStep.Enabled)
            {
                requisition.Status = RequisitionStatus.DEAN_APPROVED;
                var storeStep = await _workflowConfig.GetStepAsync(WorkflowConfigService.RequisitionWorkflow, "STORE_AVAILABILITY_CHECK", ct);
                if (storeStep is { Enabled: true })
                {
                    await notificationService.QueueForRoleAsync(
                        storeStep.AssignedRole,
                        "Requisition Ready for Store Availability Check",
                        $"Requisition {requisition.RequisitionNumber} skipped disabled review stages and is ready.",
                        NotificationType.REQUISITION_APPROVED,
                        "Requisition",
                        requisition.Id,
                        ct);
                }
            }
            else
            {
                requisition.Status = RequisitionStatus.DEPT_HEAD_REVIEWED;
                if (deanStep is not null)
                {
                    await notificationService.QueueForRoleAsync(
                        deanStep.AssignedRole,
                        "Requisition Ready for Approval",
                        $"Requisition {requisition.RequisitionNumber} skipped disabled department review and awaits approval.",
                        NotificationType.REQUISITION_SUBMITTED,
                        "Requisition",
                        requisition.Id,
                        ct);
                }
            }

            await dbContext.SaveChangesAsync(ct);
            return;
        }

        if (deptStep is null || deptStep.AssignedRole == Role.DEPARTMENT_HEAD)
        {
            var deptHeads = await dbContext.Users
                .Where(u => u.Role == Role.DEPARTMENT_HEAD && u.DepartmentId == requisition.DepartmentId && u.Active)
                .Select(u => u.Id)
                .ToListAsync(ct);

            foreach (var headId in deptHeads)
            {
                notificationService.QueueForUser(
                    headId,
                    "New Stream Requisition",
                    $"Requisition {requisition.RequisitionNumber} was submitted by {actor.FullName}.",
                    NotificationType.REQUISITION_SUBMITTED,
                    "Requisition",
                    requisition.Id);
            }
        }
        else
        {
            await notificationService.QueueForRoleAsync(
                deptStep.AssignedRole,
                "New Stream Requisition",
                $"Requisition {requisition.RequisitionNumber} was submitted by {actor.FullName}.",
                NotificationType.REQUISITION_SUBMITTED,
                "Requisition",
                requisition.Id,
                ct);
        }

        await dbContext.SaveChangesAsync(ct);
    }
}
