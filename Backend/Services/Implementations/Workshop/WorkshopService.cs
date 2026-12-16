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

namespace DbptcSpms.Api.Services.Workshop;

public sealed class WorkshopService(
    AppDbContext dbContext,
    CurrentUserService currentUserService,
    AuditLogService auditLogService,
    NotificationService notificationService)
{
    public async Task<WorkshopTransactionResponse> RecordRequestAsync(
        CreateWorkshopRequest request,
        CancellationToken ct = default)
    {
        var actor = await currentUserService.GetCurrentUserAsync(ct);
        if (actor.Role is not (Role.SHOP_ASSISTANT or Role.STREAM))
        {
            throw new UnauthorizedActionException("Only a Shop Assistant / Workshop Custodian may record workshop item requests");
        }
        if (!actor.DepartmentId.HasValue)
        {
            throw new BusinessRuleException("Shop Assistant must be assigned to a department");
        }

        var item = await dbContext.Items.FirstOrDefaultAsync(i => i.Id == request.ItemId && i.Active, ct)
            ?? throw new ResourceNotFoundException("Active Item", request.ItemId);

        Asset? asset = null;
        if (request.AssetId.HasValue)
        {
            asset = await dbContext.Assets.FirstOrDefaultAsync(a => a.Id == request.AssetId.Value, ct)
                ?? throw new ResourceNotFoundException("Asset", request.AssetId.Value);
            if (asset.CurrentDepartmentId != actor.DepartmentId)
            {
                throw new UnauthorizedActionException("Asset does not belong to the Shop Assistant's department");
            }
        }

        var now = DateTimeOffset.UtcNow;
        var tx = new WorkshopTransaction
        {
            TransactionNumber = $"WS-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
            DepartmentId = actor.DepartmentId.Value,
            Department = actor.Department!,
            StreamId = actor.StreamId,
            Stream = actor.Stream,
            ShopAssistantId = actor.Id,
            ShopAssistant = actor,
            BorrowerType = request.BorrowerType,
            BorrowerName = request.BorrowerName.Trim(),
            BorrowerIdNumber = request.BorrowerIdNumber?.Trim(),
            ItemId = item.Id,
            Item = item,
            AssetId = asset?.Id,
            Asset = asset,
            QuantityRequested = request.QuantityRequested,
            QuantityIssued = request.IssueImmediately ? request.QuantityRequested : 0m,
            QuantityReturned = 0m,
            Status = request.IssueImmediately ? WorkshopTransactionStatus.ISSUED : WorkshopTransactionStatus.REQUESTED,
            IssuedAt = request.IssueImmediately ? now : null,
            ExpectedReturnDate = request.ExpectedReturnDate,
            Remarks = request.Remarks?.Trim()
        };

        dbContext.WorkshopTransactions.Add(tx);
        await dbContext.SaveChangesAsync(ct);

        await auditLogService.RecordAsync(actor,
            request.IssueImmediately ? "WORKSHOP_ITEM_ISSUED" : "WORKSHOP_REQUEST_RECORDED",
            "WorkshopTransaction", tx.Id,
            new { tx.TransactionNumber, borrower = tx.BorrowerName, qty = tx.QuantityRequested }, ct);

        return ExpansionMapper.ToWorkshopResponse(tx);
    }

    public async Task<WorkshopTransactionResponse> IssueAsync(
        long id,
        WorkshopIssueRequest request,
        CancellationToken ct = default)
    {
        var actor = await currentUserService.GetCurrentUserAsync(ct);
        if (actor.Role is not (Role.SHOP_ASSISTANT or Role.STREAM))
        {
            throw new UnauthorizedActionException("Only a Shop Assistant may issue workshop items");
        }

        var tx = await FindEntityAsync(id, ct);
        if (tx.DepartmentId != actor.DepartmentId)
        {
            throw new UnauthorizedActionException("You may only manage transactions within your department");
        }
        if (tx.Status != WorkshopTransactionStatus.REQUESTED)
        {
            throw new BusinessRuleException($"Only REQUESTED workshop transactions can be issued (current: {tx.Status})");
        }

        decimal qtyIssued = request.QuantityIssued ?? tx.QuantityRequested;
        if (qtyIssued > tx.QuantityRequested)
        {
            throw new BusinessRuleException($"Issued quantity ({qtyIssued}) cannot exceed requested quantity ({tx.QuantityRequested})");
        }

        tx.QuantityIssued = qtyIssued;
        tx.Status = WorkshopTransactionStatus.ISSUED;
        tx.IssuedAt = DateTimeOffset.UtcNow;
        if (request.ExpectedReturnDate.HasValue)
        {
            tx.ExpectedReturnDate = request.ExpectedReturnDate.Value;
        }
        if (!string.IsNullOrWhiteSpace(request.Remarks))
        {
            tx.Remarks = request.Remarks.Trim();
        }

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(actor, "WORKSHOP_ITEM_ISSUED", "WorkshopTransaction", tx.Id,
            new { qtyIssued }, ct);

        return ExpansionMapper.ToWorkshopResponse(tx);
    }

    public async Task<WorkshopTransactionResponse> RecordReturnAsync(
        long id,
        WorkshopReturnRequest request,
        CancellationToken ct = default)
    {
        var actor = await currentUserService.GetCurrentUserAsync(ct);
        if (actor.Role is not (Role.SHOP_ASSISTANT or Role.STREAM))
        {
            throw new UnauthorizedActionException("Only a Shop Assistant may record workshop returns");
        }

        var tx = await FindEntityAsync(id, ct);
        if (tx.DepartmentId != actor.DepartmentId)
        {
            throw new UnauthorizedActionException("You may only manage transactions within your department");
        }
        if (tx.Status is not (WorkshopTransactionStatus.ISSUED or WorkshopTransactionStatus.PARTIALLY_RETURNED))
        {
            throw new BusinessRuleException($"Cannot record return in status {tx.Status}");
        }

        decimal newReturned = tx.QuantityReturned + request.QuantityReturned;
        if (newReturned > tx.QuantityIssued)
        {
            throw new BusinessRuleException(
                $"Total returned quantity ({newReturned}) cannot exceed issued quantity ({tx.QuantityIssued})");
        }

        tx.QuantityReturned = newReturned;
        tx.ReturnedAt = DateTimeOffset.UtcNow;
        if (request.DamageOrLossReported)
        {
            if (string.IsNullOrWhiteSpace(request.DamageOrLossNotes))
            {
                throw new BusinessRuleException("Damage or loss notes are required when reporting damage/loss");
            }
            tx.DamageOrLossReported = true;
            tx.DamageOrLossNotes = request.DamageOrLossNotes.Trim();
            tx.Status = WorkshopTransactionStatus.DAMAGED_OR_LOST;
            await NotifyDamageOrLossAsync(tx, actor, ct);
        }
        else
        {
            tx.Status = tx.QuantityReturned >= tx.QuantityIssued
                ? WorkshopTransactionStatus.RETURNED
                : WorkshopTransactionStatus.PARTIALLY_RETURNED;
        }

        if (!string.IsNullOrWhiteSpace(request.Remarks))
        {
            tx.Remarks = request.Remarks.Trim();
        }

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(actor, "WORKSHOP_ITEM_RETURNED", "WorkshopTransaction", tx.Id,
            new { returned = request.QuantityReturned, status = tx.Status.ToString() }, ct);

        return ExpansionMapper.ToWorkshopResponse(tx);
    }

    public async Task<WorkshopTransactionResponse> ReportDamageOrLossAsync(
        long id,
        WorkshopDamageReportRequest request,
        CancellationToken ct = default)
    {
        var actor = await currentUserService.GetCurrentUserAsync(ct);
        if (actor.Role is not (Role.SHOP_ASSISTANT or Role.STREAM))
        {
            throw new UnauthorizedActionException("Only a Shop Assistant may report damaged or lost shop items");
        }

        var tx = await FindEntityAsync(id, ct);
        if (tx.DepartmentId != actor.DepartmentId)
        {
            throw new UnauthorizedActionException("You may only report incidents for transactions in your department");
        }
        if (tx.Status == WorkshopTransactionStatus.REQUESTED)
        {
            throw new BusinessRuleException("Cannot report damage or loss on an unissued request");
        }

        tx.DamageOrLossReported = true;
        tx.DamageOrLossNotes = request.DamageOrLossNotes.Trim();
        tx.Status = WorkshopTransactionStatus.DAMAGED_OR_LOST;

        await NotifyDamageOrLossAsync(tx, actor, ct);
        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(actor, "WORKSHOP_DAMAGE_OR_LOSS_REPORTED", "WorkshopTransaction", tx.Id,
            new { notes = tx.DamageOrLossNotes }, ct);

        return ExpansionMapper.ToWorkshopResponse(tx);
    }

    public async Task<ShopUserCardResponse> GetMyShopUserCardAsync(CancellationToken ct = default)
    {
        var actor = await currentUserService.GetCurrentUserAsync(ct);
        var assets = await dbContext.Assets
            .AsNoTracking()
            .Include(a => a.Item)
            .Include(a => a.Shelf)
            .Include(a => a.CurrentHolder)
            .Include(a => a.CurrentDepartment)
            .Include(a => a.CurrentStream)
            .Where(a => a.CurrentHolderId == actor.Id
                || (actor.StreamId.HasValue && a.CurrentStreamId == actor.StreamId.Value))
            .OrderBy(a => a.AssetTag)
            .ToListAsync(ct);

        var activeLoans = await dbContext.WorkshopTransactions
            .AsNoTracking()
            .Include(w => w.Department)
            .Include(w => w.Stream)
            .Include(w => w.ShopAssistant)
            .Include(w => w.Item)
            .Include(w => w.Asset)
            .Where(w => w.ShopAssistantId == actor.Id
                && (w.Status == WorkshopTransactionStatus.ISSUED || w.Status == WorkshopTransactionStatus.PARTIALLY_RETURNED))
            .OrderByDescending(w => w.IssuedAt)
            .ToListAsync(ct);

        return new ShopUserCardResponse(
            actor.Id,
            actor.Username,
            actor.FullName,
            actor.DepartmentId,
            actor.Department?.Code,
            actor.StreamId,
            actor.Stream?.Code,
            assets.Select(AssetMapper.ToAssetResponse).ToList(),
            activeLoans.Select(ExpansionMapper.ToWorkshopResponse).ToList());
    }

    public async Task<ShopReportResponse> GetShopReportAsync(long? departmentId, CancellationToken ct = default)
    {
        long targetDeptId;
        if (currentUserService.UserRole is Role.SHOP_ASSISTANT or Role.STREAM or Role.DEPARTMENT_HEAD)
        {
            targetDeptId = currentUserService.DepartmentId
                ?? throw new UnauthorizedActionException("User is not assigned to a department");
            if (departmentId.HasValue && departmentId.Value != targetDeptId)
            {
                throw new UnauthorizedActionException("You may only view your own department's shop report");
            }
        }
        else
        {
            targetDeptId = departmentId ?? throw new BusinessRuleException("Department ID is required");
        }

        var dept = await dbContext.Departments.AsNoTracking().FirstOrDefaultAsync(d => d.Id == targetDeptId, ct)
            ?? throw new ResourceNotFoundException("Department", targetDeptId);

        var txs = await dbContext.WorkshopTransactions
            .AsNoTracking()
            .Include(w => w.Department)
            .Include(w => w.Stream)
            .Include(w => w.ShopAssistant)
            .Include(w => w.Item)
            .Include(w => w.Asset)
            .Where(w => w.DepartmentId == targetDeptId)
            .OrderByDescending(w => w.CreatedAt)
            .ToListAsync(ct);

        return new ShopReportResponse(
            dept.Id,
            dept.Code,
            txs.Count,
            txs.Count(t => t.Status is WorkshopTransactionStatus.ISSUED or WorkshopTransactionStatus.PARTIALLY_RETURNED),
            txs.Count(t => t.Status == WorkshopTransactionStatus.RETURNED),
            txs.Count(t => t.Status == WorkshopTransactionStatus.DAMAGED_OR_LOST),
            txs.Sum(t => t.QuantityIssued),
            txs.Sum(t => t.QuantityReturned),
            txs.Take(25).Select(ExpansionMapper.ToWorkshopResponse).ToList());
    }

    public async Task<PageResponse<WorkshopTransactionResponse>> SearchAsync(
        WorkshopTransactionStatus? status,
        string? search,
        int page,
        int size,
        CancellationToken ct = default)
    {
        var query = dbContext.WorkshopTransactions
            .AsNoTracking()
            .Include(w => w.Department)
            .Include(w => w.Stream)
            .Include(w => w.ShopAssistant)
            .Include(w => w.Item)
            .Include(w => w.Asset)
            .AsQueryable();

        if (currentUserService.UserRole is Role.SHOP_ASSISTANT or Role.STREAM or Role.DEPARTMENT_HEAD)
        {
            var deptId = currentUserService.DepartmentId
                ?? throw new UnauthorizedActionException("User is not assigned to a department");
            query = query.Where(w => w.DepartmentId == deptId);
        }

        if (status.HasValue)
        {
            query = query.Where(w => w.Status == status.Value);
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(w =>
                w.TransactionNumber.ToLower().Contains(term)
                || w.BorrowerName.ToLower().Contains(term)
                || w.Item.Name.ToLower().Contains(term));
        }

        var total = await query.LongCountAsync(ct);
        var items = await query.OrderByDescending(w => w.CreatedAt).Skip(page * size).Take(size).ToListAsync(ct);
        return PageResponse<WorkshopTransactionResponse>.From(
            items.Select(ExpansionMapper.ToWorkshopResponse).ToList(), page, size, total);
    }

    public async Task<WorkshopTransactionResponse> GetByIdAsync(long id, CancellationToken ct = default)
    {
        var tx = await FindEntityAsync(id, ct);
        if (currentUserService.UserRole is Role.SHOP_ASSISTANT or Role.STREAM or Role.DEPARTMENT_HEAD
            && tx.DepartmentId != currentUserService.DepartmentId)
        {
            throw new UnauthorizedActionException("You may only view workshop transactions in your department");
        }
        return ExpansionMapper.ToWorkshopResponse(tx);
    }

    private async Task NotifyDamageOrLossAsync(WorkshopTransaction tx, User actor, CancellationToken ct)
    {
        var deptHeads = await dbContext.Users
            .Where(u => u.Role == Role.DEPARTMENT_HEAD && u.DepartmentId == tx.DepartmentId && u.Active)
            .Select(u => u.Id)
            .ToListAsync(ct);
        foreach (var headId in deptHeads)
        {
            notificationService.QueueForUser(
                headId,
                "Workshop Damage / Loss Reported",
                $"Shop transaction {tx.TransactionNumber} reported damage/loss by {actor.FullName}: {tx.DamageOrLossNotes}",
                NotificationType.WORKSHOP_ALERT,
                "WorkshopTransaction",
                tx.Id);
        }

        await notificationService.QueueForRoleAsync(
            Role.STORE_OFFICER,
            "Workshop Damage / Loss Reported",
            $"Shop transaction {tx.TransactionNumber} reported damage/loss: {tx.DamageOrLossNotes}",
            NotificationType.WORKSHOP_ALERT,
            "WorkshopTransaction",
            tx.Id,
            ct);
    }

    private async Task<WorkshopTransaction> FindEntityAsync(long id, CancellationToken ct) =>
        await dbContext.WorkshopTransactions
            .Include(w => w.Department)
            .Include(w => w.Stream)
            .Include(w => w.ShopAssistant)
            .Include(w => w.Item)
            .Include(w => w.Asset)
            .FirstOrDefaultAsync(w => w.Id == id, ct)
        ?? throw new ResourceNotFoundException("WorkshopTransaction", id);
}
