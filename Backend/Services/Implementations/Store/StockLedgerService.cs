using DbptcSpms.Api.Data;
using DbptcSpms.Api.Domain.Entities;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace DbptcSpms.Api.Services.Store;

/// <summary>
/// Shared transactional helper that keeps InventoryStock, BinCardEntry, and StockRecordCardEntry synchronized.
/// </summary>
public sealed class StockLedgerService(AppDbContext dbContext)
{
    public async Task PostReceiptAsync(
        Item item,
        Shelf shelf,
        decimal quantity,
        decimal unitCost,
        DateOnly transactionDate,
        LedgerReferenceType referenceType,
        long referenceId,
        string voucherNumber,
        User actor,
        string? remarks,
        CancellationToken ct = default)
    {
        if (quantity <= 0)
        {
            throw new BusinessRuleException("Received quantity must be greater than zero");
        }
        if (unitCost < 0)
        {
            throw new BusinessRuleException("Unit cost cannot be negative");
        }
        if (shelf.Status != ShelfStatus.ACTIVE)
        {
            throw new BusinessRuleException(
                $"Cannot store inventory on shelf {shelf.ShelfCode} because its status is {shelf.Status}; only ACTIVE shelves are permitted.");
        }

        var now = DateTimeOffset.UtcNow;
        var stock = await FindOrCreateStockAsync(item, shelf, ct);
        stock.QuantityOnHand += quantity;
        stock.LastReceivedAt = now;

        dbContext.BinCardEntries.Add(new BinCardEntry
        {
            ItemId = item.Id,
            Item = item,
            ShelfId = shelf.Id,
            Shelf = shelf,
            TransactionDate = transactionDate,
            ReferenceType = referenceType,
            ReferenceId = referenceId,
            VoucherNumber = voucherNumber,
            QuantityIn = quantity,
            QuantityOut = 0m,
            BalanceAfter = stock.QuantityOnHand,
            RecordedById = actor.Id,
            RecordedBy = actor,
            Remarks = remarks
        });

        var (prevQty, prevValue) = await GetCurrentCardBalanceAsync(item.Id, ct);
        var lineTotal = decimal.Round(quantity * unitCost, 4, MidpointRounding.AwayFromZero);

        dbContext.StockRecordCardEntries.Add(new StockRecordCardEntry
        {
            ItemId = item.Id,
            Item = item,
            TransactionDate = transactionDate,
            ReferenceType = referenceType,
            ReferenceId = referenceId,
            VoucherNumber = voucherNumber,
            QuantityIn = quantity,
            QuantityOut = 0m,
            UnitCost = unitCost,
            TotalCost = lineTotal,
            BalanceQuantity = prevQty + quantity,
            BalanceValue = prevValue + lineTotal,
            RecordedById = actor.Id,
            RecordedBy = actor,
            Remarks = remarks
        });
    }

