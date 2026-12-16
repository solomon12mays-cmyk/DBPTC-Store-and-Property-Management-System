using DbptcSpms.Api.Common;
using DbptcSpms.Api.Configuration;
using DbptcSpms.Api.Data;
using DbptcSpms.Api.Domain.Entities;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Exceptions;
using DbptcSpms.Api.Mappers;
using DbptcSpms.Api.Security;
using DbptcSpms.Api.Services.Admin;
using DbptcSpms.Api.Services.System;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DbptcSpms.Api.Services.Store;

public sealed class ShelfService(
    AppDbContext dbContext,
    CurrentUserService currentUserService,
    AuditLogService auditLogService,
    NotificationService notificationService,
    SecurityPolicyService securityPolicyService,
    IOptions<PolicyOptions> policyOptions)
{
    public async Task<ShelfResponse> CreateAsync(ShelfRequest request, CancellationToken ct = default)
    {
        var code = request.ShelfCode.Trim().ToUpperInvariant();
        if (await dbContext.Shelves.AnyAsync(s => s.ShelfCode.ToUpper() == code, ct))
        {
            throw new ConflictException($"Shelf code already exists: {code}");
        }

        var actor = await currentUserService.GetCurrentUserAsync(ct);
        var shelf = new Shelf
        {
            ShelfCode = code,
            Name = request.Name.Trim(),
            Location = request.Location.Trim(),
            Description = request.Description,
            Capacity = request.Capacity,
            Status = ShelfStatus.DRAFT,
            CreatedById = actor.Id,
            CreatedBy = actor
        };

        dbContext.Shelves.Add(shelf);
        await dbContext.SaveChangesAsync(ct);

        await auditLogService.RecordAsync(actor, "SHELF_CREATED", "Shelf", shelf.Id,
            new { shelfCode = shelf.ShelfCode }, ct);

        return StoreMapper.ToShelfResponse(shelf);
    }

    public async Task<ShelfResponse> UpdateAsync(long id, ShelfRequest request, CancellationToken ct = default)
    {
        var shelf = await FindEntityAsync(id, ct);
        if (shelf.Status is not (ShelfStatus.DRAFT or ShelfStatus.RETURNED_FOR_CORRECTION))
        {
            throw new BusinessRuleException(
                $"Shelf cannot be edited in status {shelf.Status}. Only DRAFT or RETURNED_FOR_CORRECTION shelves may be edited.");
        }

        var code = request.ShelfCode.Trim().ToUpperInvariant();
        if (!shelf.ShelfCode.Equals(code, StringComparison.OrdinalIgnoreCase)
            && await dbContext.Shelves.AnyAsync(s => s.ShelfCode.ToUpper() == code && s.Id != id, ct))
        {
            throw new ConflictException($"Shelf code already exists: {code}");
        }

        shelf.ShelfCode = code;
        shelf.Name = request.Name.Trim();
        shelf.Location = request.Location.Trim();
        shelf.Description = request.Description;
        shelf.Capacity = request.Capacity;
        await dbContext.SaveChangesAsync(ct);

        var actor = await currentUserService.GetCurrentUserAsync(ct);
        await auditLogService.RecordAsync(actor, "SHELF_UPDATED", "Shelf", shelf.Id,
            new { shelfCode = shelf.ShelfCode, status = shelf.Status.ToString() }, ct);

        return StoreMapper.ToShelfResponse(shelf);
    }

    public async Task<ShelfResponse> SubmitForApprovalAsync(long id, CancellationToken ct = default)
    {
        var shelf = await FindEntityAsync(id, ct);
        if (shelf.Status is not (ShelfStatus.DRAFT or ShelfStatus.RETURNED_FOR_CORRECTION))
        {
            throw new BusinessRuleException(
                $"Only DRAFT or RETURNED_FOR_CORRECTION shelves can be submitted for Dean approval (current: {shelf.Status}).");
        }

        var actor = await currentUserService.GetCurrentUserAsync(ct);
        var previousStatus = shelf.Status;
        var action = previousStatus == ShelfStatus.RETURNED_FOR_CORRECTION
            ? ShelfAction.RESUBMITTED
            : ShelfAction.SUBMITTED;

        shelf.Status = ShelfStatus.PENDING_APPROVAL;
        shelf.SubmittedAt = DateTimeOffset.UtcNow;

        dbContext.ShelfApprovalHistories.Add(new ShelfApprovalHistory
        {
            ShelfId = shelf.Id,
            Shelf = shelf,
            FromStatus = previousStatus,
            ToStatus = ShelfStatus.PENDING_APPROVAL,
            Action = action,
            ActorId = actor.Id,
            Actor = actor,
            Comment = "Submitted for Dean approval"
        });

        await notificationService.QueueForRoleAsync(
            Role.DEAN,
            "Shelf Pending Approval",
            $"Shelf {shelf.ShelfCode} ({shelf.Name}) was submitted by {actor.FullName} for approval.",
            NotificationType.SHELF_SUBMITTED,
            "Shelf",
            shelf.Id,
            ct);

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(actor, "SHELF_SUBMITTED", "Shelf", shelf.Id,
            new { fromStatus = previousStatus.ToString(), action = action.ToString() }, ct);

        return StoreMapper.ToShelfResponse(shelf);
    }

    public async Task<ShelfResponse> ReviewAsync(long id, ShelfReviewRequest request, CancellationToken ct = default)
    {
        var shelf = await FindEntityAsync(id, ct);
        if (shelf.Status != ShelfStatus.PENDING_APPROVAL)
        {
            throw new BusinessRuleException(
                $"Only shelves in PENDING_APPROVAL status can be reviewed (current: {shelf.Status}).");
        }

        var dean = await currentUserService.GetCurrentUserAsync(ct);
        if (dean.Role != Role.DEAN)
        {
            throw new UnauthorizedActionException("Only the Dean of the College may review shelf submissions");
        }

        if (request.Decision == ShelfReviewDecision.REJECT)
        {
            await securityPolicyService.ValidateRejectionReasonAsync(request.Comment, ct);
        }
        else if (request.Decision == ShelfReviewDecision.RETURN_FOR_CORRECTION && string.IsNullOrWhiteSpace(request.Comment))
        {
            throw new BusinessRuleException("A review comment is required when returning a shelf for correction");
        }

        var now = DateTimeOffset.UtcNow;
        var previousStatus = shelf.Status;

        shelf.ReviewedById = dean.Id;
        shelf.ReviewedBy = dean;
        shelf.ReviewedAt = now;
        shelf.ReviewComment = request.Comment?.Trim();

        ShelfAction historyAction;
        switch (request.Decision)
        {
            case ShelfReviewDecision.APPROVE:
                if (policyOptions.Value.AutoActivateApprovedShelf)
                {
                    shelf.Status = ShelfStatus.ACTIVE;
                    shelf.ActivatedAt = now;
                }
                else
                {
                    shelf.Status = ShelfStatus.APPROVED;
                }
                historyAction = ShelfAction.APPROVED;
                break;

            case ShelfReviewDecision.REJECT:
                shelf.Status = ShelfStatus.REJECTED;
                historyAction = ShelfAction.REJECTED;
                break;

            case ShelfReviewDecision.RETURN_FOR_CORRECTION:
                shelf.Status = ShelfStatus.RETURNED_FOR_CORRECTION;
                historyAction = ShelfAction.RETURNED_FOR_CORRECTION;
                break;

            default:
                throw new BusinessRuleException("Unsupported shelf review decision");
        }

        dbContext.ShelfApprovalHistories.Add(new ShelfApprovalHistory
        {
            ShelfId = shelf.Id,
            Shelf = shelf,
            FromStatus = previousStatus,
            ToStatus = shelf.Status,
            Action = historyAction,
            ActorId = dean.Id,
            Actor = dean,
            Comment = shelf.ReviewComment
        });

        notificationService.QueueForUser(
            shelf.CreatedById,
            $"Shelf {historyAction}",
            $"Shelf {shelf.ShelfCode} was marked {shelf.Status} by {dean.FullName}.",
            NotificationType.SHELF_DECISION,
            "Shelf",
            shelf.Id);

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(dean, $"SHELF_{historyAction}", "Shelf", shelf.Id,
            new { newStatus = shelf.Status.ToString(), comment = shelf.ReviewComment }, ct);

        return StoreMapper.ToShelfResponse(shelf);
    }

    public async Task<ShelfResponse> ActivateAsync(long id, CancellationToken ct = default)
    {
        var shelf = await FindEntityAsync(id, ct);
        if (shelf.Status == ShelfStatus.ACTIVE)
        {
            return StoreMapper.ToShelfResponse(shelf);
        }

        // Enforce institutional rule: never activate an unapproved shelf.
        bool wasDeanApproved = shelf.ReviewedById.HasValue && shelf.ReviewedAt.HasValue;
        bool canActivate = shelf.Status == ShelfStatus.APPROVED
            || (shelf.Status == ShelfStatus.INACTIVE && wasDeanApproved);

        if (!canActivate)
        {
            throw new BusinessRuleException(
                $"Unapproved shelf cannot be activated. Current status is {shelf.Status}; Dean approval is required first.");
        }

        var actor = await currentUserService.GetCurrentUserAsync(ct);
        var previousStatus = shelf.Status;
        shelf.Status = ShelfStatus.ACTIVE;
        shelf.ActivatedAt ??= DateTimeOffset.UtcNow;

        dbContext.ShelfApprovalHistories.Add(new ShelfApprovalHistory
        {
            ShelfId = shelf.Id,
            Shelf = shelf,
            FromStatus = previousStatus,
            ToStatus = ShelfStatus.ACTIVE,
            Action = ShelfAction.ACTIVATED,
            ActorId = actor.Id,
            Actor = actor,
            Comment = "Shelf activated for inventory storage"
        });

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(actor, "SHELF_ACTIVATED", "Shelf", shelf.Id,
            new { shelfCode = shelf.ShelfCode }, ct);

        return StoreMapper.ToShelfResponse(shelf);
    }

    public async Task<ShelfResponse> DeactivateAsync(long id, CancellationToken ct = default)
    {
        var shelf = await FindEntityAsync(id, ct);
        if (shelf.Status != ShelfStatus.ACTIVE)
        {
            throw new BusinessRuleException($"Only ACTIVE shelves can be deactivated (current: {shelf.Status}).");
        }

        bool hasStock = await dbContext.InventoryStocks
            .AnyAsync(s => s.ShelfId == id && s.QuantityOnHand > 0, ct);
        if (hasStock)
        {
            throw new BusinessRuleException("Cannot deactivate a shelf that still holds positive stock balances.");
        }

        var actor = await currentUserService.GetCurrentUserAsync(ct);
        shelf.Status = ShelfStatus.INACTIVE;

        dbContext.ShelfApprovalHistories.Add(new ShelfApprovalHistory
        {
            ShelfId = shelf.Id,
            Shelf = shelf,
            FromStatus = ShelfStatus.ACTIVE,
            ToStatus = ShelfStatus.INACTIVE,
            Action = ShelfAction.DEACTIVATED,
            ActorId = actor.Id,
            Actor = actor,
            Comment = "Shelf deactivated"
        });

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(actor, "SHELF_DEACTIVATED", "Shelf", shelf.Id,
            new { shelfCode = shelf.ShelfCode }, ct);

        return StoreMapper.ToShelfResponse(shelf);
    }

    public async Task<ShelfResponse> GetByIdAsync(long id, CancellationToken ct = default) =>
        StoreMapper.ToShelfResponse(await FindEntityAsync(id, ct));

    public async Task<IReadOnlyList<ShelfApprovalHistoryResponse>> GetHistoryAsync(long id, CancellationToken ct = default)
    {
        await FindEntityAsync(id, ct);
        var entries = await dbContext.ShelfApprovalHistories
            .AsNoTracking()
            .Include(h => h.Actor)
            .Where(h => h.ShelfId == id)
            .OrderByDescending(h => h.CreatedAt)
            .ToListAsync(ct);
        return entries.Select(StoreMapper.ToShelfHistoryResponse).ToList();
    }

    public async Task<PageResponse<ShelfResponse>> SearchAsync(
        string? search,
        ShelfStatus? status,
        int page,
        int size,
        CancellationToken ct = default)
    {
        var query = dbContext.Shelves
            .AsNoTracking()
            .Include(s => s.CreatedBy)
            .Include(s => s.ReviewedBy)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(s =>
                s.ShelfCode.ToLower().Contains(term)
                || s.Name.ToLower().Contains(term)
                || s.Location.ToLower().Contains(term));
        }
        if (status.HasValue)
        {
            query = query.Where(s => s.Status == status.Value);
        }

        var total = await query.LongCountAsync(ct);
        var shelves = await query.OrderBy(s => s.ShelfCode).Skip(page * size).Take(size).ToListAsync(ct);
        return PageResponse<ShelfResponse>.From(shelves.Select(StoreMapper.ToShelfResponse).ToList(), page, size, total);
    }

    public async Task<Shelf> FindEntityAsync(long id, CancellationToken ct = default) =>
        await dbContext.Shelves
            .Include(s => s.CreatedBy)
            .Include(s => s.ReviewedBy)
            .FirstOrDefaultAsync(s => s.Id == id, ct)
        ?? throw new ResourceNotFoundException("Shelf", id);
}
