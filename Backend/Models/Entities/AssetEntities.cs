using DbptcSpms.Api.Common;
using DbptcSpms.Api.Domain.Enums;

namespace DbptcSpms.Api.Domain.Entities;

public class Asset : BaseEntity
{
    public long Id { get; set; }
    public string AssetTag { get; set; } = string.Empty;
    public string? SerialNumber { get; set; }
    public long ItemId { get; set; }
    public Item Item { get; set; } = null!;
    public long? ReceivingItemId { get; set; }
    public GoodsReceivingItem? ReceivingItem { get; set; }
    public long? ShelfId { get; set; }
    public Shelf? Shelf { get; set; }
    public long? CurrentHolderId { get; set; }
    public User? CurrentHolder { get; set; }
    public long? CurrentDepartmentId { get; set; }
    public Department? CurrentDepartment { get; set; }
    public long? CurrentStreamId { get; set; }
    public AcademicStream? CurrentStream { get; set; }
    public DateOnly AcquisitionDate { get; set; }
    public decimal AcquisitionCost { get; set; }
    public decimal SalvageValue { get; set; }
    public int? UsefulLifeYears { get; set; }
    public AssetCondition Condition { get; set; } = AssetCondition.NEW;
    public AssetStatus Status { get; set; } = AssetStatus.IN_STORE;
    public string? Notes { get; set; }
}

public class AssetAssignment : BaseEntity
{
    public long Id { get; set; }
    public long AssetId { get; set; }
    public Asset Asset { get; set; } = null!;
    public long AssignedToUserId { get; set; }
    public User AssignedToUser { get; set; } = null!;
    public long DepartmentId { get; set; }
    public Department Department { get; set; } = null!;
    public long? StreamId { get; set; }
    public AcademicStream? Stream { get; set; }
    public long AssignedById { get; set; }
    public User AssignedBy { get; set; } = null!;
    public long? IssuingVoucherId { get; set; }
    public GoodsIssuingVoucher? IssuingVoucher { get; set; }
    public DateTimeOffset AssignedAt { get; set; }
    public DateOnly? ExpectedReturnDate { get; set; }
    public DateTimeOffset? ReleasedAt { get; set; }
    public bool Active { get; set; } = true;
    public string? Notes { get; set; }
}

public class AssetTransfer
{
    public long Id { get; set; }
    public long AssetId { get; set; }
    public Asset Asset { get; set; } = null!;
    public long? FromUserId { get; set; }
    public User? FromUser { get; set; }
    public long? FromDepartmentId { get; set; }
    public Department? FromDepartment { get; set; }
    public long ToUserId { get; set; }
    public User ToUser { get; set; } = null!;
    public long ToDepartmentId { get; set; }
    public Department ToDepartment { get; set; } = null!;
    public long? ToStreamId { get; set; }
    public AcademicStream? ToStream { get; set; }
    public long TransferredById { get; set; }
    public User TransferredBy { get; set; } = null!;
    public DateOnly TransferDate { get; set; }
    public AssetCondition ConditionAtTransfer { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class PropertyConditionReport : BaseEntity
{
    public long Id { get; set; }
    public long AssetId { get; set; }
    public Asset Asset { get; set; } = null!;
    public long ReportedById { get; set; }
    public User ReportedBy { get; set; } = null!;
    public AssetCondition ReportedCondition { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? EvidenceReference { get; set; }
    public ConditionReportStatus Status { get; set; } = ConditionReportStatus.OPEN;
    public long? ReviewedById { get; set; }
    public User? ReviewedBy { get; set; }
    public DateTimeOffset ReportedAt { get; set; }
}

public class AssetReturn : BaseEntity
{
    public long Id { get; set; }
    public long AssetId { get; set; }
    public Asset Asset { get; set; } = null!;
    public long ReturnedById { get; set; }
    public User ReturnedBy { get; set; } = null!;
    public long ReceivedById { get; set; }
    public User ReceivedBy { get; set; } = null!;
    public DateOnly ReturnDate { get; set; }
    public string? ReturnReason { get; set; }
    public InspectionStatus InspectionStatus { get; set; } = InspectionStatus.PENDING_INSPECTION;
    public long? InspectedById { get; set; }
    public User? InspectedBy { get; set; }
    public DateTimeOffset? InspectedAt { get; set; }
    public AssetCondition? InspectedCondition { get; set; }
    public string? InspectionRemarks { get; set; }
    public bool CompensationRequired { get; set; }
}

public class AssetMaintenance : BaseEntity
{
    public long Id { get; set; }
    public long AssetId { get; set; }
    public Asset Asset { get; set; } = null!;
    public long? ConditionReportId { get; set; }
    public PropertyConditionReport? ConditionReport { get; set; }
    public MaintenanceType MaintenanceType { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? VendorOrTechnician { get; set; }
    public decimal Cost { get; set; }
    public DateOnly? ScheduledDate { get; set; }
    public DateOnly? CompletedDate { get; set; }
    public MaintenanceStatus Status { get; set; } = MaintenanceStatus.SCHEDULED;
    public long RecordedById { get; set; }
    public User RecordedBy { get; set; } = null!;
}

public class DepreciationRecord
{
    public long Id { get; set; }
    public long AssetId { get; set; }
    public Asset Asset { get; set; } = null!;
    public int FiscalYear { get; set; }
    public DateOnly PeriodStart { get; set; }
    public DateOnly PeriodEnd { get; set; }
    public DepreciationMethod Method { get; set; }
    public decimal OpeningValue { get; set; }
    public decimal DepreciationAmount { get; set; }
    public decimal AccumulatedDepreciation { get; set; }
    public decimal ClosingBookValue { get; set; }
    public long RecordedById { get; set; }
    public User RecordedBy { get; set; } = null!;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class CompensationRecord : BaseEntity
{
    public long Id { get; set; }
    public long AssetId { get; set; }
    public Asset Asset { get; set; } = null!;
    public long? AssetReturnId { get; set; }
    public AssetReturn? AssetReturn { get; set; }
    public long ResponsibleUserId { get; set; }
    public User ResponsibleUser { get; set; } = null!;
    public CompensationReason Reason { get; set; }
    public decimal AssessedAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public CompensationStatus Status { get; set; } = CompensationStatus.ASSESSED;
    public long RecordedById { get; set; }
    public User RecordedBy { get; set; } = null!;
    public string? Notes { get; set; }
}

public class StockTakingSession : BaseEntity
{
    public long Id { get; set; }
    public string SessionCode { get; set; } = string.Empty;
    public int FiscalYear { get; set; }
    public DateOnly ScheduledDate { get; set; }
    public DateOnly? CompletedDate { get; set; }
    public long ConductedById { get; set; }
    public User ConductedBy { get; set; } = null!;
    public long? VerifiedById { get; set; }
    public User? VerifiedBy { get; set; }
    public StockTakingStatus Status { get; set; } = StockTakingStatus.PLANNED;
    public string? Remarks { get; set; }
    public ICollection<StockTakingItem> Items { get; set; } = new List<StockTakingItem>();
}

public class StockTakingItem
{
    public long Id { get; set; }
    public long SessionId { get; set; }
    public StockTakingSession Session { get; set; } = null!;
    public long ItemId { get; set; }
    public Item Item { get; set; } = null!;
    public long ShelfId { get; set; }
    public Shelf Shelf { get; set; } = null!;
    public decimal SystemQuantity { get; set; }
    public decimal CountedQuantity { get; set; }
    public decimal Variance { get; set; }
    public string? Remarks { get; set; }
}
