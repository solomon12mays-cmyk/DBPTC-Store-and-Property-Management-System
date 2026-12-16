using DbptcSpms.Api.Common;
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

namespace DbptcSpms.Api.Services.AssetMgmt;

public sealed class DisposalService(
    AppDbContext dbContext,
    CurrentUserService currentUserService,
    SecurityPolicyService securityPolicyService,
    AuditLogService auditLogService,
    NotificationService notificationService)
{
    public async Task<DisposalRequestResponse> CreateRequestAsync(
        CreateDisposalRequest request,
        CancellationToken ct = default)
    {
        var actor = await currentUserService.GetCurrentUserAsync(ct);
        if (actor.Role is not (Role.DEPARTMENT_HEAD or Role.TECHNICAL_COMMITTEE))
        {
            throw new UnauthorizedActionException(
                "Only a Department Head or the Technical & Disposal Committee may submit maintenance/disposal requests");
        }

        var asset = await dbContext.Assets
            .Include(a => a.Item)
            .FirstOrDefaultAsync(a => a.Id == request.AssetId, ct)
            ?? throw new ResourceNotFoundException("Asset", request.AssetId);

        if (actor.Role == Role.DEPARTMENT_HEAD && asset.CurrentDepartmentId != actor.DepartmentId)
        {
            throw new UnauthorizedActionException("Department Head may only request maintenance/disposal for assets in their department");
        }

        TechnicalInspection? inspection = null;
        if (request.TechnicalInspectionId.HasValue)
        {
            inspection = await dbContext.TechnicalInspections
                .FirstOrDefaultAsync(t => t.Id == request.TechnicalInspectionId.Value, ct)
                ?? throw new ResourceNotFoundException("TechnicalInspection", request.TechnicalInspectionId.Value);
        }

        bool isCommittee = actor.Role == Role.TECHNICAL_COMMITTEE;
        var disposal = new DisposalRequest
        {
            DisposalNumber = $"DSP-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
            AssetId = asset.Id,
            Asset = asset,
            TechnicalInspectionId = inspection?.Id,
            TechnicalInspection = inspection,
            RequestedById = actor.Id,
            RequestedBy = actor,
            RecommendedById = isCommittee ? actor.Id : null,
            RecommendedBy = isCommittee ? actor : null,
            RecommendedAction = request.RecommendedAction,
            TechnicalReportSummary = request.TechnicalReportSummary?.Trim() ?? inspection?.TechnicalReport,
            Status = isCommittee ? DisposalStatus.EVALUATED : DisposalStatus.REQUESTED
        };

        dbContext.DisposalRequests.Add(disposal);
        if (isCommittee)
        {
            await notificationService.QueueForRoleAsync(
                Role.DEAN,
                "Disposal / Maintenance Recommendation Ready",
                $"Committee submitted {disposal.DisposalNumber} ({disposal.RecommendedAction}) for asset {asset.AssetTag}.",
                NotificationType.DISPOSAL_DECISION,
                "DisposalRequest",
                null,
                ct);
        }
        else
        {
            await notificationService.QueueForRoleAsync(
                Role.TECHNICAL_COMMITTEE,
                "Maintenance / Disposal Evaluation Requested",
                $"Department Head requested evaluation for asset {asset.AssetTag} ({disposal.DisposalNumber}).",
                NotificationType.TECHNICAL_INSPECTION,
                "DisposalRequest",
                null,
                ct);
        }

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(actor, "DISPOSAL_REQUEST_CREATED", "DisposalRequest", disposal.Id,
            new { assetTag = asset.AssetTag, status = disposal.Status.ToString() }, ct);

        return ExpansionMapper.ToDisposalResponse(disposal);
    }

    public async Task<DisposalRequestResponse> EvaluateAsync(
        long id,
        EvaluateDisposalRequest request,
        CancellationToken ct = default)
    {
        var committee = await currentUserService.GetCurrentUserAsync(ct);
        if (committee.Role != Role.TECHNICAL_COMMITTEE)
        {
            throw new UnauthorizedActionException("Only the Technical & Disposal Committee may evaluate disposal requests");
        }

        var disposal = await FindEntityAsync(id, ct);
        if (disposal.Status is not (DisposalStatus.REQUESTED or DisposalStatus.EVALUATED))
        {
            throw new BusinessRuleException($"Disposal request cannot be evaluated in status {disposal.Status}");
        }

        if (request.TechnicalInspectionId.HasValue)
        {
            _ = await dbContext.TechnicalInspections
                .FirstOrDefaultAsync(t => t.Id == request.TechnicalInspectionId.Value, ct)
                ?? throw new ResourceNotFoundException("TechnicalInspection", request.TechnicalInspectionId.Value);
            disposal.TechnicalInspectionId = request.TechnicalInspectionId.Value;
        }

        disposal.RecommendedById = committee.Id;
        disposal.RecommendedBy = committee;
        disposal.RecommendedAction = request.RecommendedAction;
        disposal.TechnicalReportSummary = request.TechnicalReportSummary.Trim();
        disposal.Status = DisposalStatus.EVALUATED;

        await notificationService.QueueForRoleAsync(
            Role.DEAN,
            "Technical Disposal Recommendation Submitted",
            $"Disposal request {disposal.DisposalNumber} evaluated as {disposal.RecommendedAction} and awaits Dean approval.",
            NotificationType.DISPOSAL_DECISION,
            "DisposalRequest",
            disposal.Id,
            ct);

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(committee, "DISPOSAL_REQUEST_EVALUATED", "DisposalRequest", disposal.Id,
            new { action = disposal.RecommendedAction.ToString() }, ct);

        return ExpansionMapper.ToDisposalResponse(disposal);
    }

    public async Task<DisposalRequestResponse> DeanDecisionAsync(
        long id,
        DisposalDecisionRequest request,
        CancellationToken ct = default)
    {
        var dean = await currentUserService.GetCurrentUserAsync(ct);
        if (dean.Role != Role.DEAN)
        {
            throw new UnauthorizedActionException("Only the Dean may approve or reject maintenance/disposal decisions");
        }

        var disposal = await FindEntityAsync(id, ct);
        if (disposal.Status != DisposalStatus.EVALUATED)
        {
            throw new BusinessRuleException($"Only EVALUATED disposal requests can be decided by the Dean (current: {disposal.Status})");
        }

        if (!request.Approve)
        {
            await securityPolicyService.ValidateRejectionReasonAsync(request.Comment, ct);
        }

        disposal.DecidedById = dean.Id;
        disposal.DecidedBy = dean;
        disposal.DecidedAt = DateTimeOffset.UtcNow;
        disposal.DecisionComment = request.Comment?.Trim();
        disposal.Status = request.Approve ? DisposalStatus.DEAN_APPROVED : DisposalStatus.DEAN_REJECTED;

        await notificationService.QueueForRoleAsync(
            Role.STORE_OFFICER,
            $"Disposal Request {disposal.Status}",
            $"Dean marked {disposal.DisposalNumber} ({disposal.RecommendedAction}) as {disposal.Status}.",
            NotificationType.DISPOSAL_DECISION,
            "DisposalRequest",
            disposal.Id,
            ct);
        notificationService.QueueForUser(
            disposal.RequestedById,
            $"Disposal Request {disposal.Status}",
            $"Your request {disposal.DisposalNumber} was marked {disposal.Status} by the Dean.",
            NotificationType.DISPOSAL_DECISION,
            "DisposalRequest",
            disposal.Id);

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(dean, $"DISPOSAL_{disposal.Status}", "DisposalRequest", disposal.Id,
            new { comment = disposal.DecisionComment }, ct);

        return ExpansionMapper.ToDisposalResponse(disposal);
    }

    public async Task<DisposalRequestResponse> ExecuteAsync(long id, CancellationToken ct = default)
    {
        var storeOfficer = await currentUserService.GetCurrentUserAsync(ct);
        if (storeOfficer.Role != Role.STORE_OFFICER)
        {
            throw new UnauthorizedActionException("Only the Store Officer may execute approved maintenance/disposal decisions");
        }

        var disposal = await FindEntityAsync(id, ct);
        if (disposal.Status != DisposalStatus.DEAN_APPROVED)
        {
            throw new BusinessRuleException($"Only DEAN_APPROVED requests can be executed (current: {disposal.Status})");
        }

        var now = DateTimeOffset.UtcNow;
        disposal.Status = DisposalStatus.EXECUTED;
        disposal.ExecutedAt = now;

        if (disposal.RecommendedAction is DisposalAction.DISPOSAL or DisposalAction.WRITE_OFF)
        {
            disposal.Asset.Status = disposal.RecommendedAction == DisposalAction.DISPOSAL
                ? AssetStatus.DISPOSED
                : AssetStatus.WRITTEN_OFF;
            disposal.Asset.CurrentHolderId = null;
            disposal.Asset.CurrentDepartmentId = null;
            disposal.Asset.CurrentStreamId = null;

            var activeAssignments = await dbContext.AssetAssignments
                .Where(a => a.AssetId == disposal.AssetId && a.Active)
                .ToListAsync(ct);
            foreach (var assignment in activeAssignments)
            {
                assignment.Active = false;
                assignment.ReleasedAt = now;
            }
        }
        else
        {
            disposal.Asset.Status = AssetStatus.IN_MAINTENANCE;
        }

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(storeOfficer, "DISPOSAL_EXECUTED", "DisposalRequest", disposal.Id,
            new { assetTag = disposal.Asset.AssetTag, assetStatus = disposal.Asset.Status.ToString() }, ct);

        return ExpansionMapper.ToDisposalResponse(disposal);
    }

    public async Task<DisposalRequestResponse> GetByIdAsync(long id, CancellationToken ct = default) =>
        ExpansionMapper.ToDisposalResponse(await FindEntityAsync(id, ct));

    public async Task<PageResponse<DisposalRequestResponse>> SearchAsync(
        DisposalStatus? status,
        DisposalAction? action,
        int page,
        int size,
        CancellationToken ct = default)
    {
        var query = dbContext.DisposalRequests
            .AsNoTracking()
            .Include(d => d.Asset).ThenInclude(a => a.Item)
            .Include(d => d.RequestedBy)
            .Include(d => d.RecommendedBy)
            .Include(d => d.DecidedBy)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(d => d.Status == status.Value);
        }
        if (action.HasValue)
        {
            query = query.Where(d => d.RecommendedAction == action.Value);
        }

        var total = await query.LongCountAsync(ct);
        var items = await query.OrderByDescending(d => d.CreatedAt).Skip(page * size).Take(size).ToListAsync(ct);

        return PageResponse<DisposalRequestResponse>.From(
            items.Select(ExpansionMapper.ToDisposalResponse).ToList(), page, size, total);
    }

    private async Task<DisposalRequest> FindEntityAsync(long id, CancellationToken ct) =>
        await dbContext.DisposalRequests
            .Include(d => d.Asset).ThenInclude(a => a.Item)
            .Include(d => d.RequestedBy)
            .Include(d => d.RecommendedBy)
            .Include(d => d.DecidedBy)
            .FirstOrDefaultAsync(d => d.Id == id, ct)
        ?? throw new ResourceNotFoundException("DisposalRequest", id);
}
