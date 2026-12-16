using DbptcSpms.Api.Common;
using DbptcSpms.Api.Domain.Enums;

namespace DbptcSpms.Api.Domain.Entities;

public class TechnicalInspection : BaseEntity
{
    public long Id { get; set; }
    public string InspectionNumber { get; set; } = string.Empty;
    public TechnicalInspectionType InspectionType { get; set; }
    public long? PurchaseRequisitionId { get; set; }
    public PurchaseRequisition? PurchaseRequisition { get; set; }
    public long? GoodsReceivingVoucherId { get; set; }
    public GoodsReceivingVoucher? GoodsReceivingVoucher { get; set; }
    public long? ItemId { get; set; }
    public Item? Item { get; set; }
    public long? AssetId { get; set; }
    public Asset? Asset { get; set; }
    public long InspectedById { get; set; }
    public User InspectedBy { get; set; } = null!;
    public DateOnly InspectionDate { get; set; }
    public bool? SpecificationVerified { get; set; }
    public bool? QualityPassed { get; set; }
    public bool? Repairable { get; set; }
    public TechnicalInspectionOutcome Outcome { get; set; }
    public string TechnicalReport { get; set; } = string.Empty;
}

public class DisposalRequest : BaseEntity
{
    public long Id { get; set; }
    public string DisposalNumber { get; set; } = string.Empty;
    public long AssetId { get; set; }
    public Asset Asset { get; set; } = null!;
    public long? TechnicalInspectionId { get; set; }
    public TechnicalInspection? TechnicalInspection { get; set; }
    public long RequestedById { get; set; }
    public User RequestedBy { get; set; } = null!;
    public long? RecommendedById { get; set; }
    public User? RecommendedBy { get; set; }
    public DisposalAction RecommendedAction { get; set; }
    public string? TechnicalReportSummary { get; set; }
    public DisposalStatus Status { get; set; } = DisposalStatus.REQUESTED;
    public long? DecidedById { get; set; }
    public User? DecidedBy { get; set; }
    public string? DecisionComment { get; set; }
    public DateTimeOffset? DecidedAt { get; set; }
    public DateTimeOffset? ExecutedAt { get; set; }
}
