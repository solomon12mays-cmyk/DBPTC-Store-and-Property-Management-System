using DbptcSpms.Api.Data;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Exceptions;
using DbptcSpms.Api.Mappers;
using DbptcSpms.Api.Security;
using Microsoft.EntityFrameworkCore;

namespace DbptcSpms.Api.Services.Reporting;

public sealed class ReportService(AppDbContext dbContext, CurrentUserService currentUserService)
{
    public async Task<DashboardSummaryResponse> GetDashboardAsync(CancellationToken ct = default)
    {
        var activeShelves = await dbContext.Shelves.CountAsync(s => s.Status == ShelfStatus.ACTIVE, ct);
        var pendingShelves = await dbContext.Shelves.CountAsync(s => s.Status == ShelfStatus.PENDING_APPROVAL, ct);
        var activeItems = await dbContext.Items.CountAsync(i => i.Active, ct);

        var stockByItem = await dbContext.InventoryStocks
            .AsNoTracking()
            .Select(s => new { s.ItemId, s.QuantityOnHand, s.Item.ReorderLevel })
            .ToListAsync(ct);

        int lowStockCount = stockByItem
            .GroupBy(x => x.ItemId)
            .Count(g => g.Sum(x => x.QuantityOnHand) <= g.First().ReorderLevel);

        var pendingReqs = await dbContext.Requisitions.CountAsync(r =>
            r.Status == RequisitionStatus.SUBMITTED
            || r.Status == RequisitionStatus.DEPT_HEAD_REVIEWED
            || r.Status == RequisitionStatus.DEAN_APPROVED
            || r.Status == RequisitionStatus.FINANCE_VERIFIED, ct);

        var authorizedReqs = await dbContext.Requisitions.CountAsync(r =>
            r.Status == RequisitionStatus.ISSUANCE_AUTHORIZED
            || r.Status == RequisitionStatus.PARTIALLY_ISSUED, ct);

        var totalAssets = await dbContext.Assets.CountAsync(ct);
        var assetsInMaintenance = await dbContext.Assets.CountAsync(a => a.Status == AssetStatus.IN_MAINTENANCE, ct);
        var openConditionReports = await dbContext.PropertyConditionReports
            .CountAsync(r => r.Status == ConditionReportStatus.OPEN, ct);
        var unreadNotifications = await dbContext.Notifications
            .LongCountAsync(n => n.RecipientId == currentUserService.UserId && !n.IsRead, ct);

        return new DashboardSummaryResponse(
            activeShelves,
            pendingShelves,
            activeItems,
            lowStockCount,
            pendingReqs,
            authorizedReqs,
            totalAssets,
            assetsInMaintenance,
            openConditionReports,
            unreadNotifications);
    }

    public async Task<StoreInventoryReportResponse> GetStoreInventoryReportAsync(
        bool? lowStockOnly,
        CancellationToken ct = default)
    {
        var items = await dbContext.Items
            .AsNoTracking()
            .Where(i => i.Active)
            .OrderBy(i => i.Name)
            .ToListAsync(ct);

        var stocks = await dbContext.InventoryStocks
            .AsNoTracking()
            .Select(s => new { s.ItemId, s.QuantityOnHand })
            .ToListAsync(ct);

        var stockTotals = stocks
            .GroupBy(s => s.ItemId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.QuantityOnHand));

        var latestCardValues = (await dbContext.StockRecordCardEntries
            .AsNoTracking()
            .OrderByDescending(e => e.Id)
            .Select(e => new { e.ItemId, e.BalanceValue })
            .ToListAsync(ct))
            .GroupBy(e => e.ItemId)
            .ToDictionary(g => g.Key, g => g.First().BalanceValue);

        var reportItems = new List<StoreInventoryReportItem>();
        foreach (var item in items)
        {
            var qty = stockTotals.GetValueOrDefault(item.Id, 0m);
            bool lowStock = qty <= item.ReorderLevel;
            if (lowStockOnly == true && !lowStock)
            {
                continue;
            }
            var valuation = latestCardValues.GetValueOrDefault(item.Id, 0m);
            reportItems.Add(new StoreInventoryReportItem(
                item.Id,
                item.ItemCode,
                item.Name,
                item.ItemType,
                item.UnitOfMeasure,
                qty,
                item.ReorderLevel,
                lowStock,
                valuation));
        }

