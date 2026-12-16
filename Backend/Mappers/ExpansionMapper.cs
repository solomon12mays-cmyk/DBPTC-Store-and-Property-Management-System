using DbptcSpms.Api.Domain.Entities;
using DbptcSpms.Api.DTOs;

namespace DbptcSpms.Api.Mappers;

public static class ExpansionMapper
{
    public static WorkshopTransactionResponse ToWorkshopResponse(WorkshopTransaction w) => new(
        w.Id,
        w.TransactionNumber,
        w.DepartmentId,
        w.Department.Code,
        w.StreamId,
        w.Stream?.Code,
        w.ShopAssistantId,
        w.ShopAssistant.Username,
        w.BorrowerType,
        w.BorrowerName,
        w.BorrowerIdNumber,
        w.ItemId,
        w.Item.ItemCode,
        w.Item.Name,
        w.AssetId,
        w.Asset?.AssetTag,
        w.QuantityRequested,
        w.QuantityIssued,
        w.QuantityReturned,
        w.Status,
        w.IssuedAt,
        w.ExpectedReturnDate,
        w.ReturnedAt,
        w.DamageOrLossReported,
        w.DamageOrLossNotes,
        w.Remarks,
        w.CreatedAt);

    public static EmployeeClearanceResponse ToClearanceResponse(EmployeeClearance c) => new(
        c.Id,
        c.ClearanceNumber,
        c.EmployeeId,
        c.Employee.Username,
        c.Employee.FullName,
        c.DepartmentId,
        c.Department?.Code,
        c.VerifiedById,
        c.VerifiedBy.Username,
        c.Status,
        c.UnreturnedAssetsCount,
        c.UnsettledCompensationAmount,
        c.Remarks,
        c.ClearedAt,
        c.CreatedAt,
        c.UpdatedAt);

    public static AssetValuationResponse ToValuationResponse(AssetValuation v) => new(
        v.Id,
        v.AssetId,
        v.Asset.AssetTag,
        v.ValuationDate,
        v.ValuationMethod,
        v.PreviousValue,
        v.AssessedValue,
        v.ValuedById,
        v.ValuedBy.Username,
        v.Notes,
        v.CreatedAt);

    public static TechnicalInspectionResponse ToInspectionResponse(TechnicalInspection t) => new(
        t.Id,
        t.InspectionNumber,
        t.InspectionType,
        t.PurchaseRequisitionId,
        t.GoodsReceivingVoucherId,
        t.ItemId,
        t.Item?.ItemCode,
        t.AssetId,
        t.Asset?.AssetTag,
        t.InspectedById,
        t.InspectedBy.Username,
        t.InspectionDate,
        t.SpecificationVerified,
        t.QualityPassed,
        t.Repairable,
        t.Outcome,
        t.TechnicalReport,
        t.CreatedAt);

    public static DisposalRequestResponse ToDisposalResponse(DisposalRequest d) => new(
        d.Id,
        d.DisposalNumber,
        d.AssetId,
        d.Asset.AssetTag,
        d.Asset.Item.Name,
        d.TechnicalInspectionId,
        d.RequestedById,
        d.RequestedBy.Username,
        d.RecommendedById,
        d.RecommendedBy?.Username,
        d.RecommendedAction,
        d.TechnicalReportSummary,
        d.Status,
        d.DecidedById,
        d.DecidedBy?.Username,
        d.DecisionComment,
        d.DecidedAt,
        d.ExecutedAt,
        d.CreatedAt,
        d.UpdatedAt);
}
