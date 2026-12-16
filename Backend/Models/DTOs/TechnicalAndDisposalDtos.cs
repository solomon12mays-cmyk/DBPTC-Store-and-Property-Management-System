using System.ComponentModel.DataAnnotations;
using DbptcSpms.Api.Domain.Enums;

namespace DbptcSpms.Api.DTOs;

public sealed record NewPurchaseInspectionRequest(
    long? PurchaseRequisitionId,
    long? GoodsReceivingVoucherId,
    long? ItemId,
    DateOnly? InspectionDate,
    [Required] bool SpecificationVerified,
    [Required] bool QualityPassed,
    [Required] TechnicalInspectionOutcome Outcome,
    [Required, MaxLength(2000)] string TechnicalReport);

public sealed record DamagedAssetEvaluationRequest(
    [Required] long AssetId,
    DateOnly? InspectionDate,
    [Required] bool Repairable,
    [Required] TechnicalInspectionOutcome Outcome,
    [Required, MaxLength(2000)] string TechnicalReport);

public sealed record TechnicalInspectionResponse(
    long Id,
    string InspectionNumber,
    TechnicalInspectionType InspectionType,
    long? PurchaseRequisitionId,
    long? GoodsReceivingVoucherId,
    long? ItemId,
    string? ItemCode,
    long? AssetId,
    string? AssetTag,
    long InspectedById,
    string InspectedByUsername,
    DateOnly InspectionDate,
    bool? SpecificationVerified,
    bool? QualityPassed,
    bool? Repairable,
    TechnicalInspectionOutcome Outcome,
    string TechnicalReport,
    DateTimeOffset CreatedAt);

public sealed record CreateDisposalRequest(
    [Required] long AssetId,
    long? TechnicalInspectionId,
    [Required] DisposalAction RecommendedAction,
    [MaxLength(2000)] string? TechnicalReportSummary);

public sealed record EvaluateDisposalRequest(
    long? TechnicalInspectionId,
    [Required] DisposalAction RecommendedAction,
    [Required, MaxLength(2000)] string TechnicalReportSummary);

public sealed record DisposalDecisionRequest(
    [Required] bool Approve,
    [MaxLength(1000)] string? Comment);

public sealed record DisposalRequestResponse(
    long Id,
    string DisposalNumber,
    long AssetId,
    string AssetTag,
    string AssetItemName,
    long? TechnicalInspectionId,
    long RequestedById,
    string RequestedByUsername,
    long? RecommendedById,
    string? RecommendedByUsername,
    DisposalAction RecommendedAction,
    string? TechnicalReportSummary,
    DisposalStatus Status,
    long? DecidedById,
    string? DecidedByUsername,
    string? DecisionComment,
    DateTimeOffset? DecidedAt,
    DateTimeOffset? ExecutedAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record UpdateProcurementDocsRequest(
    [Required, MaxLength(200)] string ProcurementDocReference,
    [MaxLength(1000)] string? ProcurementNotes);

public sealed record AuthorizeBudgetRequest(
    [Required, MaxLength(200)] string BudgetSource,
    [MaxLength(500)] string? Comment);

public sealed record DisposalReportResponse(
    int TotalRequests,
    int PendingApprovalCount,
    int ApprovedCount,
    int RejectedCount,
    int ExecutedCount,
    IReadOnlyList<DisposalRequestResponse> Requests);

public sealed record MonthlyConsumptionItemSummary(
    long ItemId,
    string ItemCode,
    string ItemName,
    string UnitOfMeasure,
    decimal PlannedQuantity,
    decimal IssuedQuantity,
    decimal CurrentStockOnHand);

public sealed record MonthlyConsumptionReportResponse(
    int Year,
    int Month,
    int PlansCount,
    decimal TotalPlannedQuantity,
    decimal TotalIssuedQuantity,
    IReadOnlyList<MonthlyConsumptionItemSummary> Items);
