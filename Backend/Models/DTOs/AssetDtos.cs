using System.ComponentModel.DataAnnotations;
using DbptcSpms.Api.Domain.Enums;

namespace DbptcSpms.Api.DTOs;

public sealed record RegisterAssetRequest(
    [MaxLength(60)] string? AssetTag,
    [MaxLength(100)] string? SerialNumber,
    [Required] long ItemId,
    long? ReceivingItemId,
    long? ShelfId,
    DateOnly? AcquisitionDate,
    [Range(0, double.MaxValue)] decimal AcquisitionCost,
    [Range(0, double.MaxValue)] decimal? SalvageValue,
    [Range(1, 100)] int? UsefulLifeYears,
    AssetCondition? Condition,
    [MaxLength(500)] string? Notes);

public sealed record AssignAssetRequest(
    [Required] long AssignedToUserId,
    [Required] long DepartmentId,
    long? StreamId,
    long? IssuingVoucherId,
    DateOnly? ExpectedReturnDate,
    [MaxLength(500)] string? Notes);

public sealed record TransferAssetRequest(
    [Required] long ToUserId,
    [Required] long ToDepartmentId,
    long? ToStreamId,
    DateOnly? TransferDate,
    AssetCondition? ConditionAtTransfer,
    [Required, MaxLength(500)] string Reason);

public sealed record ReportConditionRequest(
    [Required] AssetCondition ReportedCondition,
    [Required, MaxLength(1000)] string Description,
    [MaxLength(500)] string? EvidenceReference);

public sealed record ReturnAssetRequest(
    DateOnly? ReturnDate,
    long? ShelfId,
    [MaxLength(500)] string? ReturnReason);

public sealed record InspectAssetReturnRequest(
    [Required] AssetCondition InspectedCondition,
    [MaxLength(500)] string? InspectionRemarks,
    bool CompensationRequired,
    long? ShelfId);

public sealed record AssetResponse(
    long Id,
    string AssetTag,
    string? SerialNumber,
    long ItemId,
    string ItemCode,
    string ItemName,
    long? ShelfId,
    string? ShelfCode,
    long? CurrentHolderId,
    string? CurrentHolderUsername,
    long? CurrentDepartmentId,
    string? CurrentDepartmentCode,
    long? CurrentStreamId,
    string? CurrentStreamCode,
    DateOnly AcquisitionDate,
    decimal AcquisitionCost,
    decimal SalvageValue,
    int? UsefulLifeYears,
    AssetCondition Condition,
    AssetStatus Status,
    string? Notes,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record AssetTransferResponse(
    long Id,
    long AssetId,
    string AssetTag,
    long? FromUserId,
    string? FromUsername,
    long? FromDepartmentId,
    long ToUserId,
    string ToUsername,
    long ToDepartmentId,
    string ToDepartmentCode,
    DateOnly TransferDate,
    AssetCondition ConditionAtTransfer,
    string Reason,
    DateTimeOffset CreatedAt);

public sealed record PropertyConditionReportResponse(
    long Id,
    long AssetId,
    string AssetTag,
    long ReportedById,
    string ReportedByUsername,
    AssetCondition ReportedCondition,
    string Description,
    string? EvidenceReference,
    ConditionReportStatus Status,
    DateTimeOffset ReportedAt);

public sealed record AssetReturnResponse(
    long Id,
    long AssetId,
    string AssetTag,
    long ReturnedById,
    string ReturnedByUsername,
    long ReceivedById,
    string ReceivedByUsername,
    DateOnly ReturnDate,
    string? ReturnReason,
    InspectionStatus InspectionStatus,
    long? InspectedById,
    string? InspectedByUsername,
    DateTimeOffset? InspectedAt,
    AssetCondition? InspectedCondition,
    string? InspectionRemarks,
    bool CompensationRequired);

public sealed record CreateMaintenanceRequest(
    [Required] long AssetId,
    long? ConditionReportId,
    [Required] MaintenanceType MaintenanceType,
    [Required, MaxLength(1000)] string Description,
    [MaxLength(200)] string? VendorOrTechnician,
    [Range(0, double.MaxValue)] decimal Cost,
    DateOnly? ScheduledDate,
    bool StartImmediately);

public sealed record CompleteMaintenanceRequest(
    [Range(0, double.MaxValue)] decimal? FinalCost,
    DateOnly? CompletedDate,
    AssetCondition? PostMaintenanceCondition);

public sealed record MaintenanceResponse(
    long Id,
    long AssetId,
    string AssetTag,
    long? ConditionReportId,
    MaintenanceType MaintenanceType,
    string Description,
    string? VendorOrTechnician,
    decimal Cost,
    DateOnly? ScheduledDate,
    DateOnly? CompletedDate,
    MaintenanceStatus Status,
    long RecordedById,
    string RecordedByUsername,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record CalculateDepreciationRequest(
    [Required] long AssetId,
    [Range(2000, 2100)] int FiscalYear,
    [Required] DateOnly PeriodStart,
    [Required] DateOnly PeriodEnd,
    DepreciationMethod? Method);

public sealed record DepreciationRecordResponse(
    long Id,
    long AssetId,
    string AssetTag,
    int FiscalYear,
    DateOnly PeriodStart,
    DateOnly PeriodEnd,
    DepreciationMethod Method,
    decimal OpeningValue,
    decimal DepreciationAmount,
    decimal AccumulatedDepreciation,
    decimal ClosingBookValue,
    DateTimeOffset CreatedAt);

public sealed record AssessCompensationRequest(
    [Required] long AssetId,
    long? AssetReturnId,
    [Required] long ResponsibleUserId,
    [Required] CompensationReason Reason,
    [Range(0.01, double.MaxValue)] decimal AssessedAmount,
    [MaxLength(500)] string? Notes);

public sealed record CompensationPaymentRequest(
    [Range(0.01, double.MaxValue)] decimal Amount,
    [MaxLength(500)] string? Notes);

public sealed record CompensationRecordResponse(
    long Id,
    long AssetId,
    string AssetTag,
    long? AssetReturnId,
    long ResponsibleUserId,
    string ResponsibleUsername,
    CompensationReason Reason,
    decimal AssessedAmount,
    decimal PaidAmount,
    CompensationStatus Status,
    string? Notes,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record CreateStockTakingSessionRequest(
    [Range(2000, 2100)] int FiscalYear,
    DateOnly? ScheduledDate,
    [MaxLength(500)] string? Remarks);

public sealed record StockTakingCountLineRequest(
    [Required] long ItemId,
    [Required] long ShelfId,
    [Range(0, double.MaxValue)] decimal CountedQuantity,
    [MaxLength(500)] string? Remarks);

public sealed record RecordStockTakingCountsRequest(
    [Required, MinLength(1)] IReadOnlyList<StockTakingCountLineRequest> Items);

public sealed record ApproveStockTakingRequest(
    bool ApplyInventoryAdjustments,
    [MaxLength(500)] string? Remarks);

public sealed record StockTakingItemResponse(
    long Id,
    long ItemId,
    string ItemCode,
    string ItemName,
    long ShelfId,
    string ShelfCode,
    decimal SystemQuantity,
    decimal CountedQuantity,
    decimal Variance,
    string? Remarks);

public sealed record StockTakingSessionResponse(
    long Id,
    string SessionCode,
    int FiscalYear,
    DateOnly ScheduledDate,
    DateOnly? CompletedDate,
    long ConductedById,
    string ConductedByUsername,
    long? VerifiedById,
    string? VerifiedByUsername,
    StockTakingStatus Status,
    string? Remarks,
    IReadOnlyList<StockTakingItemResponse> Items,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
