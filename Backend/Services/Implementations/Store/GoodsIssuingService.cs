using System.Data;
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
using Microsoft.EntityFrameworkCore.Storage;

namespace DbptcSpms.Api.Services.Store;

public sealed class GoodsIssuingService(
    AppDbContext dbContext,
    ShelfService shelfService,
    StockLedgerService stockLedgerService,
    CurrentUserService currentUserService,
    AuditLogService auditLogService,
    NotificationService notificationService)
{
    public async Task<GoodsIssuingVoucherResponse> PostModel22Async(
        CreateGoodsIssuingRequest request,
        CancellationToken ct = default)
    {
        var actor = await currentUserService.GetCurrentUserAsync(ct);
        if (actor.Role != Role.STORE_OFFICER)
        {
            throw new UnauthorizedActionException("Only the Store Officer may post Model 22 issuing vouchers");
        }

        var voucherNumber = string.IsNullOrWhiteSpace(request.VoucherNumber)
            ? $"M22-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}"
            : request.VoucherNumber.Trim().ToUpperInvariant();

        if (await dbContext.GoodsIssuingVouchers.AnyAsync(v => v.VoucherNumber.ToUpper() == voucherNumber.ToUpper(), ct))
        {
            throw new ConflictException($"Model 22 voucher number already exists: {voucherNumber}");
        }

        IDbContextTransaction? tx = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct)
            : null;

        try
        {
            var requisition = await dbContext.Requisitions
                .Include(r => r.Department)
                .Include(r => r.RequestedBy)
                .Include(r => r.Items).ThenInclude(ri => ri.Item)
                .FirstOrDefaultAsync(r => r.Id == request.RequisitionId, ct)
                ?? throw new ResourceNotFoundException("Requisition", request.RequisitionId);

            if (requisition.Status is not (RequisitionStatus.ISSUANCE_AUTHORIZED or RequisitionStatus.PARTIALLY_ISSUED))
            {
                throw new BusinessRuleException(
                    $"Requisition {requisition.RequisitionNumber} is not authorized for issuance (status: {requisition.Status}).");
            }

            var authApproval = await dbContext.RequisitionApprovals
                .Include(a => a.Actor)
                .Where(a => a.RequisitionId == requisition.Id
                    && a.Stage == ApprovalStage.FINANCE_AUTHORIZATION
                    && a.Decision == ApprovalDecision.AUTHORIZED)
                .OrderByDescending(a => a.DecidedAt)
                .FirstOrDefaultAsync(ct)
                ?? throw new BusinessRuleException(
                    $"Requisition {requisition.RequisitionNumber} lacks recorded Finance Officer authorization.");

            var issuedToUser = request.IssuedToUserId.HasValue
                ? await dbContext.Users.FirstOrDefaultAsync(u => u.Id == request.IssuedToUserId.Value, ct)
                    ?? throw new ResourceNotFoundException("User", request.IssuedToUserId.Value)
                : requisition.RequestedBy;

            var issueDate = request.IssueDate ?? DateOnly.FromDateTime(DateTime.UtcNow);
            var voucher = new GoodsIssuingVoucher
            {
                VoucherNumber = voucherNumber,
                RequisitionId = requisition.Id,
                Requisition = requisition,
                IssuedToUserId = issuedToUser.Id,
                IssuedToUser = issuedToUser,
                DepartmentId = requisition.DepartmentId,
                Department = requisition.Department,
                IssuedById = actor.Id,
                IssuedBy = actor,
                AuthorizedById = authApproval.ActorId,
                AuthorizedBy = authApproval.Actor,
                IssueDate = issueDate,
                Status = VoucherStatus.POSTED,
                Remarks = request.Remarks?.Trim()
            };

            dbContext.GoodsIssuingVouchers.Add(voucher);
            await dbContext.SaveChangesAsync(ct);

            foreach (var line in request.Items)
            {
                var reqItem = requisition.Items.FirstOrDefault(ri => ri.Id == line.RequisitionItemId)
                    ?? throw new BusinessRuleException(
                        $"Requisition item {line.RequisitionItemId} does not belong to requisition {requisition.RequisitionNumber}");

                if (line.QuantityIssued > reqItem.OutstandingQuantity)
                {
                    throw new BusinessRuleException(
                        $"Issued quantity ({line.QuantityIssued}) exceeds outstanding quantity ({reqItem.OutstandingQuantity}) for item {reqItem.Item.ItemCode}");
                }

                var shelf = await shelfService.FindEntityAsync(line.ShelfId, ct);
                var (unitCost, totalCost) = await stockLedgerService.PostIssueAsync(
                    reqItem.Item,
                    shelf,
                    line.QuantityIssued,
                    issueDate,
                    LedgerReferenceType.MODEL_22_ISSUE,
                    voucher.Id,
                    voucher.VoucherNumber,
                    actor,
                    line.Remarks ?? voucher.Remarks,
                    ct);

                reqItem.IssuedQuantity += line.QuantityIssued;
                reqItem.OutstandingQuantity -= line.QuantityIssued;

                voucher.Items.Add(new GoodsIssuingItem
                {
                    VoucherId = voucher.Id,
                    Voucher = voucher,
                    RequisitionItemId = reqItem.Id,
                    RequisitionItem = reqItem,
                    ItemId = reqItem.ItemId,
                    Item = reqItem.Item,
                    ShelfId = shelf.Id,
                    Shelf = shelf,
                    QuantityIssued = line.QuantityIssued,
                    UnitCost = unitCost,
                    TotalCost = totalCost,
                    Remarks = line.Remarks?.Trim()
                });
            }

            bool hasRemaining = requisition.Items.Any(ri => ri.OutstandingQuantity > 0m);
            voucher.IsPartial = hasRemaining;
            requisition.Status = hasRemaining ? RequisitionStatus.PARTIALLY_ISSUED : RequisitionStatus.FULFILLED;

            notificationService.QueueForUser(
                issuedToUser.Id,
                hasRemaining ? "Partial Goods Issued (Model 22)" : "Goods Issued (Model 22)",
                $"Model 22 voucher {voucher.VoucherNumber} was posted for requisition {requisition.RequisitionNumber}.",
                NotificationType.GOODS_ISSUED,
                "GoodsIssuingVoucher",
                voucher.Id);

            await dbContext.SaveChangesAsync(ct);
            await auditLogService.RecordAsync(actor, "MODEL_22_POSTED", "GoodsIssuingVoucher", voucher.Id,
                new
                {
                    voucherNumber = voucher.VoucherNumber,
                    requisitionId = requisition.Id,
                    isPartial = voucher.IsPartial
                }, ct);

            if (tx is not null)
            {
                await tx.CommitAsync(ct);
            }

            return StoreMapper.ToIssuingVoucherResponse(voucher);
        }
        catch
        {
            if (tx is not null)
            {
                await tx.RollbackAsync(ct);
            }
            throw;
        }
    }

    public async Task<GoodsIssuingVoucherResponse> GetByIdAsync(long id, CancellationToken ct = default)
    {
        var voucher = await dbContext.GoodsIssuingVouchers
            .AsNoTracking()
            .Include(v => v.Requisition)
            .Include(v => v.IssuedToUser)
            .Include(v => v.Department)
            .Include(v => v.IssuedBy)
            .Include(v => v.AuthorizedBy)
            .Include(v => v.Items).ThenInclude(i => i.Item)
            .Include(v => v.Items).ThenInclude(i => i.Shelf)
            .FirstOrDefaultAsync(v => v.Id == id, ct)
            ?? throw new ResourceNotFoundException("GoodsIssuingVoucher", id);

        EnforceReadAccess(voucher);
        return StoreMapper.ToIssuingVoucherResponse(voucher);
    }

    public async Task<PageResponse<GoodsIssuingVoucherResponse>> SearchAsync(
        long? requisitionId,
        string? search,
        DateOnly? fromDate,
        DateOnly? toDate,
        int page,
        int size,
        CancellationToken ct = default)
    {
        var query = dbContext.GoodsIssuingVouchers
            .AsNoTracking()
            .Include(v => v.Requisition)
            .Include(v => v.IssuedToUser)
            .Include(v => v.Department)
            .Include(v => v.IssuedBy)
            .Include(v => v.AuthorizedBy)
            .Include(v => v.Items).ThenInclude(i => i.Item)
            .Include(v => v.Items).ThenInclude(i => i.Shelf)
            .AsQueryable();

        if (currentUserService.UserRole == Role.DEPARTMENT_HEAD)
        {
            var deptId = currentUserService.DepartmentId
                ?? throw new UnauthorizedActionException("Department Head is not assigned to a department");
            query = query.Where(v => v.DepartmentId == deptId);
        }
        else if (currentUserService.UserRole is Role.STREAM or Role.SHOP_ASSISTANT)
        {
            var userId = currentUserService.UserId;
            query = query.Where(v => v.IssuedToUserId == userId || v.Requisition.RequestedById == userId);
        }

        if (requisitionId.HasValue)
        {
            query = query.Where(v => v.RequisitionId == requisitionId.Value);
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(v =>
                v.VoucherNumber.ToLower().Contains(term)
                || v.Requisition.RequisitionNumber.ToLower().Contains(term));
        }
        if (fromDate.HasValue)
        {
            query = query.Where(v => v.IssueDate >= fromDate.Value);
        }
        if (toDate.HasValue)
        {
            query = query.Where(v => v.IssueDate <= toDate.Value);
        }

        var total = await query.LongCountAsync(ct);
        var vouchers = await query
            .OrderByDescending(v => v.IssueDate)
            .ThenByDescending(v => v.Id)
            .Skip(page * size)
            .Take(size)
            .ToListAsync(ct);

        return PageResponse<GoodsIssuingVoucherResponse>.From(
            vouchers.Select(StoreMapper.ToIssuingVoucherResponse).ToList(),
            page,
            size,
            total);
    }

    private void EnforceReadAccess(GoodsIssuingVoucher voucher)
    {
        switch (currentUserService.UserRole)
        {
            case Role.DEAN:
            case Role.FINANCE_OFFICER:
            case Role.STORE_OFFICER:
                return;
            case Role.DEPARTMENT_HEAD:
                if (currentUserService.DepartmentId != voucher.DepartmentId)
                {
                    throw new UnauthorizedActionException("Department Head may only view issuing vouchers for their department");
                }
                return;
            case Role.STREAM:
            case Role.SHOP_ASSISTANT:
                if (voucher.IssuedToUserId != currentUserService.UserId && voucher.Requisition.RequestedById != currentUserService.UserId)
                {
                    throw new UnauthorizedActionException("Shop/Stream users may only view their own issued items");
                }
                return;
        }
    }
}
