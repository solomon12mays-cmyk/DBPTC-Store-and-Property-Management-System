using DbptcSpms.Api.Common;
using DbptcSpms.Api.Configuration;
using DbptcSpms.Api.Data;
using DbptcSpms.Api.Domain.Entities;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Exceptions;
using DbptcSpms.Api.Mappers;
using DbptcSpms.Api.Security;
using DbptcSpms.Api.Services.System;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DbptcSpms.Api.Services.AssetMgmt;

public sealed class AssetService(
    AppDbContext dbContext,
    CurrentUserService currentUserService,
    AuditLogService auditLogService,
    NotificationService notificationService,
    IOptions<PolicyOptions> policyOptions)
{
    public async Task<AssetResponse> RegisterAsync(RegisterAssetRequest request, CancellationToken ct = default)
    {
        var actor = await currentUserService.GetCurrentUserAsync(ct);
        if (actor.Role != Role.STORE_OFFICER)
        {
            throw new UnauthorizedActionException("Only the Store Officer may register assets");
        }

        var item = await dbContext.Items.FirstOrDefaultAsync(i => i.Id == request.ItemId, ct)
            ?? throw new ResourceNotFoundException("Item", request.ItemId);

        if (item.ItemType != ItemType.FIXED_ASSET)
        {
            throw new BusinessRuleException($"Item {item.ItemCode} is a consumable; only FIXED_ASSET items can be registered as assets.");
        }

        var assetTag = string.IsNullOrWhiteSpace(request.AssetTag)
            ? $"AST-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}"
            : request.AssetTag.Trim().ToUpperInvariant();

        if (await dbContext.Assets.AnyAsync(a => a.AssetTag.ToUpper() == assetTag.ToUpper(), ct))
        {
            throw new ConflictException($"Asset tag already exists: {assetTag}");
        }

        string? serial = string.IsNullOrWhiteSpace(request.SerialNumber) ? null : request.SerialNumber.Trim();
        if (serial is not null && await dbContext.Assets.AnyAsync(a => a.SerialNumber != null && a.SerialNumber.ToUpper() == serial.ToUpper(), ct))
        {
            throw new ConflictException($"Serial number already exists: {serial}");
        }

        Shelf? shelf = null;
        if (request.ShelfId.HasValue)
        {
            shelf = await dbContext.Shelves.FirstOrDefaultAsync(s => s.Id == request.ShelfId.Value, ct)
                ?? throw new ResourceNotFoundException("Shelf", request.ShelfId.Value);
            if (shelf.Status != ShelfStatus.ACTIVE)
            {
                throw new BusinessRuleException($"Shelf {shelf.ShelfCode} must be ACTIVE to store an asset");
            }
        }

        var salvage = request.SalvageValue
            ?? decimal.Round(request.AcquisitionCost * policyOptions.Value.DefaultSalvageValueRate, 4, MidpointRounding.AwayFromZero);

        var asset = new Asset
        {
            AssetTag = assetTag,
            SerialNumber = serial,
            ItemId = item.Id,
            Item = item,
            ReceivingItemId = request.ReceivingItemId,
            ShelfId = shelf?.Id,
            Shelf = shelf,
            AcquisitionDate = request.AcquisitionDate ?? DateOnly.FromDateTime(DateTime.UtcNow),
            AcquisitionCost = request.AcquisitionCost,
            SalvageValue = salvage,
            UsefulLifeYears = request.UsefulLifeYears ?? item.UsefulLifeYears,
            Condition = request.Condition ?? AssetCondition.NEW,
            Status = AssetStatus.IN_STORE,
            Notes = request.Notes?.Trim()
        };

        dbContext.Assets.Add(asset);
        await dbContext.SaveChangesAsync(ct);

        await auditLogService.RecordAsync(actor, "ASSET_REGISTERED", "Asset", asset.Id,
            new { assetTag = asset.AssetTag, itemCode = item.ItemCode }, ct);

        return AssetMapper.ToAssetResponse(asset);
    }

    public async Task<AssetResponse> AssignAsync(long assetId, AssignAssetRequest request, CancellationToken ct = default)
    {
        var actor = await currentUserService.GetCurrentUserAsync(ct);
        if (actor.Role != Role.STORE_OFFICER)
        {
            throw new UnauthorizedActionException("Only the Store Officer may assign assets");
        }

        var asset = await FindEntityWithDetailsAsync(assetId, ct);
        if (asset.Status is not (AssetStatus.IN_STORE or AssetStatus.RETURNED))
        {
            throw new BusinessRuleException($"Asset {asset.AssetTag} cannot be assigned from status {asset.Status}");
        }

        var assignee = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == request.AssignedToUserId && u.Active, ct)
            ?? throw new ResourceNotFoundException("Active User", request.AssignedToUserId);
        var department = await dbContext.Departments.FirstOrDefaultAsync(d => d.Id == request.DepartmentId, ct)
            ?? throw new ResourceNotFoundException("Department", request.DepartmentId);

        AcademicStream? stream = null;
        if (request.StreamId.HasValue)
        {
            stream = await dbContext.Streams.FirstOrDefaultAsync(s => s.Id == request.StreamId.Value, ct)
                ?? throw new ResourceNotFoundException("Stream", request.StreamId.Value);
            if (stream.DepartmentId != department.Id)
            {
                throw new BusinessRuleException("Assigned stream does not belong to the specified department");
            }
        }

        var now = DateTimeOffset.UtcNow;
        var existingActive = await dbContext.AssetAssignments
            .Where(a => a.AssetId == asset.Id && a.Active)
            .ToListAsync(ct);
        foreach (var prev in existingActive)
        {
            prev.Active = false;
            prev.ReleasedAt = now;
        }

        dbContext.AssetAssignments.Add(new AssetAssignment
        {
            AssetId = asset.Id,
            Asset = asset,
            AssignedToUserId = assignee.Id,
            AssignedToUser = assignee,
            DepartmentId = department.Id,
            Department = department,
            StreamId = stream?.Id,
            Stream = stream,
            AssignedById = actor.Id,
            AssignedBy = actor,
            IssuingVoucherId = request.IssuingVoucherId,
            AssignedAt = now,
            ExpectedReturnDate = request.ExpectedReturnDate,
            Active = true,
            Notes = request.Notes?.Trim()
        });

        asset.Status = AssetStatus.ASSIGNED;
        asset.ShelfId = null;
        asset.Shelf = null;
        asset.CurrentHolderId = assignee.Id;
        asset.CurrentHolder = assignee;
        asset.CurrentDepartmentId = department.Id;
        asset.CurrentDepartment = department;
        asset.CurrentStreamId = stream?.Id;
        asset.CurrentStream = stream;

        notificationService.QueueForUser(
            assignee.Id,
            "Property Assigned",
            $"Asset {asset.AssetTag} ({asset.Item.Name}) has been assigned to you.",
            NotificationType.ASSET_EVENT,
            "Asset",
            asset.Id);

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(actor, "ASSET_ASSIGNED", "Asset", asset.Id,
            new { assignee = assignee.Username, department = department.Code }, ct);

        return AssetMapper.ToAssetResponse(asset);
    }

    public async Task<AssetTransferResponse> TransferAsync(
        long assetId,
        TransferAssetRequest request,
        CancellationToken ct = default)
    {
        var actor = await currentUserService.GetCurrentUserAsync(ct);
        if (actor.Role != Role.STORE_OFFICER)
        {
            throw new UnauthorizedActionException("Only the Store Officer may transfer property");
        }

        var asset = await FindEntityWithDetailsAsync(assetId, ct);
        if (asset.Status != AssetStatus.ASSIGNED)
        {
            throw new BusinessRuleException($"Only ASSIGNED assets can be transferred (current: {asset.Status})");
        }

        var toUser = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == request.ToUserId && u.Active, ct)
            ?? throw new ResourceNotFoundException("Active User", request.ToUserId);
        var toDept = await dbContext.Departments.FirstOrDefaultAsync(d => d.Id == request.ToDepartmentId, ct)
            ?? throw new ResourceNotFoundException("Department", request.ToDepartmentId);

        AcademicStream? toStream = null;
        if (request.ToStreamId.HasValue)
        {
            toStream = await dbContext.Streams.FirstOrDefaultAsync(s => s.Id == request.ToStreamId.Value, ct)
                ?? throw new ResourceNotFoundException("Stream", request.ToStreamId.Value);
            if (toStream.DepartmentId != toDept.Id)
            {
                throw new BusinessRuleException("Target stream does not belong to target department");
            }
        }

        var now = DateTimeOffset.UtcNow;
        var activeAssignments = await dbContext.AssetAssignments
            .Where(a => a.AssetId == asset.Id && a.Active)
            .ToListAsync(ct);
        foreach (var prev in activeAssignments)
        {
            prev.Active = false;
            prev.ReleasedAt = now;
        }

        var condition = request.ConditionAtTransfer ?? asset.Condition;
        var transfer = new AssetTransfer
        {
            AssetId = asset.Id,
            Asset = asset,
            FromUserId = asset.CurrentHolderId,
            FromUser = asset.CurrentHolder,
            FromDepartmentId = asset.CurrentDepartmentId,
            FromDepartment = asset.CurrentDepartment,
            ToUserId = toUser.Id,
            ToUser = toUser,
            ToDepartmentId = toDept.Id,
            ToDepartment = toDept,
            ToStreamId = toStream?.Id,
            ToStream = toStream,
            TransferredById = actor.Id,
            TransferredBy = actor,
            TransferDate = request.TransferDate ?? DateOnly.FromDateTime(DateTime.UtcNow),
            ConditionAtTransfer = condition,
            Reason = request.Reason.Trim()
        };
        dbContext.AssetTransfers.Add(transfer);

        dbContext.AssetAssignments.Add(new AssetAssignment
        {
            AssetId = asset.Id,
            Asset = asset,
            AssignedToUserId = toUser.Id,
            AssignedToUser = toUser,
            DepartmentId = toDept.Id,
            Department = toDept,
            StreamId = toStream?.Id,
            Stream = toStream,
            AssignedById = actor.Id,
            AssignedBy = actor,
            AssignedAt = now,
            Active = true,
            Notes = $"Transferred: {transfer.Reason}"
        });

        asset.CurrentHolderId = toUser.Id;
        asset.CurrentHolder = toUser;
        asset.CurrentDepartmentId = toDept.Id;
        asset.CurrentDepartment = toDept;
        asset.CurrentStreamId = toStream?.Id;
        asset.CurrentStream = toStream;
        asset.Condition = condition;

        notificationService.QueueForUser(
            toUser.Id,
            "Property Transferred to You",
            $"Asset {asset.AssetTag} ({asset.Item.Name}) was transferred to you.",
            NotificationType.ASSET_EVENT,
            "Asset",
            asset.Id);

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(actor, "ASSET_TRANSFERRED", "Asset", asset.Id,
            new { toUser = toUser.Username, toDepartment = toDept.Code }, ct);

        return AssetMapper.ToTransferResponse(transfer);
    }

    public async Task<PropertyConditionReportResponse> ReportConditionAsync(
        long assetId,
        ReportConditionRequest request,
        CancellationToken ct = default)
    {
        var actor = await currentUserService.GetCurrentUserAsync(ct);
        var asset = await FindEntityWithDetailsAsync(assetId, ct);

        if (actor.Role is Role.STREAM or Role.SHOP_ASSISTANT)
        {
            if (asset.CurrentHolderId != actor.Id && asset.CurrentStreamId != actor.StreamId)
            {
                throw new UnauthorizedActionException("Shop/Stream users may only report condition on assets assigned to them or their stream");
            }
        }
        else if (actor.Role == Role.DEPARTMENT_HEAD)
        {
            if (!actor.DepartmentId.HasValue || asset.CurrentDepartmentId != actor.DepartmentId.Value)
            {
                throw new UnauthorizedActionException("Department Head may only report condition on department assets");
            }
        }
        else if (actor.Role != Role.STORE_OFFICER)
        {
            throw new UnauthorizedActionException("Role is not permitted to submit property condition reports");
        }

        var report = new PropertyConditionReport
        {
            AssetId = asset.Id,
            Asset = asset,
            ReportedById = actor.Id,
            ReportedBy = actor,
            ReportedCondition = request.ReportedCondition,
            Description = request.Description.Trim(),
            EvidenceReference = request.EvidenceReference?.Trim(),
            Status = ConditionReportStatus.OPEN,
            ReportedAt = DateTimeOffset.UtcNow
        };

        dbContext.PropertyConditionReports.Add(report);
        asset.Condition = request.ReportedCondition;

        await notificationService.QueueForRoleAsync(
            Role.STORE_OFFICER,
            "Property Condition Reported",
            $"Asset {asset.AssetTag} condition reported as {request.ReportedCondition} by {actor.FullName}.",
            NotificationType.ASSET_EVENT,
            "Asset",
            asset.Id,
            ct);

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(actor, "PROPERTY_CONDITION_REPORTED", "PropertyConditionReport", report.Id,
            new { assetId = asset.Id, condition = report.ReportedCondition.ToString() }, ct);

        return AssetMapper.ToConditionReportResponse(report);
    }

    public async Task<AssetReturnResponse> ReturnAssetAsync(
        long assetId,
        ReturnAssetRequest request,
        CancellationToken ct = default)
    {
        var actor = await currentUserService.GetCurrentUserAsync(ct);
        if (actor.Role != Role.STORE_OFFICER)
        {
            throw new UnauthorizedActionException("Only the Store Officer may record property returns");
        }

        var asset = await FindEntityWithDetailsAsync(assetId, ct);
        if (asset.Status != AssetStatus.ASSIGNED)
        {
            throw new BusinessRuleException($"Only ASSIGNED assets can be returned (current: {asset.Status})");
        }

        var returnedBy = asset.CurrentHolder
            ?? throw new BusinessRuleException("Asset does not have a current holder to return from");

        Shelf? shelf = null;
        if (request.ShelfId.HasValue)
        {
            shelf = await dbContext.Shelves.FirstOrDefaultAsync(s => s.Id == request.ShelfId.Value, ct)
                ?? throw new ResourceNotFoundException("Shelf", request.ShelfId.Value);
            if (shelf.Status != ShelfStatus.ACTIVE)
            {
                throw new BusinessRuleException($"Return target shelf {shelf.ShelfCode} must be ACTIVE");
            }
        }

        var now = DateTimeOffset.UtcNow;
        var activeAssignments = await dbContext.AssetAssignments
            .Where(a => a.AssetId == asset.Id && a.Active)
            .ToListAsync(ct);
        foreach (var prev in activeAssignments)
        {
            prev.Active = false;
            prev.ReleasedAt = now;
        }

        var assetReturn = new AssetReturn
        {
            AssetId = asset.Id,
            Asset = asset,
            ReturnedById = returnedBy.Id,
            ReturnedBy = returnedBy,
            ReceivedById = actor.Id,
            ReceivedBy = actor,
            ReturnDate = request.ReturnDate ?? DateOnly.FromDateTime(DateTime.UtcNow),
            ReturnReason = request.ReturnReason?.Trim(),
            InspectionStatus = InspectionStatus.PENDING_INSPECTION
        };
        dbContext.AssetReturns.Add(assetReturn);

        asset.Status = AssetStatus.RETURNED;
        asset.CurrentHolderId = null;
        asset.CurrentHolder = null;
        asset.CurrentDepartmentId = null;
        asset.CurrentDepartment = null;
        asset.CurrentStreamId = null;
        asset.CurrentStream = null;
        asset.ShelfId = shelf?.Id;
        asset.Shelf = shelf;

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(actor, "ASSET_RETURNED", "AssetReturn", assetReturn.Id,
            new { assetTag = asset.AssetTag, returnedBy = returnedBy.Username }, ct);

        return AssetMapper.ToReturnResponse(assetReturn);
    }

    public async Task<AssetReturnResponse> InspectReturnAsync(
        long returnId,
        InspectAssetReturnRequest request,
        CancellationToken ct = default)
    {
        var actor = await currentUserService.GetCurrentUserAsync(ct);
        if (actor.Role != Role.STORE_OFFICER)
        {
            throw new UnauthorizedActionException("Only the Store Officer may inspect returned property");
        }

        var assetReturn = await dbContext.AssetReturns
            .Include(r => r.Asset).ThenInclude(a => a.Item)
            .Include(r => r.ReturnedBy)
            .Include(r => r.ReceivedBy)
            .FirstOrDefaultAsync(r => r.Id == returnId, ct)
            ?? throw new ResourceNotFoundException("AssetReturn", returnId);

        if (assetReturn.InspectionStatus != InspectionStatus.PENDING_INSPECTION)
        {
            throw new BusinessRuleException("This property return has already been inspected");
        }

        Shelf? shelf = null;
        if (request.ShelfId.HasValue)
        {
            shelf = await dbContext.Shelves.FirstOrDefaultAsync(s => s.Id == request.ShelfId.Value, ct)
                ?? throw new ResourceNotFoundException("Shelf", request.ShelfId.Value);
            if (shelf.Status != ShelfStatus.ACTIVE)
            {
                throw new BusinessRuleException($"Target shelf {shelf.ShelfCode} must be ACTIVE");
            }
            assetReturn.Asset.ShelfId = shelf.Id;
            assetReturn.Asset.Shelf = shelf;
        }

        assetReturn.InspectionStatus = InspectionStatus.INSPECTED;
        assetReturn.InspectedById = actor.Id;
        assetReturn.InspectedBy = actor;
        assetReturn.InspectedAt = DateTimeOffset.UtcNow;
        assetReturn.InspectedCondition = request.InspectedCondition;
        assetReturn.InspectionRemarks = request.InspectionRemarks?.Trim();
        assetReturn.CompensationRequired = request.CompensationRequired;

        assetReturn.Asset.Condition = request.InspectedCondition;
        assetReturn.Asset.Status = request.InspectedCondition switch
        {
            AssetCondition.LOST => AssetStatus.WRITTEN_OFF,
            AssetCondition.NEW or AssetCondition.GOOD or AssetCondition.FAIR => AssetStatus.IN_STORE,
            _ => AssetStatus.RETURNED
        };

        if (request.CompensationRequired)
        {
            await notificationService.QueueForRoleAsync(
                Role.FINANCE_OFFICER,
                "Return Inspection Flagged Compensation",
                $"Returned asset {assetReturn.Asset.AssetTag} requires compensation assessment.",
                NotificationType.ASSET_EVENT,
                "AssetReturn",
                assetReturn.Id,
                ct);
        }

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(actor, "ASSET_RETURN_INSPECTED", "AssetReturn", assetReturn.Id,
            new
            {
                condition = request.InspectedCondition.ToString(),
                compensationRequired = request.CompensationRequired
            }, ct);

        return AssetMapper.ToReturnResponse(assetReturn);
    }

    public async Task<AssetResponse> GetByIdAsync(long id, CancellationToken ct = default)
    {
        var asset = await FindEntityWithDetailsAsync(id, ct);
        EnforceReadAccess(asset);
        return AssetMapper.ToAssetResponse(asset);
    }

    public async Task<PageResponse<AssetResponse>> SearchAsync(
        AssetStatus? status,
        AssetCondition? condition,
        long? departmentId,
        string? search,
        int page,
        int size,
        CancellationToken ct = default)
    {
        var query = dbContext.Assets
            .AsNoTracking()
            .Include(a => a.Item)
            .Include(a => a.Shelf)
            .Include(a => a.CurrentHolder)
            .Include(a => a.CurrentDepartment)
            .Include(a => a.CurrentStream)
            .AsQueryable();

        if (currentUserService.UserRole is Role.STREAM or Role.SHOP_ASSISTANT)
        {
            var user = await currentUserService.GetCurrentUserAsync(ct);
            query = query.Where(a => a.CurrentHolderId == user.Id
                || (user.StreamId.HasValue && a.CurrentStreamId == user.StreamId.Value));
        }
        else if (currentUserService.UserRole == Role.DEPARTMENT_HEAD)
        {
            var deptId = currentUserService.DepartmentId
                ?? throw new UnauthorizedActionException("Department Head is not assigned to a department");
            query = query.Where(a => a.CurrentDepartmentId == deptId);
        }
        else if (departmentId.HasValue)
        {
            query = query.Where(a => a.CurrentDepartmentId == departmentId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(a => a.Status == status.Value);
        }
        if (condition.HasValue)
        {
            query = query.Where(a => a.Condition == condition.Value);
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(a =>
                a.AssetTag.ToLower().Contains(term)
                || (a.SerialNumber != null && a.SerialNumber.ToLower().Contains(term))
                || a.Item.Name.ToLower().Contains(term));
        }

        var total = await query.LongCountAsync(ct);
        var items = await query.OrderBy(a => a.AssetTag).Skip(page * size).Take(size).ToListAsync(ct);

        return PageResponse<AssetResponse>.From(items.Select(AssetMapper.ToAssetResponse).ToList(), page, size, total);
    }

    public async Task<Asset> FindEntityWithDetailsAsync(long id, CancellationToken ct = default) =>
        await dbContext.Assets
            .Include(a => a.Item)
            .Include(a => a.Shelf)
            .Include(a => a.CurrentHolder)
            .Include(a => a.CurrentDepartment)
            .Include(a => a.CurrentStream)
            .FirstOrDefaultAsync(a => a.Id == id, ct)
        ?? throw new ResourceNotFoundException("Asset", id);

    private void EnforceReadAccess(Asset asset)
    {
        switch (currentUserService.UserRole)
        {
            case Role.DEAN:
            case Role.FINANCE_OFFICER:
            case Role.STORE_OFFICER:
                return;
            case Role.DEPARTMENT_HEAD:
                if (currentUserService.DepartmentId != asset.CurrentDepartmentId)
                {
                    throw new UnauthorizedActionException("Department Head may only view property in their department");
                }
                return;
            case Role.STREAM:
            case Role.SHOP_ASSISTANT:
                var caller = dbContext.Users.AsNoTracking().FirstOrDefault(u => u.Id == currentUserService.UserId);
                if (asset.CurrentHolderId != currentUserService.UserId
                    && (caller?.StreamId is null || asset.CurrentStreamId != caller.StreamId))
                {
                    throw new UnauthorizedActionException("Stream users may only view property assigned to them or their stream");
                }
                return;
        }
    }
}
