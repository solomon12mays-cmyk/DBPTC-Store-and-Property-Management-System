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

namespace DbptcSpms.Api.Services.AssetMgmt;

public sealed class TechnicalInspectionService(
    AppDbContext dbContext,
    CurrentUserService currentUserService,
    AuditLogService auditLogService,
    NotificationService notificationService)
{
    public async Task<TechnicalInspectionResponse> InspectNewPurchaseAsync(
        NewPurchaseInspectionRequest request,
        CancellationToken ct = default)
    {
        var committee = await currentUserService.GetCurrentUserAsync(ct);
        if (committee.Role != Role.TECHNICAL_COMMITTEE)
        {
            throw new UnauthorizedActionException("Only the Technical & Disposal Committee may inspect newly purchased items");
        }
        if (request.Outcome is not (TechnicalInspectionOutcome.ACCEPTED or TechnicalInspectionOutcome.REJECTED))
        {
            throw new BusinessRuleException("New purchase inspection outcome must be ACCEPTED or REJECTED");
        }

        PurchaseRequisition? pr = null;
        if (request.PurchaseRequisitionId.HasValue)
        {
            pr = await dbContext.PurchaseRequisitions.FirstOrDefaultAsync(p => p.Id == request.PurchaseRequisitionId.Value, ct)
                ?? throw new ResourceNotFoundException("PurchaseRequisition", request.PurchaseRequisitionId.Value);
        }

        GoodsReceivingVoucher? grv = null;
        if (request.GoodsReceivingVoucherId.HasValue)
        {
            grv = await dbContext.GoodsReceivingVouchers.FirstOrDefaultAsync(v => v.Id == request.GoodsReceivingVoucherId.Value, ct)
                ?? throw new ResourceNotFoundException("GoodsReceivingVoucher", request.GoodsReceivingVoucherId.Value);
        }

        Item? item = null;
        if (request.ItemId.HasValue)
        {
            item = await dbContext.Items.FirstOrDefaultAsync(i => i.Id == request.ItemId.Value, ct)
                ?? throw new ResourceNotFoundException("Item", request.ItemId.Value);
        }

        var inspection = new TechnicalInspection
        {
            InspectionNumber = $"TI-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
            InspectionType = TechnicalInspectionType.NEW_PURCHASE_QUALITY,
            PurchaseRequisitionId = pr?.Id,
            PurchaseRequisition = pr,
            GoodsReceivingVoucherId = grv?.Id,
            GoodsReceivingVoucher = grv,
            ItemId = item?.Id,
            Item = item,
            InspectedById = committee.Id,
            InspectedBy = committee,
            InspectionDate = request.InspectionDate ?? DateOnly.FromDateTime(DateTime.UtcNow),
            SpecificationVerified = request.SpecificationVerified,
            QualityPassed = request.QualityPassed,
            Outcome = request.Outcome,
            TechnicalReport = request.TechnicalReport.Trim()
        };

        dbContext.TechnicalInspections.Add(inspection);
        await notificationService.QueueForRoleAsync(
            Role.STORE_OFFICER,
            "Technical Purchase Inspection Completed",
            $"Technical inspection {inspection.InspectionNumber} recorded outcome {inspection.Outcome}.",
            NotificationType.TECHNICAL_INSPECTION,
            "TechnicalInspection",
            null,
            ct);
        await notificationService.QueueForRoleAsync(
            Role.FINANCE_OFFICER,
            "Technical Purchase Inspection Completed",
            $"Technical inspection {inspection.InspectionNumber} recorded outcome {inspection.Outcome}.",
            NotificationType.TECHNICAL_INSPECTION,
            "TechnicalInspection",
            null,
            ct);

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(committee, "TECHNICAL_PURCHASE_INSPECTION", "TechnicalInspection", inspection.Id,
            new { inspection.InspectionNumber, outcome = inspection.Outcome.ToString() }, ct);

        return ExpansionMapper.ToInspectionResponse(inspection);
    }

    public async Task<TechnicalInspectionResponse> EvaluateDamagedAssetAsync(
        DamagedAssetEvaluationRequest request,
        CancellationToken ct = default)
    {
        var committee = await currentUserService.GetCurrentUserAsync(ct);
        if (committee.Role != Role.TECHNICAL_COMMITTEE)
        {
            throw new UnauthorizedActionException("Only the Technical & Disposal Committee may evaluate damaged assets");
        }
        if (request.Outcome is not (TechnicalInspectionOutcome.REPAIRABLE or TechnicalInspectionOutcome.RECOMMEND_DISPOSAL))
        {
            throw new BusinessRuleException("Damaged asset evaluation outcome must be REPAIRABLE or RECOMMEND_DISPOSAL");
        }

        var asset = await dbContext.Assets.FirstOrDefaultAsync(a => a.Id == request.AssetId, ct)
            ?? throw new ResourceNotFoundException("Asset", request.AssetId);

        var inspection = new TechnicalInspection
        {
            InspectionNumber = $"TI-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
            InspectionType = TechnicalInspectionType.DAMAGED_ASSET_EVALUATION,
            AssetId = asset.Id,
            Asset = asset,
            InspectedById = committee.Id,
            InspectedBy = committee,
            InspectionDate = request.InspectionDate ?? DateOnly.FromDateTime(DateTime.UtcNow),
            Repairable = request.Repairable,
            Outcome = request.Outcome,
            TechnicalReport = request.TechnicalReport.Trim()
        };

        dbContext.TechnicalInspections.Add(inspection);
        await notificationService.QueueForRoleAsync(
            Role.DEAN,
            "Damaged Asset Technical Evaluation",
            $"Committee evaluated asset {asset.AssetTag}: {inspection.Outcome}.",
            NotificationType.TECHNICAL_INSPECTION,
            "TechnicalInspection",
            null,
            ct);

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(committee, "TECHNICAL_DAMAGE_EVALUATION", "TechnicalInspection", inspection.Id,
            new { assetTag = asset.AssetTag, outcome = inspection.Outcome.ToString() }, ct);

        return ExpansionMapper.ToInspectionResponse(inspection);
    }

    public async Task<TechnicalInspectionResponse> GetByIdAsync(long id, CancellationToken ct = default)
    {
        var inspection = await dbContext.TechnicalInspections
            .AsNoTracking()
            .Include(t => t.Item)
            .Include(t => t.Asset)
            .Include(t => t.InspectedBy)
            .FirstOrDefaultAsync(t => t.Id == id, ct)
            ?? throw new ResourceNotFoundException("TechnicalInspection", id);
        return ExpansionMapper.ToInspectionResponse(inspection);
    }

    public async Task<PageResponse<TechnicalInspectionResponse>> SearchAsync(
        TechnicalInspectionType? type,
        TechnicalInspectionOutcome? outcome,
        int page,
        int size,
        CancellationToken ct = default)
    {
        var query = dbContext.TechnicalInspections
            .AsNoTracking()
            .Include(t => t.Item)
            .Include(t => t.Asset)
            .Include(t => t.InspectedBy)
            .AsQueryable();

        if (type.HasValue)
        {
            query = query.Where(t => t.InspectionType == type.Value);
        }
        if (outcome.HasValue)
        {
            query = query.Where(t => t.Outcome == outcome.Value);
        }

        var total = await query.LongCountAsync(ct);
        var items = await query.OrderByDescending(t => t.InspectionDate).ThenByDescending(t => t.Id)
            .Skip(page * size).Take(size).ToListAsync(ct);

        return PageResponse<TechnicalInspectionResponse>.From(
            items.Select(ExpansionMapper.ToInspectionResponse).ToList(), page, size, total);
    }
}