        return new StoreInventoryReportResponse(
            reportItems.Count,
            reportItems.Count(i => i.LowStock),
            reportItems.Sum(i => i.ValuationAmount),
            reportItems);
    }

    public async Task<FinancialReportResponse> GetFinancialReportAsync(
        DateOnly? fromDate,
        DateOnly? toDate,
        int? fiscalYear,
        CancellationToken ct = default)
    {
        var targetYear = fiscalYear ?? DateTime.UtcNow.Year;

        var receivingQuery = dbContext.GoodsReceivingVouchers
            .AsNoTracking()
            .Where(v => v.Status == VoucherStatus.POSTED);
        if (fromDate.HasValue)
        {
            receivingQuery = receivingQuery.Where(v => v.ReceivedDate >= fromDate.Value);
        }
        if (toDate.HasValue)
        {
            receivingQuery = receivingQuery.Where(v => v.ReceivedDate <= toDate.Value);
        }

        var receivingRows = await receivingQuery.Select(v => v.TotalAmount).ToListAsync(ct);

        var purchaseQuery = dbContext.PurchaseRequisitions
            .AsNoTracking()
            .Where(p => p.Status != PurchaseRequisitionStatus.CANCELLED && p.Status != PurchaseRequisitionStatus.DEAN_REJECTED);
        var purchaseRows = await purchaseQuery.Select(p => p.EstimatedTotal).ToListAsync(ct);

        var compRows = await dbContext.CompensationRecords
            .AsNoTracking()
            .Select(c => new { c.AssessedAmount, c.PaidAmount, c.Status })
            .ToListAsync(ct);

        var depreciationTotal = await dbContext.DepreciationRecords
            .AsNoTracking()
            .Where(d => d.FiscalYear == targetYear)
            .SumAsync(d => d.DepreciationAmount, ct);

        return new FinancialReportResponse(
            fromDate,
            toDate,
            targetYear,
            receivingRows.Count,
            receivingRows.Sum(),
            purchaseRows.Count,
            purchaseRows.Sum(),
            compRows.Where(c => c.Status != CompensationStatus.WAIVED).Sum(c => c.AssessedAmount),
            compRows.Sum(c => c.PaidAmount),
            depreciationTotal);
    }

    public async Task<DepartmentPropertyReportResponse> GetDepartmentPropertyReportAsync(
        long? departmentId,
        CancellationToken ct = default)
    {
        long targetDeptId;
        if (currentUserService.UserRole == Role.DEPARTMENT_HEAD)
        {
            targetDeptId = currentUserService.DepartmentId
                ?? throw new UnauthorizedActionException("Department Head is not assigned to a department");
            if (departmentId.HasValue && departmentId.Value != targetDeptId)
            {
                throw new UnauthorizedActionException("Department Head may only view property reports for their department");
            }
        }
        else
        {
            targetDeptId = departmentId
                ?? throw new BusinessRuleException("Department ID is required");
        }

        var department = await dbContext.Departments.AsNoTracking().FirstOrDefaultAsync(d => d.Id == targetDeptId, ct)
            ?? throw new ResourceNotFoundException("Department", targetDeptId);

        var assets = await dbContext.Assets
            .AsNoTracking()
            .Include(a => a.Item)
            .Include(a => a.Shelf)
            .Include(a => a.CurrentHolder)
            .Include(a => a.CurrentDepartment)
            .Include(a => a.CurrentStream)
            .Where(a => a.CurrentDepartmentId == targetDeptId)
            .OrderBy(a => a.AssetTag)
            .ToListAsync(ct);

        var assetIds = assets.Select(a => a.Id).ToList();
        int openReports = assetIds.Count == 0
            ? 0
            : await dbContext.PropertyConditionReports
                .CountAsync(r => assetIds.Contains(r.AssetId) && r.Status == ConditionReportStatus.OPEN, ct);

        var totalReqs = await dbContext.Requisitions.CountAsync(r => r.DepartmentId == targetDeptId, ct);
        var fulfilledReqs = await dbContext.Requisitions.CountAsync(
            r => r.DepartmentId == targetDeptId && r.Status == RequisitionStatus.FULFILLED, ct);

        int damagedCount = assets.Count(a =>
            a.Condition is AssetCondition.DAMAGED or AssetCondition.UNSERVICEABLE or AssetCondition.LOST);

        return new DepartmentPropertyReportResponse(
            department.Id,
            department.Code,
            department.Name,
            department.StaffCount,
            assets.Count,
            damagedCount,
            openReports,
            totalReqs,
            fulfilledReqs,
            assets.Select(AssetMapper.ToAssetResponse).ToList());
    }

    public async Task<DisposalReportResponse> GetDisposalReportAsync(CancellationToken ct = default)
    {
        var requests = await dbContext.DisposalRequests
            .AsNoTracking()
            .Include(d => d.Asset).ThenInclude(a => a.Item)
            .Include(d => d.RequestedBy)
            .Include(d => d.RecommendedBy)
            .Include(d => d.DecidedBy)
            .OrderByDescending(d => d.CreatedAt)
            .ToListAsync(ct);

        return new DisposalReportResponse(
            requests.Count,
            requests.Count(r => r.Status is DisposalStatus.REQUESTED or DisposalStatus.EVALUATED),
            requests.Count(r => r.Status == DisposalStatus.DEAN_APPROVED),
            requests.Count(r => r.Status == DisposalStatus.DEAN_REJECTED),
            requests.Count(r => r.Status == DisposalStatus.EXECUTED),
            requests.Select(ExpansionMapper.ToDisposalResponse).ToList());
    }

    public async Task<MonthlyConsumptionReportResponse> GetMonthlyConsumptionReportAsync(
        int year,
        int month,
        CancellationToken ct = default)
    {
        var monthStart = new DateOnly(year, month, 1);
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);

        var plans = await dbContext.MonthlyConsumablePlans
            .AsNoTracking()
            .Include(p => p.Items).ThenInclude(i => i.Item)
            .Where(p => p.PlanYear == year && p.PlanMonth == month)
            .ToListAsync(ct);

        var issuedLines = await dbContext.GoodsIssuingItems
            .AsNoTracking()
            .Include(i => i.Voucher)
            .Include(i => i.Item)
            .Where(i => i.Voucher.Status == VoucherStatus.POSTED
                && i.Voucher.IssueDate >= monthStart
                && i.Voucher.IssueDate <= monthEnd
                && i.Item.ItemType == ItemType.CONSUMABLE)
            .ToListAsync(ct);

        var stockTotals = (await dbContext.InventoryStocks
            .AsNoTracking()
            .Select(s => new { s.ItemId, s.QuantityOnHand })
            .ToListAsync(ct))
            .GroupBy(s => s.ItemId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.QuantityOnHand));

        var plannedByItem = plans
            .SelectMany(p => p.Items)
            .GroupBy(i => i.ItemId)
            .ToDictionary(g => g.Key, g => (Item: g.First().Item, Qty: g.Sum(x => x.ApprovedQuantity ?? x.CalculatedQuantity)));

        var issuedByItem = issuedLines
            .GroupBy(i => i.ItemId)
            .ToDictionary(g => g.Key, g => (Item: g.First().Item, Qty: g.Sum(x => x.QuantityIssued)));

        var allItemIds = plannedByItem.Keys.Union(issuedByItem.Keys).ToList();
        var summaries = new List<MonthlyConsumptionItemSummary>();
        foreach (var itemId in allItemIds)
        {
            var item = plannedByItem.TryGetValue(itemId, out var pEntry)
                ? pEntry.Item
                : issuedByItem[itemId].Item;
            decimal planned = plannedByItem.TryGetValue(itemId, out var p) ? p.Qty : 0m;
            decimal issued = issuedByItem.TryGetValue(itemId, out var iss) ? iss.Qty : 0m;
            decimal onHand = stockTotals.GetValueOrDefault(itemId, 0m);

            summaries.Add(new MonthlyConsumptionItemSummary(
                item.Id,
                item.ItemCode,
                item.Name,
                item.UnitOfMeasure,
                planned,
                issued,
                onHand));
        }

        summaries = summaries.OrderBy(s => s.ItemName).ToList();

        return new MonthlyConsumptionReportResponse(
            year,
            month,
            plans.Count,
            summaries.Sum(s => s.PlannedQuantity),
            summaries.Sum(s => s.IssuedQuantity),
            summaries);
    }
}
