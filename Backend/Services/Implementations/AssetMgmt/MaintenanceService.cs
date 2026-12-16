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

public sealed class MaintenanceService(
    AppDbContext dbContext,
    AssetService assetService,
    CurrentUserService currentUserService,
    AuditLogService auditLogService)
{
    public async Task<MaintenanceResponse> CreateAsync(CreateMaintenanceRequest request, CancellationToken ct = default)
    {
        var actor = await currentUserService.GetCurrentUserAsync(ct);
        if (actor.Role != Role.STORE_OFFICER)
        {
            throw new UnauthorizedActionException("Only the Store Officer may manage asset maintenance records");
        }

        var asset = await assetService.FindEntityWithDetailsAsync(request.AssetId, ct);
        if (asset.Status is AssetStatus.DISPOSED or AssetStatus.WRITTEN_OFF)
        {
            throw new BusinessRuleException($"Cannot schedule maintenance on {asset.Status} asset {asset.AssetTag}");
        }

        PropertyConditionReport? report = null;
        if (request.ConditionReportId.HasValue)
        {
            report = await dbContext.PropertyConditionReports
                .FirstOrDefaultAsync(r => r.Id == request.ConditionReportId.Value, ct)
                ?? throw new ResourceNotFoundException("PropertyConditionReport", request.ConditionReportId.Value);
            if (report.AssetId != asset.Id)
            {
                throw new BusinessRuleException("Condition report does not belong to the specified asset");
            }
            report.Status = ConditionReportStatus.UNDER_REVIEW;
            report.ReviewedById = actor.Id;
        }

        var status = request.StartImmediately ? MaintenanceStatus.IN_PROGRESS : MaintenanceStatus.SCHEDULED;
        if (request.StartImmediately)
        {
            asset.Status = AssetStatus.IN_MAINTENANCE;
        }

        var record = new AssetMaintenance
        {
            AssetId = asset.Id,
            Asset = asset,
            ConditionReportId = report?.Id,
            ConditionReport = report,
            MaintenanceType = request.MaintenanceType,
            Description = request.Description.Trim(),
            VendorOrTechnician = request.VendorOrTechnician?.Trim(),
            Cost = request.Cost,
            ScheduledDate = request.ScheduledDate ?? DateOnly.FromDateTime(DateTime.UtcNow),
            Status = status,
            RecordedById = actor.Id,
            RecordedBy = actor
        };

        dbContext.AssetMaintenanceRecords.Add(record);
        await dbContext.SaveChangesAsync(ct);

        await auditLogService.RecordAsync(actor, "ASSET_MAINTENANCE_CREATED", "AssetMaintenance", record.Id,
            new { assetTag = asset.AssetTag, status = record.Status.ToString() }, ct);

        return AssetMapper.ToMaintenanceResponse(record);
    }

    public async Task<MaintenanceResponse> CompleteAsync(
        long maintenanceId,
        CompleteMaintenanceRequest? request,
        CancellationToken ct = default)
    {
        var actor = await currentUserService.GetCurrentUserAsync(ct);
        if (actor.Role != Role.STORE_OFFICER)
        {
            throw new UnauthorizedActionException("Only the Store Officer may complete maintenance records");
        }

        var record = await dbContext.AssetMaintenanceRecords
            .Include(m => m.Asset).ThenInclude(a => a.Item)
            .Include(m => m.ConditionReport)
            .Include(m => m.RecordedBy)
            .FirstOrDefaultAsync(m => m.Id == maintenanceId, ct)
            ?? throw new ResourceNotFoundException("AssetMaintenance", maintenanceId);

        if (record.Status is MaintenanceStatus.COMPLETED or MaintenanceStatus.CANCELLED)
        {
            throw new BusinessRuleException($"Maintenance record is already {record.Status}");
        }

        record.Status = MaintenanceStatus.COMPLETED;
        record.CompletedDate = request?.CompletedDate ?? DateOnly.FromDateTime(DateTime.UtcNow);
        if (request?.FinalCost is not null)
        {
            record.Cost = request.FinalCost.Value;
        }

        if (record.ConditionReport is not null)
        {
            record.ConditionReport.Status = ConditionReportStatus.RESOLVED;
        }

        record.Asset.Condition = request?.PostMaintenanceCondition ?? AssetCondition.GOOD;
        if (record.Asset.Status == AssetStatus.IN_MAINTENANCE)
        {
            record.Asset.Status = record.Asset.CurrentHolderId.HasValue
                ? AssetStatus.ASSIGNED
                : AssetStatus.IN_STORE;
        }

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(actor, "ASSET_MAINTENANCE_COMPLETED", "AssetMaintenance", record.Id,
            new { assetTag = record.Asset.AssetTag, cost = record.Cost }, ct);

        return AssetMapper.ToMaintenanceResponse(record);
    }

    public async Task<PageResponse<MaintenanceResponse>> SearchAsync(
        long? assetId,
        MaintenanceStatus? status,
        int page,
        int size,
        CancellationToken ct = default)
    {
        var query = dbContext.AssetMaintenanceRecords
            .AsNoTracking()
            .Include(m => m.Asset)
            .Include(m => m.RecordedBy)
            .AsQueryable();

        if (assetId.HasValue)
        {
            query = query.Where(m => m.AssetId == assetId.Value);
        }
        if (status.HasValue)
        {
            query = query.Where(m => m.Status == status.Value);
        }

        var total = await query.LongCountAsync(ct);
        var items = await query.OrderByDescending(m => m.CreatedAt).Skip(page * size).Take(size).ToListAsync(ct);
        return PageResponse<MaintenanceResponse>.From(
            items.Select(AssetMapper.ToMaintenanceResponse).ToList(), page, size, total);
    }
}
