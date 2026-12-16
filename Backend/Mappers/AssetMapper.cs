using DbptcSpms.Api.Domain.Entities;
using DbptcSpms.Api.DTOs;

namespace DbptcSpms.Api.Mappers;

public static class AssetMapper
{
    public static AssetResponse ToAssetResponse(Asset a) => new(
        a.Id,
        a.AssetTag,
        a.SerialNumber,
        a.ItemId,
        a.Item.ItemCode,
        a.Item.Name,
        a.ShelfId,
        a.Shelf?.ShelfCode,
        a.CurrentHolderId,
        a.CurrentHolder?.Username,
        a.CurrentDepartmentId,
        a.CurrentDepartment?.Code,
        a.CurrentStreamId,
        a.CurrentStream?.Code,
        a.AcquisitionDate,
        a.AcquisitionCost,
        a.SalvageValue,
        a.UsefulLifeYears,
        a.Condition,
        a.Status,
        a.Notes,
        a.CreatedAt,
        a.UpdatedAt);

    public static AssetTransferResponse ToTransferResponse(AssetTransfer t) => new(
        t.Id,
        t.AssetId,
        t.Asset.AssetTag,
        t.FromUserId,
        t.FromUser?.Username,
        t.FromDepartmentId,
        t.ToUserId,
        t.ToUser.Username,
        t.ToDepartmentId,
        t.ToDepartment.Code,
        t.TransferDate,
        t.ConditionAtTransfer,
        t.Reason,
        t.CreatedAt);

    public static PropertyConditionReportResponse ToConditionReportResponse(PropertyConditionReport r) => new(
        r.Id,
        r.AssetId,
        r.Asset.AssetTag,
        r.ReportedById,
        r.ReportedBy.Username,
        r.ReportedCondition,
        r.Description,
        r.EvidenceReference,
        r.Status,
        r.ReportedAt);

    public static AssetReturnResponse ToReturnResponse(AssetReturn r) => new(
        r.Id,
        r.AssetId,
        r.Asset.AssetTag,
        r.ReturnedById,
        r.ReturnedBy.Username,
        r.ReceivedById,
        r.ReceivedBy.Username,
        r.ReturnDate,
        r.ReturnReason,
        r.InspectionStatus,
        r.InspectedById,
        r.InspectedBy?.Username,
        r.InspectedAt,
        r.InspectedCondition,
        r.InspectionRemarks,
        r.CompensationRequired);

    public static MaintenanceResponse ToMaintenanceResponse(AssetMaintenance m) => new(
        m.Id,
        m.AssetId,
        m.Asset.AssetTag,
        m.ConditionReportId,
        m.MaintenanceType,
        m.Description,
        m.VendorOrTechnician,
        m.Cost,
        m.ScheduledDate,
        m.CompletedDate,
        m.Status,
        m.RecordedById,
        m.RecordedBy.Username,
        m.CreatedAt,
        m.UpdatedAt);

    public static DepreciationRecordResponse ToDepreciationResponse(DepreciationRecord d) => new(
        d.Id,
        d.AssetId,
        d.Asset.AssetTag,
        d.FiscalYear,
        d.PeriodStart,
        d.PeriodEnd,
        d.Method,
        d.OpeningValue,
        d.DepreciationAmount,
        d.AccumulatedDepreciation,
        d.ClosingBookValue,
        d.CreatedAt);

    public static CompensationRecordResponse ToCompensationResponse(CompensationRecord c) => new(
        c.Id,
        c.AssetId,
        c.Asset.AssetTag,
        c.AssetReturnId,
        c.ResponsibleUserId,
        c.ResponsibleUser.Username,
        c.Reason,
        c.AssessedAmount,
        c.PaidAmount,
        c.Status,
        c.Notes,
        c.CreatedAt,
        c.UpdatedAt);

    public static StockTakingSessionResponse ToStockTakingResponse(StockTakingSession s) => new(
        s.Id,
        s.SessionCode,
        s.FiscalYear,
        s.ScheduledDate,
        s.CompletedDate,
        s.ConductedById,
        s.ConductedBy.Username,
        s.VerifiedById,
        s.VerifiedBy?.Username,
        s.Status,
        s.Remarks,
        s.Items.Select(i => new StockTakingItemResponse(
            i.Id,
            i.ItemId,
            i.Item.ItemCode,
            i.Item.Name,
            i.ShelfId,
            i.Shelf.ShelfCode,
            i.SystemQuantity,
            i.CountedQuantity,
            i.Variance,
            i.Remarks)).ToList(),
        s.CreatedAt,
        s.UpdatedAt);
}
