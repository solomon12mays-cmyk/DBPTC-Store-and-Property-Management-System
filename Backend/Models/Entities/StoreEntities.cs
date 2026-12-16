using DbptcSpms.Api.Common;
using DbptcSpms.Api.Domain.Enums;

namespace DbptcSpms.Api.Domain.Entities;

public class ItemCategory : BaseEntity
{
    public long Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public ItemType ItemType { get; set; }
    public string? Description { get; set; }
}

public class Item : BaseEntity
{
    public long Id { get; set; }
    public long CategoryId { get; set; }
    public ItemCategory Category { get; set; } = null!;
    public string ItemCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string UnitOfMeasure { get; set; } = string.Empty;
    public ItemType ItemType { get; set; }
    public decimal ReorderLevel { get; set; }
    public decimal? StandardUnitCost { get; set; }
    public decimal? DepreciationRate { get; set; }
    public int? UsefulLifeYears { get; set; }
    public bool Active { get; set; } = true;
}

public class Shelf : BaseEntity
{
    public long Id { get; set; }
    public string ShelfCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? Capacity { get; set; }
    public ShelfStatus Status { get; set; } = ShelfStatus.DRAFT;
    public long CreatedById { get; set; }
    public User CreatedBy { get; set; } = null!;
    public long? ReviewedById { get; set; }
    public User? ReviewedBy { get; set; }
    public string? ReviewComment { get; set; }
    public DateTimeOffset? SubmittedAt { get; set; }
    public DateTimeOffset? ReviewedAt { get; set; }
    public DateTimeOffset? ActivatedAt { get; set; }
}

public class ShelfApprovalHistory
{
    public long Id { get; set; }
    public long ShelfId { get; set; }
    public Shelf Shelf { get; set; } = null!;
    public ShelfStatus FromStatus { get; set; }
    public ShelfStatus ToStatus { get; set; }
    public ShelfAction Action { get; set; }
    public long ActorId { get; set; }
    public User Actor { get; set; } = null!;
    public string? Comment { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class InventoryStock : BaseEntity
{
    public long Id { get; set; }
    public long ItemId { get; set; }
    public Item Item { get; set; } = null!;
    public long ShelfId { get; set; }
    public Shelf Shelf { get; set; } = null!;
    public decimal QuantityOnHand { get; set; }
    public decimal ReservedQuantity { get; set; }
    public DateTimeOffset? LastReceivedAt { get; set; }
    public DateTimeOffset? LastIssuedAt { get; set; }
    public long Version { get; set; }
}

public class BinCardEntry
{
    public long Id { get; set; }
    public long ItemId { get; set; }
    public Item Item { get; set; } = null!;
    public long ShelfId { get; set; }
    public Shelf Shelf { get; set; } = null!;
    public DateOnly TransactionDate { get; set; }
    public LedgerReferenceType ReferenceType { get; set; }
    public long ReferenceId { get; set; }
    public string VoucherNumber { get; set; } = string.Empty;
    public decimal QuantityIn { get; set; }
    public decimal QuantityOut { get; set; }
    public decimal BalanceAfter { get; set; }
    public long RecordedById { get; set; }
    public User RecordedBy { get; set; } = null!;
    public string? Remarks { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class StockRecordCardEntry
{
    public long Id { get; set; }
    public long ItemId { get; set; }
    public Item Item { get; set; } = null!;
    public DateOnly TransactionDate { get; set; }
    public LedgerReferenceType ReferenceType { get; set; }
    public long ReferenceId { get; set; }
    public string VoucherNumber { get; set; } = string.Empty;
    public decimal QuantityIn { get; set; }
    public decimal QuantityOut { get; set; }
    public decimal UnitCost { get; set; }
    public decimal TotalCost { get; set; }
    public decimal BalanceQuantity { get; set; }
    public decimal BalanceValue { get; set; }
    public long RecordedById { get; set; }
    public User RecordedBy { get; set; } = null!;
    public string? Remarks { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class GoodsReceivingVoucher : BaseEntity
{
    public long Id { get; set; }
    public string VoucherNumber { get; set; } = string.Empty;
    public long? PurchaseRequisitionId { get; set; }
    public PurchaseRequisition? PurchaseRequisition { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public string? InvoiceNumber { get; set; }
    public string? DeliveryNoteNumber { get; set; }
    public DateOnly ReceivedDate { get; set; }
    public long ReceivedById { get; set; }
    public User ReceivedBy { get; set; } = null!;
    public VoucherStatus Status { get; set; } = VoucherStatus.POSTED;
    public decimal TotalAmount { get; set; }
    public string? Remarks { get; set; }
    public ICollection<GoodsReceivingItem> Items { get; set; } = new List<GoodsReceivingItem>();
}

public class GoodsReceivingItem
{
    public long Id { get; set; }
    public long VoucherId { get; set; }
    public GoodsReceivingVoucher Voucher { get; set; } = null!;
    public long ItemId { get; set; }
    public Item Item { get; set; } = null!;
    public long ShelfId { get; set; }
    public Shelf Shelf { get; set; } = null!;
    public decimal QuantityReceived { get; set; }
    public decimal UnitCost { get; set; }
    public decimal TotalCost { get; set; }
    public string? BatchNumber { get; set; }
    public DateOnly? ExpiryDate { get; set; }
    public string? Remarks { get; set; }
}

public class GoodsIssuingVoucher : BaseEntity
{
    public long Id { get; set; }
    public string VoucherNumber { get; set; } = string.Empty;
    public long RequisitionId { get; set; }
    public Requisition Requisition { get; set; } = null!;
    public long IssuedToUserId { get; set; }
    public User IssuedToUser { get; set; } = null!;
    public long DepartmentId { get; set; }
    public Department Department { get; set; } = null!;
    public long IssuedById { get; set; }
    public User IssuedBy { get; set; } = null!;
    public long AuthorizedById { get; set; }
    public User AuthorizedBy { get; set; } = null!;
    public DateOnly IssueDate { get; set; }
    public bool IsPartial { get; set; }
    public VoucherStatus Status { get; set; } = VoucherStatus.POSTED;
    public string? Remarks { get; set; }
    public ICollection<GoodsIssuingItem> Items { get; set; } = new List<GoodsIssuingItem>();
}

public class GoodsIssuingItem
{
    public long Id { get; set; }
    public long VoucherId { get; set; }
    public GoodsIssuingVoucher Voucher { get; set; } = null!;
    public long RequisitionItemId { get; set; }
    public RequisitionItem RequisitionItem { get; set; } = null!;
    public long ItemId { get; set; }
    public Item Item { get; set; } = null!;
    public long ShelfId { get; set; }
    public Shelf Shelf { get; set; } = null!;
    public decimal QuantityIssued { get; set; }
    public decimal UnitCost { get; set; }
    public decimal TotalCost { get; set; }
    public string? Remarks { get; set; }
}
