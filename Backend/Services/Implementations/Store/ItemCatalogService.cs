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

namespace DbptcSpms.Api.Services.Store;

public sealed class ItemCatalogService(
    AppDbContext dbContext,
    CurrentUserService currentUserService,
    AuditLogService auditLogService)
{
    public async Task<ItemCategoryResponse> CreateCategoryAsync(ItemCategoryRequest request, CancellationToken ct = default)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        var name = request.Name.Trim();

        if (await dbContext.ItemCategories.AnyAsync(c => c.Code.ToUpper() == code, ct))
        {
            throw new ConflictException($"Category code already exists: {code}");
        }
        if (await dbContext.ItemCategories.AnyAsync(c => c.Name.ToLower() == name.ToLower(), ct))
        {
            throw new ConflictException($"Category name already exists: {name}");
        }

        var category = new ItemCategory
        {
            Code = code,
            Name = name,
            ItemType = request.ItemType,
            Description = request.Description
        };
        dbContext.ItemCategories.Add(category);
        await dbContext.SaveChangesAsync(ct);

        var actor = await currentUserService.GetCurrentUserAsync(ct);
        await auditLogService.RecordAsync(actor, "ITEM_CATEGORY_CREATED", "ItemCategory", category.Id,
            new { code = category.Code, itemType = category.ItemType.ToString() }, ct);

        return StoreMapper.ToCategoryResponse(category);
    }

    public async Task<PageResponse<ItemCategoryResponse>> SearchCategoriesAsync(
        string? search,
        ItemType? itemType,
        int page,
        int size,
        CancellationToken ct = default)
    {
        var query = dbContext.ItemCategories.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(c => c.Code.ToLower().Contains(term) || c.Name.ToLower().Contains(term));
        }
        if (itemType.HasValue)
        {
            query = query.Where(c => c.ItemType == itemType.Value);
        }

        var total = await query.LongCountAsync(ct);
        var items = await query.OrderBy(c => c.Name).Skip(page * size).Take(size).ToListAsync(ct);
        return PageResponse<ItemCategoryResponse>.From(items.Select(StoreMapper.ToCategoryResponse).ToList(), page, size, total);
    }

    public async Task<ItemResponse> CreateItemAsync(ItemRequest request, CancellationToken ct = default)
    {
        var category = await dbContext.ItemCategories.FirstOrDefaultAsync(c => c.Id == request.CategoryId, ct)
            ?? throw new ResourceNotFoundException("ItemCategory", request.CategoryId);

        if (category.ItemType != request.ItemType)
        {
            throw new BusinessRuleException(
                $"Item type {request.ItemType} does not match category type {category.ItemType}");
        }

        var itemCode = request.ItemCode.Trim().ToUpperInvariant();
        if (await dbContext.Items.AnyAsync(i => i.ItemCode.ToUpper() == itemCode, ct))
        {
            throw new ConflictException($"Item code already exists: {itemCode}");
        }

        var item = new Item
        {
            CategoryId = category.Id,
            Category = category,
            ItemCode = itemCode,
            Name = request.Name.Trim(),
            Description = request.Description,
            UnitOfMeasure = request.UnitOfMeasure.Trim(),
            ItemType = request.ItemType,
            ReorderLevel = request.ReorderLevel,
            StandardUnitCost = request.StandardUnitCost,
            DepreciationRate = request.DepreciationRate,
            UsefulLifeYears = request.UsefulLifeYears,
            Active = request.Active ?? true
        };
        dbContext.Items.Add(item);
        await dbContext.SaveChangesAsync(ct);

        var actor = await currentUserService.GetCurrentUserAsync(ct);
        await auditLogService.RecordAsync(actor, "ITEM_CREATED", "Item", item.Id,
            new { itemCode = item.ItemCode, itemType = item.ItemType.ToString() }, ct);

        return StoreMapper.ToItemResponse(item);
    }

    public async Task<ItemResponse> UpdateItemAsync(long id, ItemRequest request, CancellationToken ct = default)
    {
        var item = await FindItemEntityAsync(id, ct);
        var category = await dbContext.ItemCategories.FirstOrDefaultAsync(c => c.Id == request.CategoryId, ct)
            ?? throw new ResourceNotFoundException("ItemCategory", request.CategoryId);

        if (category.ItemType != request.ItemType)
        {
            throw new BusinessRuleException(
                $"Item type {request.ItemType} does not match category type {category.ItemType}");
        }

        var itemCode = request.ItemCode.Trim().ToUpperInvariant();
        if (!item.ItemCode.Equals(itemCode, StringComparison.OrdinalIgnoreCase)
            && await dbContext.Items.AnyAsync(i => i.ItemCode.ToUpper() == itemCode && i.Id != id, ct))
        {
            throw new ConflictException($"Item code already exists: {itemCode}");
        }

        item.CategoryId = category.Id;
        item.Category = category;
        item.ItemCode = itemCode;
        item.Name = request.Name.Trim();
        item.Description = request.Description;
        item.UnitOfMeasure = request.UnitOfMeasure.Trim();
        item.ItemType = request.ItemType;
        item.ReorderLevel = request.ReorderLevel;
        item.StandardUnitCost = request.StandardUnitCost;
        item.DepreciationRate = request.DepreciationRate;
        item.UsefulLifeYears = request.UsefulLifeYears;
        if (request.Active.HasValue)
        {
            item.Active = request.Active.Value;
        }
        await dbContext.SaveChangesAsync(ct);

        var actor = await currentUserService.GetCurrentUserAsync(ct);
        await auditLogService.RecordAsync(actor, "ITEM_UPDATED", "Item", item.Id,
            new { itemCode = item.ItemCode, active = item.Active }, ct);

        return StoreMapper.ToItemResponse(item);
    }

    public async Task<ItemResponse> GetItemByIdAsync(long id, CancellationToken ct = default)
    {
        var item = await FindItemEntityAsync(id, ct);
        return StoreMapper.ToItemResponse(item);
    }

    public async Task<PageResponse<ItemResponse>> SearchItemsAsync(
        string? search,
        long? categoryId,
        ItemType? itemType,
        bool? active,
        int page,
        int size,
        CancellationToken ct = default)
    {
        var query = dbContext.Items.AsNoTracking().Include(i => i.Category).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(i => i.ItemCode.ToLower().Contains(term) || i.Name.ToLower().Contains(term));
        }
        if (categoryId.HasValue)
        {
            query = query.Where(i => i.CategoryId == categoryId.Value);
        }
        if (itemType.HasValue)
        {
            query = query.Where(i => i.ItemType == itemType.Value);
        }
        if (active.HasValue)
        {
            query = query.Where(i => i.Active == active.Value);
        }

        var total = await query.LongCountAsync(ct);
        var items = await query.OrderBy(i => i.Name).Skip(page * size).Take(size).ToListAsync(ct);
        return PageResponse<ItemResponse>.From(items.Select(StoreMapper.ToItemResponse).ToList(), page, size, total);
    }

    public async Task<Item> FindItemEntityAsync(long id, CancellationToken ct = default) =>
        await dbContext.Items.Include(i => i.Category).FirstOrDefaultAsync(i => i.Id == id, ct)
        ?? throw new ResourceNotFoundException("Item", id);
}
