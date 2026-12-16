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

public sealed class AssetFinanceService(
    AppDbContext dbContext,
    AssetService assetService,
    CurrentUserService currentUserService,
    AuditLogService auditLogService,
    NotificationService notificationService,
    IOptions<PolicyOptions> policyOptions)
{
    public async Task<DepreciationRecordResponse> CalculateDepreciationAsync(
        CalculateDepreciationRequest request,
        CancellationToken ct = default)
    {
        var actor = await currentUserService.GetCurrentUserAsync(ct);
        if (actor.Role is not (Role.STORE_OFFICER or Role.FINANCE_OFFICER))
        {
            throw new UnauthorizedActionException("Only Store Officer or Finance Officer may record asset depreciation");
        }
        if (request.PeriodEnd < request.PeriodStart)
        {
            throw new BusinessRuleException("Period end date must be on or after period start date");
        }

        bool exists = await dbContext.DepreciationRecords.AnyAsync(d =>
            d.AssetId == request.AssetId
            && d.FiscalYear == request.FiscalYear
            && d.PeriodStart == request.PeriodStart
            && d.PeriodEnd == request.PeriodEnd, ct);
        if (exists)
        {
            throw new ConflictException("Depreciation record already exists for this asset and period");
        }

        var asset = await assetService.FindEntityWithDetailsAsync(request.AssetId, ct);
        var method = request.Method ?? (Enum.TryParse<DepreciationMethod>(policyOptions.Value.DefaultDepreciationMethod, true, out var parsed)
            ? parsed
            : DepreciationMethod.STRAIGHT_LINE);

        var latest = await dbContext.DepreciationRecords
            .AsNoTracking()
            .Where(d => d.AssetId == asset.Id)
            .OrderByDescending(d => d.PeriodEnd)
            .ThenByDescending(d => d.Id)
            .FirstOrDefaultAsync(ct);

        decimal openingValue = latest?.ClosingBookValue ?? asset.AcquisitionCost;
        decimal prevAccumulated = latest?.AccumulatedDepreciation ?? 0m;

        int days = request.PeriodEnd.DayNumber - request.PeriodStart.DayNumber + 1;
        decimal yearFraction = Math.Min(1m, days / 365m);

        decimal annualDepreciation;
        if (method == DepreciationMethod.STRAIGHT_LINE)
        {
            int lifeYears = asset.UsefulLifeYears ?? asset.Item.UsefulLifeYears
                ?? throw new BusinessRuleException("UsefulLifeYears must be configured on asset or item for straight-line depreciation");
            annualDepreciation = (asset.AcquisitionCost - asset.SalvageValue) / lifeYears;
        }
        else
        {
            decimal rate = asset.Item.DepreciationRate
                ?? (asset.UsefulLifeYears is > 0 ? 2m / asset.UsefulLifeYears.Value : 0m);
            if (rate <= 0m)
            {
                throw new BusinessRuleException("DepreciationRate or UsefulLifeYears must be configured for declining-balance depreciation");
            }
            annualDepreciation = openingValue * rate;
        }

        decimal rawDepreciation = decimal.Round(Math.Max(0m, annualDepreciation * yearFraction), 4, MidpointRounding.AwayFromZero);
        decimal maxAllowedDepreciation = Math.Max(0m, openingValue - asset.SalvageValue);
        decimal actualDepreciation = Math.Min(rawDepreciation, maxAllowedDepreciation);
        decimal closingValue = openingValue - actualDepreciation;

        var record = new DepreciationRecord
        {
            AssetId = asset.Id,
            Asset = asset,
            FiscalYear = request.FiscalYear,
            PeriodStart = request.PeriodStart,
            PeriodEnd = request.PeriodEnd,
            Method = method,
            OpeningValue = openingValue,
            DepreciationAmount = actualDepreciation,
            AccumulatedDepreciation = prevAccumulated + actualDepreciation,
            ClosingBookValue = closingValue,
            RecordedById = actor.Id,
            RecordedBy = actor
        };

        dbContext.DepreciationRecords.Add(record);
        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(actor, "ASSET_DEPRECIATION_RECORDED", "DepreciationRecord", record.Id,
            new { assetTag = asset.AssetTag, fiscalYear = record.FiscalYear, amount = record.DepreciationAmount }, ct);

        return AssetMapper.ToDepreciationResponse(record);
    }

    public async Task<IReadOnlyList<DepreciationRecordResponse>> GetDepreciationHistoryAsync(
        long assetId,
        CancellationToken ct = default)
    {
        await assetService.FindEntityWithDetailsAsync(assetId, ct);
        var records = await dbContext.DepreciationRecords
            .AsNoTracking()
            .Include(d => d.Asset)
            .Where(d => d.AssetId == assetId)
            .OrderBy(d => d.FiscalYear)
            .ThenBy(d => d.PeriodStart)
            .ToListAsync(ct);
        return records.Select(AssetMapper.ToDepreciationResponse).ToList();
    }

    public async Task<CompensationRecordResponse> AssessCompensationAsync(
        AssessCompensationRequest request,
        CancellationToken ct = default)
    {
        var actor = await currentUserService.GetCurrentUserAsync(ct);
        if (actor.Role is not (Role.STORE_OFFICER or Role.FINANCE_OFFICER))
        {
            throw new UnauthorizedActionException("Only Store Officer or Finance Officer may assess compensation");
        }

        var asset = await assetService.FindEntityWithDetailsAsync(request.AssetId, ct);
        var responsibleUser = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == request.ResponsibleUserId, ct)
            ?? throw new ResourceNotFoundException("User", request.ResponsibleUserId);

        if (request.AssetReturnId.HasValue)
        {
            var assetReturn = await dbContext.AssetReturns.FirstOrDefaultAsync(r => r.Id == request.AssetReturnId.Value, ct)
                ?? throw new ResourceNotFoundException("AssetReturn", request.AssetReturnId.Value);
            if (assetReturn.AssetId != asset.Id)
            {
                throw new BusinessRuleException("AssetReturn does not belong to the specified asset");
            }
        }

        var record = new CompensationRecord
        {
            AssetId = asset.Id,
            Asset = asset,
            AssetReturnId = request.AssetReturnId,
            ResponsibleUserId = responsibleUser.Id,
            ResponsibleUser = responsibleUser,
            Reason = request.Reason,
            AssessedAmount = request.AssessedAmount,
            PaidAmount = 0m,
            Status = CompensationStatus.ASSESSED,
            RecordedById = actor.Id,
            RecordedBy = actor,
            Notes = request.Notes?.Trim()
        };

        dbContext.CompensationRecords.Add(record);
        notificationService.QueueForUser(
            responsibleUser.Id,
            "Property Compensation Assessed",
            $"Compensation of {record.AssessedAmount} was assessed for asset {asset.AssetTag} ({record.Reason}).",
            NotificationType.ASSET_EVENT,
            "CompensationRecord",
            null);

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(actor, "COMPENSATION_ASSESSED", "CompensationRecord", record.Id,
            new { assetTag = asset.AssetTag, amount = record.AssessedAmount }, ct);

        return AssetMapper.ToCompensationResponse(record);
    }

    public async Task<CompensationRecordResponse> RecordPaymentAsync(
        long id,
        CompensationPaymentRequest request,
        CancellationToken ct = default)
    {
        var actor = await currentUserService.GetCurrentUserAsync(ct);
        if (actor.Role != Role.FINANCE_OFFICER)
        {
            throw new UnauthorizedActionException("Only the Finance Officer may record compensation payments");
        }

        var record = await dbContext.CompensationRecords
            .Include(c => c.Asset)
            .Include(c => c.ResponsibleUser)
            .FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new ResourceNotFoundException("CompensationRecord", id);

        if (record.Status is CompensationStatus.SETTLED or CompensationStatus.WAIVED)
        {
            throw new BusinessRuleException($"Cannot record payment on {record.Status} compensation record");
        }

        decimal remaining = record.AssessedAmount - record.PaidAmount;
        if (request.Amount > remaining)
        {
            throw new BusinessRuleException($"Payment amount ({request.Amount}) exceeds remaining balance ({remaining})");
        }

        record.PaidAmount += request.Amount;
        record.Status = record.PaidAmount >= record.AssessedAmount
            ? CompensationStatus.SETTLED
            : CompensationStatus.PARTIALLY_PAID;
        if (!string.IsNullOrWhiteSpace(request.Notes))
        {
            record.Notes = string.IsNullOrWhiteSpace(record.Notes)
                ? request.Notes.Trim()
                : $"{record.Notes} | Payment: {request.Notes.Trim()}";
        }

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(actor, "COMPENSATION_PAYMENT_RECORDED", "CompensationRecord", record.Id,
            new { paidAmount = request.Amount, status = record.Status.ToString() }, ct);

        return AssetMapper.ToCompensationResponse(record);
    }

    public async Task<CompensationRecordResponse> WaiveAsync(long id, string? notes, CancellationToken ct = default)
    {
        var dean = await currentUserService.GetCurrentUserAsync(ct);
        if (dean.Role != Role.DEAN)
        {
            throw new UnauthorizedActionException("Only the Dean may waive compensation liability");
        }

        var record = await dbContext.CompensationRecords
            .Include(c => c.Asset)
            .Include(c => c.ResponsibleUser)
            .FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new ResourceNotFoundException("CompensationRecord", id);

        if (record.Status is CompensationStatus.SETTLED or CompensationStatus.WAIVED)
        {
            throw new BusinessRuleException($"Compensation record is already {record.Status}");
        }

        record.Status = CompensationStatus.WAIVED;
        if (!string.IsNullOrWhiteSpace(notes))
        {
            record.Notes = string.IsNullOrWhiteSpace(record.Notes)
                ? $"Waived: {notes.Trim()}"
                : $"{record.Notes} | Waived: {notes.Trim()}";
        }

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(dean, "COMPENSATION_WAIVED", "CompensationRecord", record.Id, null, ct);

        return AssetMapper.ToCompensationResponse(record);
    }

    public async Task<PageResponse<CompensationRecordResponse>> SearchCompensationsAsync(
        CompensationStatus? status,
        int page,
        int size,
        CancellationToken ct = default)
    {
        var query = dbContext.CompensationRecords
            .AsNoTracking()
            .Include(c => c.Asset)
            .Include(c => c.ResponsibleUser)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(c => c.Status == status.Value);
        }

        var total = await query.LongCountAsync(ct);
        var items = await query.OrderByDescending(c => c.CreatedAt).Skip(page * size).Take(size).ToListAsync(ct);
        return PageResponse<CompensationRecordResponse>.From(
            items.Select(AssetMapper.ToCompensationResponse).ToList(), page, size, total);
    }

    public async Task<AssetValuationResponse> RecordValuationAsync(
        long assetId,
        CreateAssetValuationRequest request,
        CancellationToken ct = default)
    {
        var finance = await currentUserService.GetCurrentUserAsync(ct);
        if (finance.Role != Role.FINANCE_OFFICER)
        {
            throw new UnauthorizedActionException("Only the Finance Officer may manage asset valuations");
        }

        var asset = await assetService.FindEntityWithDetailsAsync(assetId, ct);
        var latestVal = await dbContext.AssetValuations
            .AsNoTracking()
            .Where(v => v.AssetId == assetId)
            .OrderByDescending(v => v.ValuationDate)
            .ThenByDescending(v => v.Id)
            .FirstOrDefaultAsync(ct);

        decimal previousValue = latestVal?.AssessedValue ?? asset.AcquisitionCost;
        var valuation = new AssetValuation
        {
            AssetId = asset.Id,
            Asset = asset,
            ValuationDate = request.ValuationDate,
            ValuationMethod = request.ValuationMethod.Trim(),
            PreviousValue = previousValue,
            AssessedValue = request.AssessedValue,
            ValuedById = finance.Id,
            ValuedBy = finance,
            Notes = request.Notes?.Trim()
        };

        dbContext.AssetValuations.Add(valuation);
        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(finance, "ASSET_VALUATION_RECORDED", "AssetValuation", valuation.Id,
            new { assetTag = asset.AssetTag, previousValue, assessedValue = valuation.AssessedValue }, ct);

        return ExpansionMapper.ToValuationResponse(valuation);
    }

    public async Task<IReadOnlyList<AssetValuationResponse>> GetValuationHistoryAsync(
        long assetId,
        CancellationToken ct = default)
    {
        await assetService.FindEntityWithDetailsAsync(assetId, ct);
        var valuations = await dbContext.AssetValuations
            .AsNoTracking()
            .Include(v => v.Asset)
            .Include(v => v.ValuedBy)
            .Where(v => v.AssetId == assetId)
            .OrderByDescending(v => v.ValuationDate)
            .ThenByDescending(v => v.Id)
            .ToListAsync(ct);
        return valuations.Select(ExpansionMapper.ToValuationResponse).ToList();
    }
}
