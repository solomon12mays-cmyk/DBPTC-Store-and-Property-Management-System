using DbptcSpms.Api.Common;
using DbptcSpms.Api.Data;
using DbptcSpms.Api.Domain.Entities;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Exceptions;
using DbptcSpms.Api.Security;
using DbptcSpms.Api.Services.System;
using Microsoft.EntityFrameworkCore;

namespace DbptcSpms.Api.Services.Planning;

public sealed class ConsumablePlanningService(
    AppDbContext dbContext,
    CurrentUserService currentUserService,
    AuditLogService auditLogService,
    NotificationService notificationService)
{
    public async Task<AllocationStandardResponse> ConfigureStandardAsync(
        AllocationStandardRequest request,
        CancellationToken ct = default)
    {
        var dean = await currentUserService.GetCurrentUserAsync(ct);
        if (dean.Role != Role.DEAN)
        {
            throw new UnauthorizedActionException("Only the Dean may configure monthly consumable allocation standards");
        }
        if (request.EffectiveTo.HasValue && request.EffectiveTo.Value < request.EffectiveFrom)
        {
            throw new BusinessRuleException("EffectiveTo date must be on or after EffectiveFrom date");
        }

        var item = await dbContext.Items.FirstOrDefaultAsync(i => i.Id == request.ItemId, ct)
            ?? throw new ResourceNotFoundException("Item", request.ItemId);
        if (item.ItemType != ItemType.CONSUMABLE)
        {
            throw new BusinessRuleException($"Item {item.ItemCode} is not a CONSUMABLE item");
        }

        bool active = request.Active ?? true;
        if (active)
        {
            var previousActive = await dbContext.ConsumableAllocationStandards
                .Where(s => s.ItemId == item.Id && s.Active)
                .ToListAsync(ct);
            foreach (var prev in previousActive)
            {
                prev.Active = false;
            }
        }

        var standard = new ConsumableAllocationStandard
        {
            ItemId = item.Id,
            Item = item,
            QuantityPerStaff = request.QuantityPerStaff,
            EffectiveFrom = request.EffectiveFrom,
            EffectiveTo = request.EffectiveTo,
            Active = active,
            ConfiguredById = dean.Id,
            ConfiguredBy = dean
        };

        dbContext.ConsumableAllocationStandards.Add(standard);
        await dbContext.SaveChangesAsync(ct);

        await auditLogService.RecordAsync(dean, "ALLOCATION_STANDARD_CONFIGURED", "ConsumableAllocationStandard", standard.Id,
            new { itemCode = item.ItemCode, quantityPerStaff = standard.QuantityPerStaff }, ct);

        return ToStandardResponse(standard);
    }

    public async Task<IReadOnlyList<AllocationStandardResponse>> GetActiveStandardsAsync(CancellationToken ct = default)
    {
        var standards = await dbContext.ConsumableAllocationStandards
            .AsNoTracking()
            .Include(s => s.Item)
            .Include(s => s.ConfiguredBy)
            .Where(s => s.Active)
            .OrderBy(s => s.Item.Name)
            .ToListAsync(ct);

        return standards.Select(ToStandardResponse).ToList();
    }

    public async Task<MonthlyConsumablePlanResponse> CalculatePlanAsync(
        CalculateMonthlyPlanRequest request,
        CancellationToken ct = default)
    {
        var actor = await currentUserService.GetCurrentUserAsync(ct);
        if (actor.Role is not (Role.DEAN or Role.FINANCE_OFFICER or Role.STORE_OFFICER))
        {
            throw new UnauthorizedActionException("Only Dean, Finance Officer, or Store Officer may calculate monthly consumable plans");
        }

        bool exists = await dbContext.MonthlyConsumablePlans.AnyAsync(p =>
            p.PlanYear == request.PlanYear
            && p.PlanMonth == request.PlanMonth
            && p.DepartmentId == request.DepartmentId, ct);
        if (exists)
        {
            throw new ConflictException(
                $"Monthly consumable plan already exists for department {request.DepartmentId} in {request.PlanYear}-{request.PlanMonth:D2}");
        }

        var department = await dbContext.Departments.FirstOrDefaultAsync(d => d.Id == request.DepartmentId, ct)
            ?? throw new ResourceNotFoundException("Department", request.DepartmentId);
        if (!department.Active)
        {
            throw new BusinessRuleException($"Department {department.Code} is inactive");
        }
        if (department.StaffCount <= 0)
        {
            throw new BusinessRuleException($"Department {department.Code} has staff count 0; Dean must set staff count first");
        }

        var monthStart = new DateOnly(request.PlanYear, request.PlanMonth, 1);
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);

        var standards = await dbContext.ConsumableAllocationStandards
            .Include(s => s.Item)
            .Where(s => s.Active
                && s.EffectiveFrom <= monthEnd
                && (s.EffectiveTo == null || s.EffectiveTo >= monthStart))
            .ToListAsync(ct);

        if (standards.Count == 0)
        {
            throw new BusinessRuleException("No active consumable allocation standards are configured for the target month");
        }

        var plan = new MonthlyConsumablePlan
        {
            PlanCode = $"MCP-{request.PlanYear}{request.PlanMonth:D2}-{department.Code}",
            PlanYear = request.PlanYear,
            PlanMonth = request.PlanMonth,
            DepartmentId = department.Id,
            Department = department,
            StaffCountSnapshot = department.StaffCount,
            Status = MonthlyPlanStatus.CALCULATED,
            GeneratedById = actor.Id,
            GeneratedBy = actor
        };

        foreach (var std in standards)
        {
            decimal qty = decimal.Round(department.StaffCount * std.QuantityPerStaff, 4, MidpointRounding.AwayFromZero);
            plan.Items.Add(new MonthlyConsumablePlanItem
            {
                Plan = plan,
                ItemId = std.ItemId,
                Item = std.Item,
                AllocationPerPerson = std.QuantityPerStaff,
                CalculatedQuantity = qty,
                ApprovedQuantity = qty,
                IssuedQuantity = 0m
            });
        }

        dbContext.MonthlyConsumablePlans.Add(plan);
        await notificationService.QueueForRoleAsync(
            Role.FINANCE_OFFICER,
            "Monthly Consumable Plan Calculated",
            $"Plan {plan.PlanCode} for {department.Name} ({department.StaffCount} staff) awaits Finance authorization.",
            NotificationType.CONSUMABLE_PLAN,
            "MonthlyConsumablePlan",
            null,
            ct);

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(actor, "MONTHLY_PLAN_CALCULATED", "MonthlyConsumablePlan", plan.Id,
            new { planCode = plan.PlanCode, staffCount = department.StaffCount }, ct);

        return ToPlanResponse(plan);
    }

    public async Task<MonthlyConsumablePlanResponse> AuthorizePlanAsync(
        long planId,
        AuthorizeMonthlyPlanRequest? request,
        CancellationToken ct = default)
    {
        var finance = await currentUserService.GetCurrentUserAsync(ct);
        if (finance.Role != Role.FINANCE_OFFICER)
        {
            throw new UnauthorizedActionException("Only the Finance Officer may authorize monthly consumable plans");
        }

        var plan = await FindPlanEntityAsync(planId, ct);
        if (plan.Status != MonthlyPlanStatus.CALCULATED)
        {
            throw new BusinessRuleException($"Only CALCULATED monthly plans can be authorized (current: {plan.Status})");
        }

        var adjMap = (request?.Adjustments ?? []).ToDictionary(a => a.ItemId, a => a.ApprovedQuantity);
        foreach (var item in plan.Items)
        {
            if (adjMap.TryGetValue(item.ItemId, out var adjusted))
            {
                item.ApprovedQuantity = adjusted;
            }
            else
            {
                item.ApprovedQuantity ??= item.CalculatedQuantity;
            }
        }

        plan.Status = MonthlyPlanStatus.FINANCE_AUTHORIZED;
        plan.AuthorizedById = finance.Id;
        plan.AuthorizedBy = finance;

        await notificationService.QueueForRoleAsync(
            Role.STORE_OFFICER,
            "Monthly Consumable Plan Authorized",
            $"Plan {plan.PlanCode} is authorized by Finance and ready for distribution order generation.",
            NotificationType.CONSUMABLE_PLAN,
            "MonthlyConsumablePlan",
            plan.Id,
            ct);

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(finance, "MONTHLY_PLAN_AUTHORIZED", "MonthlyConsumablePlan", plan.Id, null, ct);

        return ToPlanResponse(plan);
    }

    public async Task<MonthlyConsumablePlanResponse> GenerateDistributionOrderAsync(
        long planId,
        CancellationToken ct = default)
    {
        var actor = await currentUserService.GetCurrentUserAsync(ct);
        if (actor.Role is not (Role.FINANCE_OFFICER or Role.STORE_OFFICER))
        {
            throw new UnauthorizedActionException("Only Finance Officer or Store Officer may generate distribution orders");
        }

        var plan = await FindPlanEntityAsync(planId, ct);
        if (plan.Status != MonthlyPlanStatus.FINANCE_AUTHORIZED)
        {
            throw new BusinessRuleException(
                $"Distribution order can only be generated from a FINANCE_AUTHORIZED plan (current: {plan.Status})");
        }

        var authorizedBy = plan.AuthorizedBy ?? actor;
        var deptHead = await dbContext.Users
            .FirstOrDefaultAsync(u => u.DepartmentId == plan.DepartmentId && u.Role == Role.DEPARTMENT_HEAD && u.Active, ct);
        var requester = deptHead ?? plan.GeneratedBy;

        var distributionRequisition = new Requisition
        {
            RequisitionNumber = $"DIST-{plan.PlanYear}{plan.PlanMonth:D2}-{plan.Department.Code}",
            RequisitionType = RequisitionType.MATERIAL,
            DepartmentId = plan.DepartmentId,
            Department = plan.Department,
            RequestedById = requester.Id,
            RequestedBy = requester,
            IsConsolidated = true,
            Status = RequisitionStatus.ISSUANCE_AUTHORIZED,
            Purpose = $"Monthly consumable distribution order for {plan.Department.Name} ({plan.PlanYear}-{plan.PlanMonth:D2})",
            SubmittedAt = DateTimeOffset.UtcNow
        };

        foreach (var planItem in plan.Items)
        {
            decimal approvedQty = planItem.ApprovedQuantity ?? planItem.CalculatedQuantity;
            if (approvedQty <= 0m)
            {
                continue;
            }

            distributionRequisition.Items.Add(new RequisitionItem
            {
                Requisition = distributionRequisition,
                ItemId = planItem.ItemId,
                Item = planItem.Item,
                RequestedQuantity = planItem.CalculatedQuantity,
                ApprovedQuantity = approvedQty,
                IssuedQuantity = 0m,
                OutstandingQuantity = approvedQty,
                AvailabilityStatus = AvailabilityStatus.UNCHECKED,
                Remarks = $"Plan {plan.PlanCode}"
            });
        }

        if (distributionRequisition.Items.Count == 0)
        {
            throw new BusinessRuleException("Monthly plan has no positive approved quantities to distribute");
        }

        dbContext.Requisitions.Add(distributionRequisition);
        await dbContext.SaveChangesAsync(ct);

        dbContext.RequisitionApprovals.Add(new RequisitionApproval
        {
            RequisitionId = distributionRequisition.Id,
            Stage = ApprovalStage.FINANCE_AUTHORIZATION,
            Decision = ApprovalDecision.AUTHORIZED,
            ActorId = authorizedBy.Id,
            ActorRole = authorizedBy.Role,
            Comment = $"Authorized via monthly consumable plan {plan.PlanCode}"
        });

        foreach (var planItem in plan.Items)
        {
            planItem.LinkedRequisitionId = distributionRequisition.Id;
            planItem.LinkedRequisition = distributionRequisition;
        }
        plan.Status = MonthlyPlanStatus.DISTRIBUTION_ORDERED;

        await notificationService.QueueForRoleAsync(
            Role.STORE_OFFICER,
            "Monthly Distribution Order Ready",
            $"Distribution requisition {distributionRequisition.RequisitionNumber} is ready for Model 22 issuance.",
            NotificationType.ISSUANCE_AUTHORIZED,
            "Requisition",
            distributionRequisition.Id,
            ct);

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(actor, "MONTHLY_DISTRIBUTION_ORDERED", "MonthlyConsumablePlan", plan.Id,
            new { requisitionNumber = distributionRequisition.RequisitionNumber }, ct);

        return ToPlanResponse(plan);
    }

    public async Task<MonthlyConsumablePlanResponse> SyncFulfillmentAsync(long planId, CancellationToken ct = default)
    {
        var actor = await currentUserService.GetCurrentUserAsync(ct);
        if (actor.Role != Role.STORE_OFFICER)
        {
            throw new UnauthorizedActionException("Only the Store Officer may mark monthly plans fulfilled");
        }

        var plan = await FindPlanEntityAsync(planId, ct);
        if (plan.Status != MonthlyPlanStatus.DISTRIBUTION_ORDERED)
        {
            throw new BusinessRuleException($"Only DISTRIBUTION_ORDERED plans can be fulfilled (current: {plan.Status})");
        }

        var linkedReqId = plan.Items.Select(i => i.LinkedRequisitionId).FirstOrDefault(id => id.HasValue)
            ?? throw new BusinessRuleException("Monthly plan has no linked distribution requisition");

        var linkedReq = await dbContext.Requisitions
            .Include(r => r.Items)
            .FirstOrDefaultAsync(r => r.Id == linkedReqId, ct)
            ?? throw new ResourceNotFoundException("Requisition", linkedReqId);

        foreach (var planItem in plan.Items)
        {
            var reqItem = linkedReq.Items.FirstOrDefault(ri => ri.ItemId == planItem.ItemId);
            if (reqItem is not null)
            {
                planItem.IssuedQuantity = reqItem.IssuedQuantity;
            }
        }

        if (linkedReq.Status != RequisitionStatus.FULFILLED)
        {
            throw new BusinessRuleException(
                $"Linked distribution requisition {linkedReq.RequisitionNumber} is not yet FULFILLED (current: {linkedReq.Status})");
        }

        plan.Status = MonthlyPlanStatus.FULFILLED;
        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(actor, "MONTHLY_PLAN_FULFILLED", "MonthlyConsumablePlan", plan.Id, null, ct);

        return ToPlanResponse(plan);
    }

    public async Task<MonthlyConsumablePlanResponse> GetByIdAsync(long id, CancellationToken ct = default) =>
        ToPlanResponse(await FindPlanEntityAsync(id, ct));

    public async Task<PageResponse<MonthlyConsumablePlanResponse>> SearchPlansAsync(
        int? year,
        int? month,
        long? departmentId,
        MonthlyPlanStatus? status,
        int page,
        int size,
        CancellationToken ct = default)
    {
        var query = dbContext.MonthlyConsumablePlans
            .AsNoTracking()
            .Include(p => p.Department)
            .Include(p => p.GeneratedBy)
            .Include(p => p.AuthorizedBy)
            .Include(p => p.Items).ThenInclude(i => i.Item)
            .AsQueryable();

        if (year.HasValue)
        {
            query = query.Where(p => p.PlanYear == year.Value);
        }
        if (month.HasValue)
        {
            query = query.Where(p => p.PlanMonth == month.Value);
        }
        if (departmentId.HasValue)
        {
            query = query.Where(p => p.DepartmentId == departmentId.Value);
        }
        if (status.HasValue)
        {
            query = query.Where(p => p.Status == status.Value);
        }

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderByDescending(p => p.PlanYear)
            .ThenByDescending(p => p.PlanMonth)
            .Skip(page * size)
            .Take(size)
            .ToListAsync(ct);

        return PageResponse<MonthlyConsumablePlanResponse>.From(
            items.Select(ToPlanResponse).ToList(), page, size, total);
    }

    private async Task<MonthlyConsumablePlan> FindPlanEntityAsync(long id, CancellationToken ct) =>
        await dbContext.MonthlyConsumablePlans
            .Include(p => p.Department)
            .Include(p => p.GeneratedBy)
            .Include(p => p.AuthorizedBy)
            .Include(p => p.Items).ThenInclude(i => i.Item)
            .FirstOrDefaultAsync(p => p.Id == id, ct)
        ?? throw new ResourceNotFoundException("MonthlyConsumablePlan", id);

    private static AllocationStandardResponse ToStandardResponse(ConsumableAllocationStandard s) => new(
        s.Id,
        s.ItemId,
        s.Item.ItemCode,
        s.Item.Name,
        s.Item.UnitOfMeasure,
        s.QuantityPerStaff,
        s.EffectiveFrom,
        s.EffectiveTo,
        s.Active,
        s.ConfiguredById,
        s.ConfiguredBy.Username,
        s.CreatedAt,
        s.UpdatedAt);

    private static MonthlyConsumablePlanResponse ToPlanResponse(MonthlyConsumablePlan p) => new(
        p.Id,
        p.PlanCode,
        p.PlanYear,
        p.PlanMonth,
        p.DepartmentId,
        p.Department.Code,
        p.Department.Name,
        p.StaffCountSnapshot,
        p.Status,
        p.GeneratedById,
        p.GeneratedBy.Username,
        p.AuthorizedById,
        p.AuthorizedBy?.Username,
        p.Items.Select(i => new MonthlyConsumablePlanItemResponse(
            i.Id,
            i.ItemId,
            i.Item.ItemCode,
            i.Item.Name,
            i.Item.UnitOfMeasure,
            i.AllocationPerPerson,
            i.CalculatedQuantity,
            i.ApprovedQuantity,
            i.IssuedQuantity,
            i.LinkedRequisitionId)).ToList(),
        p.CreatedAt,
        p.UpdatedAt);
}
