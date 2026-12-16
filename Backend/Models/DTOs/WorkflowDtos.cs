using System.ComponentModel.DataAnnotations;
using DbptcSpms.Api.Domain.Enums;

namespace DbptcSpms.Api.DTOs;

public sealed record RequisitionItemRequest(
    [Required] long ItemId,
    [Range(0.0001, double.MaxValue)] decimal RequestedQuantity,
    [MaxLength(500)] string? Remarks);

public sealed record CreateRequisitionRequest(
    [Required] RequisitionType RequisitionType,
    [Required, MaxLength(1000)] string Purpose,
    DateOnly? NeededByDate,
    bool SubmitImmediately,
    [Required, MinLength(1)] IReadOnlyList<RequisitionItemRequest> Items);

public sealed record UpdateRequisitionRequest(
    [Required] RequisitionType RequisitionType,
    [Required, MaxLength(1000)] string Purpose,
    DateOnly? NeededByDate,
    [Required, MinLength(1)] IReadOnlyList<RequisitionItemRequest> Items);

public sealed record ConsolidateRequisitionsRequest(
    [Required, MinLength(1)] IReadOnlyList<long> RequisitionIds,
    [Required, MaxLength(1000)] string Purpose,
    DateOnly? NeededByDate,
    IReadOnlyList<RequisitionItemQuantityAdjustment>? Adjustments,
    [MaxLength(1000)] string? Comment);

public sealed record RequisitionItemQuantityAdjustment(
    [Required] long ItemId,
    [Range(0.0001, double.MaxValue)] decimal ApprovedQuantity,
    [MaxLength(500)] string? Remarks);

public sealed record DepartmentReviewRequest(
    [Required] DepartmentReviewAction Action,
    IReadOnlyList<RequisitionItemQuantityAdjustment>? Adjustments,
    [MaxLength(1000)] string? Comment);

public enum DepartmentReviewAction
{
    FORWARD,
    RETURN_TO_STREAM,
    REJECT
}

public sealed record DeanRequisitionDecisionRequest(
    [Required] DeanDecision Action,
    IReadOnlyList<RequisitionItemQuantityAdjustment>? Adjustments,
    [MaxLength(1000)] string? Comment);

public enum DeanDecision
{
    APPROVE,
    REJECT
}

public sealed record WorkflowActionRequest(
    [MaxLength(1000)] string? Comment);

public sealed record RequisitionItemResponse(
    long Id,
    long ItemId,
    string ItemCode,
    string ItemName,
    string UnitOfMeasure,
    decimal RequestedQuantity,
    decimal? ApprovedQuantity,
    decimal IssuedQuantity,
    decimal OutstandingQuantity,
    AvailabilityStatus AvailabilityStatus,
    string? Remarks);

public sealed record RequisitionApprovalResponse(
    long Id,
    ApprovalStage Stage,
    ApprovalDecision Decision,
    long ActorId,
    string ActorUsername,
    Role ActorRole,
    string? Comment,
    DateTimeOffset DecidedAt);

public sealed record RequisitionResponse(
    long Id,
    string RequisitionNumber,
    RequisitionType RequisitionType,
    long DepartmentId,
    string DepartmentCode,
    string DepartmentName,
    long? StreamId,
    string? StreamCode,
    long RequestedById,
    string RequestedByUsername,
    long? ParentConsolidatedId,
    bool IsConsolidated,
    RequisitionStatus Status,
    string Purpose,
    DateOnly? NeededByDate,
    DateTimeOffset? SubmittedAt,
    IReadOnlyList<RequisitionItemResponse> Items,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record PurchaseRequisitionItemRequest(
    [Required] long ItemId,
    [Range(0.0001, double.MaxValue)] decimal RequestedQuantity,
    [Range(0, double.MaxValue)] decimal EstimatedUnitCost,
    [MaxLength(500)] string? Specifications);

public sealed record CreatePurchaseRequisitionRequest(
    long? SourceRequisitionId,
    [Required, MaxLength(1000)] string Justification,
    bool SubmitImmediately,
    [Required, MinLength(1)] IReadOnlyList<PurchaseRequisitionItemRequest> Items);

public sealed record PurchaseRequisitionDecisionRequest(
    [Required] DeanDecision Action,
    [MaxLength(500)] string? Comment);

public sealed record PurchaseRequisitionItemResponse(
    long Id,
    long ItemId,
    string ItemCode,
    string ItemName,
    string UnitOfMeasure,
    decimal RequestedQuantity,
    decimal ReceivedQuantity,
    decimal EstimatedUnitCost,
    string? Specifications);

public sealed record PurchaseRequisitionResponse(
    long Id,
    string PurchaseNumber,
    long? SourceRequisitionId,
    string? SourceRequisitionNumber,
    long PreparedById,
    string PreparedByUsername,
    long? ApprovedById,
    string? ApprovedByUsername,
    PurchaseRequisitionStatus Status,
    string Justification,
    decimal EstimatedTotal,
    string? DecisionComment,
    string? ProcurementDocReference,
    string? ProcurementNotes,
    string? BudgetSource,
    long? BudgetAuthorizedById,
    string? BudgetAuthorizedByUsername,
    DateTimeOffset? BudgetAuthorizedAt,
    DateTimeOffset? SubmittedAt,
    DateTimeOffset? DecidedAt,
    IReadOnlyList<PurchaseRequisitionItemResponse> Items,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record WorkflowStepConfigResponse(
    long Id,
    string WorkflowType,
    string StepKey,
    string StepName,
    int StepOrder,
    Role AssignedRole,
    bool Enabled,
    bool CanReject,
    bool RequiresComment,
    bool HasAvailabilityBranch,
    string? YesNextStepKey,
    string? NoNextStepKey,
    long? UpdatedById,
    string? UpdatedByUsername,
    DateTimeOffset UpdatedAt);

public sealed record WorkflowDefinitionResponse(
    string WorkflowType,
    IReadOnlyList<WorkflowStepConfigResponse> Steps);

public sealed record WorkflowStepUpdateItem(
    [Required, MaxLength(60)] string StepKey,
    [Required, MaxLength(150)] string StepName,
    [Range(1, 100)] int StepOrder,
    [Required] Role AssignedRole,
    bool Enabled,
    bool CanReject,
    bool RequiresComment,
    bool HasAvailabilityBranch,
    [MaxLength(60)] string? YesNextStepKey,
    [MaxLength(60)] string? NoNextStepKey);

public sealed record UpdateWorkflowConfigRequest(
    [Required, MinLength(1)] IReadOnlyList<WorkflowStepUpdateItem> Steps);
