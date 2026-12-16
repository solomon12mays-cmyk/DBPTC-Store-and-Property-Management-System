using System.Data;
using DbptcSpms.Api.Common;
using DbptcSpms.Api.Data;
using DbptcSpms.Api.Domain.Entities;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Exceptions;
using DbptcSpms.Api.Mappers;
using DbptcSpms.Api.Security;
using DbptcSpms.Api.Services.Store;
using DbptcSpms.Api.Services.System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace DbptcSpms.Api.Services.AssetMgmt;

public sealed class StockTakingService(
    AppDbContext dbContext,
    StockLedgerService stockLedgerService,
    CurrentUserService currentUserService,
    AuditLogService auditLogService,
    NotificationService notificationService)
{
    public async Task<StockTakingSessionResponse> CreateSessionAsync(
        CreateStockTakingSessionRequest request,
        CancellationToken ct = default)
    {
        var actor = await currentUserService.GetCurrentUserAsync(ct);
        if (actor.Role != Role.STORE_OFFICER)
        {
            throw new UnauthorizedActionException("Only the Store Officer may initiate yearly stock-taking sessions");
        }

        var session = new StockTakingSession
        {
            SessionCode = $"ST-{request.FiscalYear}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
            FiscalYear = request.FiscalYear,
            ScheduledDate = request.ScheduledDate ?? DateOnly.FromDateTime(DateTime.UtcNow),
            ConductedById = actor.Id,
            ConductedBy = actor,
            Status = StockTakingStatus.PLANNED,
            Remarks = request.Remarks?.Trim()
        };

        dbContext.StockTakingSessions.Add(session);
        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(actor, "STOCK_TAKING_CREATED", "StockTakingSession", session.Id,
            new { sessionCode = session.SessionCode, fiscalYear = session.FiscalYear }, ct);

        return AssetMapper.ToStockTakingResponse(session);
    }

    public async Task<StockTakingSessionResponse> RecordCountsAsync(
        long sessionId,
        RecordStockTakingCountsRequest request,
        CancellationToken ct = default)
    {
        var actor = await currentUserService.GetCurrentUserAsync(ct);
        if (actor.Role != Role.STORE_OFFICER)
        {
            throw new UnauthorizedActionException("Only the Store Officer may record physical stock counts");
        }

        var session = await FindEntityAsync(sessionId, ct);
        if (session.Status is not (StockTakingStatus.PLANNED or StockTakingStatus.IN_PROGRESS))
        {
            throw new BusinessRuleException($"Cannot record counts on session in status {session.Status}");
        }

        foreach (var line in request.Items)
        {
            var item = await dbContext.Items.FirstOrDefaultAsync(i => i.Id == line.ItemId, ct)
                ?? throw new ResourceNotFoundException("Item", line.ItemId);
            var shelf = await dbContext.Shelves.FirstOrDefaultAsync(s => s.Id == line.ShelfId, ct)
                ?? throw new ResourceNotFoundException("Shelf", line.ShelfId);

            decimal systemQty = await dbContext.InventoryStocks
                .Where(s => s.ItemId == item.Id && s.ShelfId == shelf.Id)
                .Select(s => s.QuantityOnHand)
                .FirstOrDefaultAsync(ct);

            var existing = session.Items.FirstOrDefault(i => i.ItemId == item.Id && i.ShelfId == shelf.Id);
            if (existing is null)
            {
                session.Items.Add(new StockTakingItem
                {
                    Session = session,
                    ItemId = item.Id,
                    Item = item,
                    ShelfId = shelf.Id,
                    Shelf = shelf,
                    SystemQuantity = systemQty,
                    CountedQuantity = line.CountedQuantity,
                    Variance = line.CountedQuantity - systemQty,
                    Remarks = line.Remarks?.Trim()
                });
            }
            else
            {
                existing.SystemQuantity = systemQty;
                existing.CountedQuantity = line.CountedQuantity;
                existing.Variance = line.CountedQuantity - systemQty;
                existing.Remarks = line.Remarks?.Trim();
            }
        }

        session.Status = StockTakingStatus.IN_PROGRESS;
        await dbContext.SaveChangesAsync(ct);

        return AssetMapper.ToStockTakingResponse(session);
    }

    public async Task<StockTakingSessionResponse> CompleteSessionAsync(long sessionId, CancellationToken ct = default)
    {
        var actor = await currentUserService.GetCurrentUserAsync(ct);
        if (actor.Role != Role.STORE_OFFICER)
        {
            throw new UnauthorizedActionException("Only the Store Officer may complete a stock-taking session");
        }

        var session = await FindEntityAsync(sessionId, ct);
        if (session.Status != StockTakingStatus.IN_PROGRESS || session.Items.Count == 0)
        {
            throw new BusinessRuleException("Stock-taking session must be IN_PROGRESS with recorded counts before completion");
        }

        session.Status = StockTakingStatus.COMPLETED;
        session.CompletedDate = DateOnly.FromDateTime(DateTime.UtcNow);

        await notificationService.QueueForRoleAsync(
            Role.DEAN,
            "Stock-Taking Completed",
            $"Stock-taking session {session.SessionCode} is completed and awaits Dean verification.",
            NotificationType.STOCK_TAKING,
            "StockTakingSession",
            session.Id,
            ct);

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(actor, "STOCK_TAKING_COMPLETED", "StockTakingSession", session.Id, null, ct);

        return AssetMapper.ToStockTakingResponse(session);
    }

    public async Task<StockTakingSessionResponse> ApproveSessionAsync(
        long sessionId,
        ApproveStockTakingRequest request,
        CancellationToken ct = default)
    {
        var dean = await currentUserService.GetCurrentUserAsync(ct);
        if (dean.Role != Role.DEAN)
        {
            throw new UnauthorizedActionException("Only the Dean may approve yearly stock-taking results");
        }

        IDbContextTransaction? tx = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct)
            : null;

        try
        {
            var session = await FindEntityAsync(sessionId, ct);
            if (session.Status != StockTakingStatus.COMPLETED)
            {
                throw new BusinessRuleException($"Only COMPLETED stock-taking sessions can be approved (current: {session.Status})");
            }

            session.Status = StockTakingStatus.APPROVED;
            session.VerifiedById = dean.Id;
            session.VerifiedBy = dean;
            if (!string.IsNullOrWhiteSpace(request.Remarks))
            {
                session.Remarks = string.IsNullOrWhiteSpace(session.Remarks)
                    ? request.Remarks.Trim()
                    : $"{session.Remarks} | Dean: {request.Remarks.Trim()}";
            }

            if (request.ApplyInventoryAdjustments)
            {
                var today = DateOnly.FromDateTime(DateTime.UtcNow);
                foreach (var line in session.Items.Where(i => i.Variance != 0m))
                {
                    if (line.Variance > 0m)
                    {
                        await stockLedgerService.PostReceiptAsync(
                            line.Item,
                            line.Shelf,
                            line.Variance,
                            line.Item.StandardUnitCost ?? 0m,
                            today,
                            LedgerReferenceType.STOCK_TAKING_ADJUSTMENT,
                            session.Id,
                            session.SessionCode,
                            dean,
                            line.Remarks ?? "Positive stock-taking variance adjustment",
                            ct);
                    }
                    else
                    {
                        await stockLedgerService.PostIssueAsync(
                            line.Item,
                            line.Shelf,
                            Math.Abs(line.Variance),
                            today,
                            LedgerReferenceType.STOCK_TAKING_ADJUSTMENT,
                            session.Id,
                            session.SessionCode,
                            dean,
                            line.Remarks ?? "Negative stock-taking variance adjustment",
                            ct);
                    }
                }
            }

            await dbContext.SaveChangesAsync(ct);
            await auditLogService.RecordAsync(dean, "STOCK_TAKING_APPROVED", "StockTakingSession", session.Id,
                new { adjustmentsApplied = request.ApplyInventoryAdjustments }, ct);

            if (tx is not null)
            {
                await tx.CommitAsync(ct);
            }

            return AssetMapper.ToStockTakingResponse(session);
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

    public async Task<StockTakingSessionResponse> GetByIdAsync(long id, CancellationToken ct = default) =>
        AssetMapper.ToStockTakingResponse(await FindEntityAsync(id, ct));

    public async Task<PageResponse<StockTakingSessionResponse>> SearchAsync(
        int? fiscalYear,
        StockTakingStatus? status,
        int page,
        int size,
        CancellationToken ct = default)
    {
        var query = dbContext.StockTakingSessions
            .AsNoTracking()
            .Include(s => s.ConductedBy)
            .Include(s => s.VerifiedBy)
            .Include(s => s.Items).ThenInclude(i => i.Item)
            .Include(s => s.Items).ThenInclude(i => i.Shelf)
            .AsQueryable();

        if (fiscalYear.HasValue)
        {
            query = query.Where(s => s.FiscalYear == fiscalYear.Value);
        }
        if (status.HasValue)
        {
            query = query.Where(s => s.Status == status.Value);
        }

        var total = await query.LongCountAsync(ct);
        var items = await query.OrderByDescending(s => s.FiscalYear).ThenByDescending(s => s.Id)
            .Skip(page * size).Take(size).ToListAsync(ct);

        return PageResponse<StockTakingSessionResponse>.From(
            items.Select(AssetMapper.ToStockTakingResponse).ToList(), page, size, total);
    }

    private async Task<StockTakingSession> FindEntityAsync(long id, CancellationToken ct) =>
        await dbContext.StockTakingSessions
            .Include(s => s.ConductedBy)
            .Include(s => s.VerifiedBy)
            .Include(s => s.Items).ThenInclude(i => i.Item)
            .Include(s => s.Items).ThenInclude(i => i.Shelf)
            .FirstOrDefaultAsync(s => s.Id == id, ct)
        ?? throw new ResourceNotFoundException("StockTakingSession", id);
}