    public async Task<(decimal UnitCost, decimal TotalCost)> PostIssueAsync(
        Item item,
        Shelf shelf,
        decimal quantity,
        DateOnly transactionDate,
        LedgerReferenceType referenceType,
        long referenceId,
        string voucherNumber,
        User actor,
        string? remarks,
        CancellationToken ct = default)
    {
        if (quantity <= 0)
        {
            throw new BusinessRuleException("Issued quantity must be greater than zero");
        }
        if (shelf.Status != ShelfStatus.ACTIVE)
        {
            throw new BusinessRuleException(
                $"Cannot issue inventory from shelf {shelf.ShelfCode} because its status is {shelf.Status}; only ACTIVE shelves are permitted.");
        }

        var stock = await FindStockAsync(item.Id, shelf.Id, ct)
            ?? throw new BusinessRuleException(
                $"No stock found for item {item.ItemCode} on shelf {shelf.ShelfCode}");

        var available = stock.QuantityOnHand - stock.ReservedQuantity;
        if (available < quantity)
        {
            throw new BusinessRuleException(
                $"Insufficient available stock for item {item.ItemCode} on shelf {shelf.ShelfCode}. Available: {available}, requested: {quantity}");
        }

        stock.QuantityOnHand -= quantity;
        stock.LastIssuedAt = DateTimeOffset.UtcNow;

        dbContext.BinCardEntries.Add(new BinCardEntry
        {
            ItemId = item.Id,
            Item = item,
            ShelfId = shelf.Id,
            Shelf = shelf,
            TransactionDate = transactionDate,
            ReferenceType = referenceType,
            ReferenceId = referenceId,
            VoucherNumber = voucherNumber,
            QuantityIn = 0m,
            QuantityOut = quantity,
            BalanceAfter = stock.QuantityOnHand,
            RecordedById = actor.Id,
            RecordedBy = actor,
            Remarks = remarks
        });

        var (prevQty, prevValue) = await GetCurrentCardBalanceAsync(item.Id, ct);
        var weightedUnitCost = prevQty > 0m
            ? decimal.Round(prevValue / prevQty, 4, MidpointRounding.AwayFromZero)
            : (item.StandardUnitCost ?? 0m);
        var lineTotal = decimal.Round(weightedUnitCost * quantity, 4, MidpointRounding.AwayFromZero);
        var nextQty = Math.Max(0m, prevQty - quantity);
        var nextValue = nextQty == 0m ? 0m : Math.Max(0m, prevValue - lineTotal);

        dbContext.StockRecordCardEntries.Add(new StockRecordCardEntry
        {
            ItemId = item.Id,
            Item = item,
            TransactionDate = transactionDate,
            ReferenceType = referenceType,
            ReferenceId = referenceId,
            VoucherNumber = voucherNumber,
            QuantityIn = 0m,
            QuantityOut = quantity,
            UnitCost = weightedUnitCost,
            TotalCost = lineTotal,
            BalanceQuantity = nextQty,
            BalanceValue = nextValue,
            RecordedById = actor.Id,
            RecordedBy = actor,
            Remarks = remarks
        });

        return (weightedUnitCost, lineTotal);
    }

    private async Task<InventoryStock> FindOrCreateStockAsync(Item item, Shelf shelf, CancellationToken ct)
    {
        var existing = await FindStockAsync(item.Id, shelf.Id, ct);
        if (existing is not null)
        {
            return existing;
        }

        var created = new InventoryStock
        {
            ItemId = item.Id,
            Item = item,
            ShelfId = shelf.Id,
            Shelf = shelf,
            QuantityOnHand = 0m,
            ReservedQuantity = 0m
        };
        dbContext.InventoryStocks.Add(created);
        return created;
    }

    private async Task<InventoryStock?> FindStockAsync(long itemId, long shelfId, CancellationToken ct)
    {
        var local = dbContext.InventoryStocks.Local
            .FirstOrDefault(s => s.ItemId == itemId && s.ShelfId == shelfId);
        if (local is not null)
        {
            return local;
        }

        return await dbContext.InventoryStocks
            .FirstOrDefaultAsync(s => s.ItemId == itemId && s.ShelfId == shelfId, ct);
    }

    private async Task<(decimal Quantity, decimal Value)> GetCurrentCardBalanceAsync(long itemId, CancellationToken ct)
    {
        var localLast = dbContext.StockRecordCardEntries.Local
            .LastOrDefault(e => e.ItemId == itemId);
        if (localLast is not null)
        {
            return (localLast.BalanceQuantity, localLast.BalanceValue);
        }

        var dbLast = await dbContext.StockRecordCardEntries
            .AsNoTracking()
            .Where(e => e.ItemId == itemId)
            .OrderByDescending(e => e.Id)
            .Select(e => new { e.BalanceQuantity, e.BalanceValue })
            .FirstOrDefaultAsync(ct);

        return dbLast is null ? (0m, 0m) : (dbLast.BalanceQuantity, dbLast.BalanceValue);
    }
}
