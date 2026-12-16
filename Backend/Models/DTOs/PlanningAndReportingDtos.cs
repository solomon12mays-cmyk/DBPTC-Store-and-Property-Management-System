using System.ComponentModel.DataAnnotations;
using DbptcSpms.Api.Domain.Enums;

namespace DbptcSpms.Api.DTOs;

public sealed record AllocationStandardRequest(
    [Required] long ItemId,
    [Range(0.0001, double.MaxValue)] decimal QuantityPerStaff,
    [Required] DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    bool? Active);

public sealed record AllocationStandardResponse(
    long Id,
    long ItemId,
    string ItemCode,
    string ItemName,
    string UnitOfMeasure,
    decimal QuantityPerStaff,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    bool Active,
    long ConfiguredById,
    string ConfiguredByUsername,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record CalculateMonthlyPlanRequest(
    [Range(2000, 2100)] int PlanYear,
    [Range(1, 12)] int PlanMonth,
    [Required] long DepartmentId);

public sealed record PlanItemAdjustment(
    [Required] long ItemId,
    [Range(0, double.MaxValue)] decimal ApprovedQuantity);

public sealed record AuthorizeMonthlyPlanRequest(
    IReadOnlyList<PlanItemAdjustment>? Adjustments);

public sealed record MonthlyConsumablePlanItemResponse(
    long Id,
    long ItemId,
    string ItemCode,
    string ItemName,
    string UnitOfMeasure,
    decimal AllocationPerPerson,
    decimal CalculatedQuantity,
    decimal? ApprovedQuantity,
    decimal IssuedQuantity,
    long? LinkedRequisitionId);

public sealed record MonthlyConsumablePlanResponse(
    long Id,
    string PlanCode,
    int PlanYear,
    int PlanMonth,
    long DepartmentId,
    string DepartmentCode,
    string DepartmentName,
    int StaffCountSnapshot,
    MonthlyPlanStatus Status,
    long GeneratedById,
    string GeneratedByUsername,
    long? AuthorizedById,
    string? AuthorizedByUsername,
    IReadOnlyList<MonthlyConsumablePlanItemResponse> Items,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record NotificationResponse(
    long Id,
    string Title,
    string Message,
    NotificationType NotificationType,
    string? ReferenceType,
    long? ReferenceId,
    bool IsRead,
    DateTimeOffset? ReadAt,
    DateTimeOffset CreatedAt);

public sealed record UnreadCountResponse(long UnreadCount);

public sealed record AuditLogResponse(
    long Id,
    long? ActorId,
    string? ActorUsername,
    Role? ActorRole,
    string Action,
    string EntityType,
    long? EntityId,
    string? DetailsJson,
    string? IpAddress,
    DateTimeOffset CreatedAt);

public sealed record DashboardSummaryResponse(
    int ActiveShelvesCount,
    int PendingShelvesCount,
    int TotalActiveItems,
    int LowStockItemsCount,
    int PendingRequisitionsCount,
    int AuthorizedRequisitionsCount,
    int TotalAssetsCount,
    int AssetsInMaintenanceCount,
    int OpenConditionReportsCount,
    long UnreadNotificationsCount);

public sealed record StoreInventoryReportItem(
    long ItemId,
    string ItemCode,
    string ItemName,
    ItemType ItemType,
    string UnitOfMeasure,
    decimal TotalQuantityOnHand,
    decimal ReorderLevel,
    bool LowStock,
    decimal ValuationAmount);

public sealed record StoreInventoryReportResponse(
    int TotalDistinctItems,
    int LowStockCount,
    decimal TotalInventoryValuation,
    IReadOnlyList<StoreInventoryReportItem> Items);

public sealed record FinancialReportResponse(
    DateOnly? FromDate,
    DateOnly? ToDate,
    int FiscalYear,
    int Model19VouchersCount,
    decimal TotalReceivedValue,
    int PurchaseRequisitionsCount,
    decimal TotalEstimatedPurchases,
    decimal TotalCompensationAssessed,
    decimal TotalCompensationPaid,
    decimal TotalDepreciationForFiscalYear);

public sealed record DepartmentPropertyReportResponse(
    long DepartmentId,
    string DepartmentCode,
    string DepartmentName,
    int StaffCount,
    int TotalAssignedAssets,
    int DamagedOrUnserviceableAssets,
    int OpenConditionReports,
    int TotalRequisitions,
    int FulfilledRequisitions,
    IReadOnlyList<AssetResponse> AssignedAssets);
