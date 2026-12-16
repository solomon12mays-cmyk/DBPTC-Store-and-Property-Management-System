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

public sealed class GoodsReceivingService(
    AppDbContext dbContext,
    ItemCatalogService itemCatalogService,
    ShelfService shelfService,
    StockLedgerService stockLedgerService,
    CurrentUserService currentUserService,
    AuditLogService auditLogService,
    NotificationService notificationService)
{
    public async Task<GoodsReceivingVoucherResponse> PostModel19Async(
        CreateGoodsReceivingRequest request,
        CancellationToken ct = default)
    {
        var actor = await currentUserService.GetCurrentUserAsync(ct);
        if (actor.Role != Role.STORE_OFFICER)
        {
            throw new UnauthorizedActionException("Only the Store Officer may post Model 19 receiving vouchers");
        }

        var voucherNumber = string.IsNullOrWhiteSpace(request.VoucherNumber)
            ? $"M19-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}"
            : request.VoucherNumber.Trim().ToUpperInvariant();

        if (await dbContext.GoodsReceivingVouchers.AnyAsync(v => v.VoucherNumber.ToUpper() == voucherNumber.ToUpper(), ct))
        {
            throw new ConflictException($"Model 19 voucher number already exists: {voucherNumber}");
        }

        IDbContextTransaction? tx = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct)
            : null;

        try
        {
            PurchaseRequisition? purchaseReq = null;
            if (request.PurchaseRequisitionId.HasValue)
            {
                purchaseReq = await dbContext.PurchaseRequisitions
                    .Include(p => p.Items)
                    .FirstOrDefaultAsync(p => p.Id == request.PurchaseRequisitionId.Value, ct)
                    ?? throw new ResourceNotFoundException("PurchaseRequisition", request.PurchaseRequisitionId.Value);

                if (purchaseReq.Status is not (PurchaseRequisitionStatus.DEAN_APPROVED
                    or PurchaseRequisitionStatus.ORDERED
                    or PurchaseRequisitionStatus.PARTIALLY_RECEIVED))
                {
                    throw new BusinessRuleException(
                        $"Cannot receive against purchase requisition in status {purchaseReq.Status}");
                }
            }

            var receivedDate = request.ReceivedDate ?? DateOnly.FromDateTime(DateTime.UtcNow);
            var voucher = new GoodsReceivingVoucher
            {
                VoucherNumber = voucherNumber,
                PurchaseRequisitionId = purchaseReq?.Id,
                PurchaseRequisition = purchaseReq,
                SupplierName = request.SupplierName.Trim(),
                InvoiceNumber = request.InvoiceNumber?.Trim(),
                DeliveryNoteNumber = request.DeliveryNoteNumber?.Trim(),
                ReceivedDate = receivedDate,
                ReceivedById = actor.Id,
                ReceivedBy = actor,
                Status = VoucherStatus.POSTED,
                Remarks = request.Remarks?.Trim()
            };

            dbContext.GoodsReceivingVouchers.Add(voucher);
            await dbContext.SaveChangesAsync(ct);

            decimal totalAmount = 0m;
            foreach (var line in request.Items)
            {
                var item = await itemCatalogService.FindItemEntityAsync(line.ItemId, ct);
                if (!item.Active)
                {
                    throw new BusinessRuleException($"Cannot receive inactive item {item.ItemCode}");
                }

                var shelf = await shelfService.FindEntityAsync(line.ShelfId, ct);
                var lineTotal = decimal.Round(line.QuantityReceived * line.UnitCost, 4, MidpointRounding.AwayFromZero);

                var receivingItem = new GoodsReceivingItem
                {
                    VoucherId = voucher.Id,
                    Voucher = voucher,
                    ItemId = item.Id,
                    Item = item,
                    ShelfId = shelf.Id,
                    Shelf = shelf,
                    QuantityReceived = line.QuantityReceived,
                    UnitCost = line.UnitCost,
                    TotalCost = lineTotal,
                    BatchNumber = line.BatchNumber?.Trim(),
                    ExpiryDate = line.ExpiryDate,
                    Remarks = line.Remarks?.Trim()
                };
                voucher.Items.Add(receivingItem);
                totalAmount += lineTotal;

                await stockLedgerService.PostReceiptAsync(
                    item,
                    shelf,
                    line.QuantityReceived,
                    line.UnitCost,
                    receivedDate,
                    LedgerReferenceType.MODEL_19_RECEIPT,
                    voucher.Id,
                    voucher.VoucherNumber,
                    actor,
                    line.Remarks ?? voucher.Remarks,
                    ct);

                if (purchaseReq is not null)
                {
                    var prItem = purchaseReq.Items.FirstOrDefault(pi => pi.ItemId == item.Id);
                    if (prItem is not null)
                    {
                        prItem.ReceivedQuantity += line.QuantityReceived;
                    }
                }
            }

            voucher.TotalAmount = totalAmount;

            if (purchaseReq is not null)
            {
                bool allReceived = purchaseReq.Items.All(pi => pi.ReceivedQuantity >= pi.RequestedQuantity);
                purchaseReq.Status = allReceived
                    ? PurchaseRequisitionStatus.COMPLETED
                    : PurchaseRequisitionStatus.PARTIALLY_RECEIVED;
            }

            await notificationService.QueueForRoleAsync(
                Role.FINANCE_OFFICER,
                "Goods Received (Model 19)",
                $"Model 19 voucher {voucher.VoucherNumber} posted for supplier {voucher.SupplierName}.",
                NotificationType.GOODS_RECEIVED,
                "GoodsReceivingVoucher",
                voucher.Id,
                ct);

            await dbContext.SaveChangesAsync(ct);
            await auditLogService.RecordAsync(actor, "MODEL_19_POSTED", "GoodsReceivingVoucher", voucher.Id,
                new { voucherNumber = voucher.VoucherNumber, totalAmount = voucher.TotalAmount, itemCount = voucher.Items.Count }, ct);

            if (tx is not null)
            {
                await tx.CommitAsync(ct);
            }

            return StoreMapper.ToReceivingVoucherResponse(voucher);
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

    public async Task<GoodsReceivingVoucherResponse> GetByIdAsync(long id, CancellationToken ct = default)
    {
        var voucher = await dbContext.GoodsReceivingVouchers
            .AsNoTracking()
            .Include(v => v.ReceivedBy)
            .Include(v => v.Items).ThenInclude(i => i.Item)
            .Include(v => v.Items).ThenInclude(i => i.Shelf)
            .FirstOrDefaultAsync(v => v.Id == id, ct)
            ?? throw new ResourceNotFoundException("GoodsReceivingVoucher", id);

        return StoreMapper.ToReceivingVoucherResponse(voucher);
    }

    public async Task<PageResponse<GoodsReceivingVoucherResponse>> SearchAsync(
        string? search,
        DateOnly? fromDate,
        DateOnly? toDate,
        int page,
        int size,
        CancellationToken ct = default)
    {
        var query = dbContext.GoodsReceivingVouchers
            .AsNoTracking()
            .Include(v => v.ReceivedBy)
            .Include(v => v.Items).ThenInclude(i => i.Item)
            .Include(v => v.Items).ThenInclude(i => i.Shelf)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(v =>
                v.VoucherNumber.ToLower().Contains(term)
                || v.SupplierName.ToLower().Contains(term)
                || (v.InvoiceNumber != null && v.InvoiceNumber.ToLower().Contains(term)));
        }
        if (fromDate.HasValue)
        {
            query = query.Where(v => v.ReceivedDate >= fromDate.Value);
        }
        if (toDate.HasValue)
        {
            query = query.Where(v => v.ReceivedDate <= toDate.Value);
        }

        var total = await query.LongCountAsync(ct);
        var vouchers = await query
            .OrderByDescending(v => v.ReceivedDate)
            .ThenByDescending(v => v.Id)
            .Skip(page * size)
            .Take(size)
            .ToListAsync(ct);

        return PageResponse<GoodsReceivingVoucherResponse>.From(
            vouchers.Select(StoreMapper.ToReceivingVoucherResponse).ToList(),
            page,
            size,
            total);
    }
}
