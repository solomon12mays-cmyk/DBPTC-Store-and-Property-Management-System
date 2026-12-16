using DbptcSpms.Api.Common;
using DbptcSpms.Api.Data;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Mappers;
using Microsoft.EntityFrameworkCore;

namespace DbptcSpms.Api.Services.Store;

public sealed class InventoryService(AppDbContext dbContext)
{
    public async Task<PageResponse<InventoryStockResponse>> SearchStockAsync(
        long? itemId,
        long? shelfId,
        bool? lowStockOnly,
        string? search,
        int page,
        int size,
        CancellationToken ct = default)
    {
        var query = dbContext.InventoryStocks
            .AsNoTracking()
            .Include(s => s.Item)
            .Include(s => s.Shelf)
            .AsQueryable();

        if (itemId.HasValue)
        {
            query = query.Where(s => s.ItemId == itemId.Value);
        }
        if (shelfId.HasValue)
        {
            query = query.Where(s => s.ShelfId == shelfId.Value);
        }
        if (lowStockOnly == true)
        {
            query = query.Where(s => s.QuantityOnHand <= s.Item.ReorderLevel);
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(s =>
                s.Item.ItemCode.ToLower().Contains(term)
                || s.Item.Name.ToLower().Contains(term)
                || s.Shelf.ShelfCode.ToLower().Contains(term));
        }

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderBy(s => s.Item.Name)
            .ThenBy(s => s.Shelf.ShelfCode)
            .Skip(page * size)
            .Take(size)
            .ToListAsync(ct);

        return PageResponse<InventoryStockResponse>.From(
            items.Select(StoreMapper.ToInventoryResponse).ToList(),
            page,
            size,
            total);
    }

    public async Task<decimal> GetTotalAvailableQuantityAsync(long itemId, CancellationToken ct = default) =>
        await dbContext.InventoryStocks
            .Where(s => s.ItemId == itemId)
            .SumAsync(s => s.QuantityOnHand - s.ReservedQuantity, ct);

    public async Task<PageResponse<BinCardEntryResponse>> GetBinCardsAsync(
        long? itemId,
        long? shelfId,
        int page,
        int size,
        CancellationToken ct = default)
    {
        var query = dbContext.BinCardEntries
            .AsNoTracking()
            .Include(b => b.Item)
            .Include(b => b.Shelf)
            .Include(b => b.RecordedBy)
            .AsQueryable();

        if (itemId.HasValue)
        {
            query = query.Where(b => b.ItemId == itemId.Value);
        }
        if (shelfId.HasValue)
        {
            query = query.Where(b => b.ShelfId == shelfId.Value);
        }

        var total = await query.LongCountAsync(ct);
        var entries = await query
            .OrderByDescending(b => b.TransactionDate)
            .ThenByDescending(b => b.Id)
            .Skip(page * size)
            .Take(size)
            .ToListAsync(ct);

        return PageResponse<BinCardEntryResponse>.From(
            entries.Select(StoreMapper.ToBinCardResponse).ToList(),
            page,
            size,
            total);
    }

    public async Task<PageResponse<StockRecordCardEntryResponse>> GetStockRecordCardsAsync(
        long? itemId,
        int page,
        int size,
        CancellationToken ct = default)
    {
        var query = dbContext.StockRecordCardEntries
            .AsNoTracking()
            .Include(s => s.Item)
            .Include(s => s.RecordedBy)
            .AsQueryable();

        if (itemId.HasValue)
        {
            query = query.Where(s => s.ItemId == itemId.Value);
        }

        var total = await query.LongCountAsync(ct);
        var entries = await query
            .OrderByDescending(s => s.TransactionDate)
            .ThenByDescending(s => s.Id)
            .Skip(page * size)
            .Take(size)
            .ToListAsync(ct);

        return PageResponse<StockRecordCardEntryResponse>.From(
            entries.Select(StoreMapper.ToStockCardResponse).ToList(),
            page,
            size,
            total);
    }
}
