using System.ComponentModel.DataAnnotations;
using DbptcSpms.Api.Domain.Enums;

namespace DbptcSpms.Api.DTOs;

public sealed record ItemCategoryRequest(
    [Required, MaxLength(30)] string Code,
    [Required, MaxLength(150)] string Name,
    [Required] ItemType ItemType,
    [MaxLength(500)] string? Description);

public sealed record ItemCategoryResponse(
    long Id,
    string Code,
    string Name,
    ItemType ItemType,
    string? Description,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record ItemRequest(
    [Required] long CategoryId,
    [Required, MaxLength(50)] string ItemCode,
    [Required, MaxLength(200)] string Name,
    [MaxLength(1000)] string? Description,
    [Required, MaxLength(40)] string UnitOfMeasure,
    [Required] ItemType ItemType,
    [Range(0, double.MaxValue)] decimal ReorderLevel,
    [Range(0, double.MaxValue)] decimal? StandardUnitCost,
    [Range(0, 1)] decimal? DepreciationRate,
    [Range(1, 100)] int? UsefulLifeYears,
    bool? Active);

public sealed record ItemResponse(
    long Id,
    long CategoryId,
    string CategoryCode,
    string CategoryName,
    string ItemCode,
    string Name,
    string? Description,
    string UnitOfMeasure,
    ItemType ItemType,
    decimal ReorderLevel,
    decimal? StandardUnitCost,
    decimal? DepreciationRate,
    int? UsefulLifeYears,
    bool Active,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record ShelfRequest(
    [Required, MaxLength(40)] string ShelfCode,
    [Required, MaxLength(150)] string Name,
    [Required, MaxLength(200)] string Location,
    [MaxLength(500)] string? Description,
    [Range(1, int.MaxValue)] int? Capacity);

public sealed record ShelfReviewRequest(
    [Required] ShelfReviewDecision Decision,
    [MaxLength(500)] string? Comment);

public enum ShelfReviewDecision
{
    APPROVE,
    REJECT,
    RETURN_FOR_CORRECTION
}

public sealed record ShelfApprovalHistoryResponse(
    long Id,
    ShelfStatus FromStatus,
    ShelfStatus ToStatus,
    ShelfAction Action,
    long ActorId,
    string ActorUsername,
    string? Comment,
    DateTimeOffset CreatedAt);

public sealed record ShelfResponse(
    long Id,
    string ShelfCode,
    string Name,
    string Location,
    string? Description,
    int? Capacity,
    ShelfStatus Status,
    long CreatedById,
    string CreatedByUsername,
    long? ReviewedById,
    string? ReviewedByUsername,
    string? ReviewComment,
    DateTimeOffset? SubmittedAt,
    DateTimeOffset? ReviewedAt,
    DateTimeOffset? ActivatedAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record InventoryStockResponse(
    long Id,
    long ItemId,
    string ItemCode,
    string ItemName,
    string UnitOfMeasure,
    long ShelfId,
    string ShelfCode,
    string ShelfName,
    decimal QuantityOnHand,
    decimal ReservedQuantity,
    decimal AvailableQuantity,
    decimal ReorderLevel,
    bool LowStock,
    DateTimeOffset? LastReceivedAt,
    DateTimeOffset? LastIssuedAt);

public sealed record BinCardEntryResponse(
    long Id,
    long ItemId,
    string ItemCode,
    long ShelfId,
    string ShelfCode,
    DateOnly TransactionDate,
    LedgerReferenceType ReferenceType,
    long ReferenceId,
    string VoucherNumber,
    decimal QuantityIn,
    decimal QuantityOut,
    decimal BalanceAfter,
    long RecordedById,
    string RecordedByUsername,
    string? Remarks,
    DateTimeOffset CreatedAt);

public sealed record StockRecordCardEntryResponse(
    long Id,
    long ItemId,
    string ItemCode,
    DateOnly TransactionDate,
    LedgerReferenceType ReferenceType,
    long ReferenceId,
    string VoucherNumber,
    decimal QuantityIn,
    decimal QuantityOut,
    decimal UnitCost,
    decimal TotalCost,
    decimal BalanceQuantity,
    decimal BalanceValue,
    long RecordedById,
    string RecordedByUsername,
    string? Remarks,
    DateTimeOffset CreatedAt);

public sealed record GoodsReceivingItemRequest(
    [Required] long ItemId,
    [Required] long ShelfId,
    [Range(0.0001, double.MaxValue)] decimal QuantityReceived,
    [Range(0, double.MaxValue)] decimal UnitCost,
    [MaxLength(80)] string? BatchNumber,
    DateOnly? ExpiryDate,
    [MaxLength(500)] string? Remarks);

public sealed record CreateGoodsReceivingRequest(
    [MaxLength(60)] string? VoucherNumber,
    long? PurchaseRequisitionId,
    [Required, MaxLength(200)] string SupplierName,
    [MaxLength(100)] string? InvoiceNumber,
    [MaxLength(100)] string? DeliveryNoteNumber,
    DateOnly? ReceivedDate,
    [MaxLength(500)] string? Remarks,
    [Required, MinLength(1)] IReadOnlyList<GoodsReceivingItemRequest> Items);

public sealed record GoodsReceivingItemResponse(
    long Id,
    long ItemId,
    string ItemCode,
    string ItemName,
    long ShelfId,
    string ShelfCode,
    decimal QuantityReceived,
    decimal UnitCost,
    decimal TotalCost,
    string? BatchNumber,
    DateOnly? ExpiryDate,
    string? Remarks);

public sealed record GoodsReceivingVoucherResponse(
    long Id,
    string VoucherNumber,
    long? PurchaseRequisitionId,
    string SupplierName,
    string? InvoiceNumber,
    string? DeliveryNoteNumber,
    DateOnly ReceivedDate,
    long ReceivedById,
    string ReceivedByUsername,
    VoucherStatus Status,
    decimal TotalAmount,
    string? Remarks,
    IReadOnlyList<GoodsReceivingItemResponse> Items,
    DateTimeOffset CreatedAt);

public sealed record GoodsIssuingItemRequest(
    [Required] long RequisitionItemId,
    [Required] long ShelfId,
    [Range(0.0001, double.MaxValue)] decimal QuantityIssued,
    [MaxLength(500)] string? Remarks);

public sealed record CreateGoodsIssuingRequest(
    [MaxLength(60)] string? VoucherNumber,
    [Required] long RequisitionId,
    long? IssuedToUserId,
    DateOnly? IssueDate,
    [MaxLength(500)] string? Remarks,
    [Required, MinLength(1)] IReadOnlyList<GoodsIssuingItemRequest> Items);

public sealed record GoodsIssuingItemResponse(
    long Id,
    long RequisitionItemId,
    long ItemId,
    string ItemCode,
    string ItemName,
    long ShelfId,
    string ShelfCode,
    decimal QuantityIssued,
    decimal UnitCost,
    decimal TotalCost,
    string? Remarks);

public sealed record GoodsIssuingVoucherResponse(
    long Id,
    string VoucherNumber,
    long RequisitionId,
    string RequisitionNumber,
    long IssuedToUserId,
    string IssuedToUsername,
    long DepartmentId,
    string DepartmentCode,
    long IssuedById,
    string IssuedByUsername,
    long AuthorizedById,
    string AuthorizedByUsername,
    DateOnly IssueDate,
    bool IsPartial,
    VoucherStatus Status,
    string? Remarks,
    IReadOnlyList<GoodsIssuingItemResponse> Items,
    DateTimeOffset CreatedAt);
