using DbptcSpms.Api.Domain.Entities;
using DbptcSpms.Api.DTOs;

namespace DbptcSpms.Api.Mappers;

public static class StoreMapper
{
    public static ItemCategoryResponse ToCategoryResponse(ItemCategory c) => new(
        c.Id, c.Code, c.Name, c.ItemType, c.Description, c.CreatedAt, c.UpdatedAt);

    public static ItemResponse ToItemResponse(Item i) => new(
        i.Id,
        i.CategoryId,
        i.Category.Code,
        i.Category.Name,
        i.ItemCode,
        i.Name,
        i.Description,
        i.UnitOfMeasure,
        i.ItemType,
        i.ReorderLevel,
        i.StandardUnitCost,
        i.DepreciationRate,
        i.UsefulLifeYears,
        i.Active,
        i.CreatedAt,
        i.UpdatedAt);

    public static ShelfResponse ToShelfResponse(Shelf s) => new(
        s.Id,
        s.ShelfCode,
        s.Name,
        s.Location,
        s.Description,
        s.Capacity,
        s.Status,
        s.CreatedById,
        s.CreatedBy.Username,
        s.ReviewedById,
        s.ReviewedBy?.Username,
        s.ReviewComment,
        s.SubmittedAt,
        s.ReviewedAt,
        s.ActivatedAt,
        s.CreatedAt,
        s.UpdatedAt);

    public static ShelfApprovalHistoryResponse ToShelfHistoryResponse(ShelfApprovalHistory h) => new(
        h.Id,
        h.FromStatus,
        h.ToStatus,
        h.Action,
        h.ActorId,
        h.Actor.Username,
        h.Comment,
        h.CreatedAt);

    public static InventoryStockResponse ToInventoryResponse(InventoryStock s)
    {
        var available = s.QuantityOnHand - s.ReservedQuantity;
        return new InventoryStockResponse(
            s.Id,
            s.ItemId,
            s.Item.ItemCode,
            s.Item.Name,
            s.Item.UnitOfMeasure,
            s.ShelfId,
            s.Shelf.ShelfCode,
            s.Shelf.Name,
            s.QuantityOnHand,
            s.ReservedQuantity,
            available,
            s.Item.ReorderLevel,
            s.QuantityOnHand <= s.Item.ReorderLevel,
            s.LastReceivedAt,
            s.LastIssuedAt);
    }

    public static BinCardEntryResponse ToBinCardResponse(BinCardEntry b) => new(
        b.Id,
        b.ItemId,
        b.Item.ItemCode,
        b.ShelfId,
        b.Shelf.ShelfCode,
        b.TransactionDate,
        b.ReferenceType,
        b.ReferenceId,
        b.VoucherNumber,
        b.QuantityIn,
        b.QuantityOut,
        b.BalanceAfter,
        b.RecordedById,
        b.RecordedBy.Username,
        b.Remarks,
        b.CreatedAt);

    public static StockRecordCardEntryResponse ToStockCardResponse(StockRecordCardEntry s) => new(
        s.Id,
        s.ItemId,
        s.Item.ItemCode,
        s.TransactionDate,
        s.ReferenceType,
        s.ReferenceId,
        s.VoucherNumber,
        s.QuantityIn,
        s.QuantityOut,
        s.UnitCost,
        s.TotalCost,
        s.BalanceQuantity,
        s.BalanceValue,
        s.RecordedById,
        s.RecordedBy.Username,
        s.Remarks,
        s.CreatedAt);

    public static GoodsReceivingVoucherResponse ToReceivingVoucherResponse(GoodsReceivingVoucher v) => new(
        v.Id,
        v.VoucherNumber,
        v.PurchaseRequisitionId,
        v.SupplierName,
        v.InvoiceNumber,
        v.DeliveryNoteNumber,
        v.ReceivedDate,
        v.ReceivedById,
        v.ReceivedBy.Username,
        v.Status,
        v.TotalAmount,
        v.Remarks,
        v.Items.Select(i => new GoodsReceivingItemResponse(
            i.Id,
            i.ItemId,
            i.Item.ItemCode,
            i.Item.Name,
            i.ShelfId,
            i.Shelf.ShelfCode,
            i.QuantityReceived,
            i.UnitCost,
            i.TotalCost,
            i.BatchNumber,
            i.ExpiryDate,
            i.Remarks)).ToList(),
        v.CreatedAt);

    public static GoodsIssuingVoucherResponse ToIssuingVoucherResponse(GoodsIssuingVoucher v) => new(
        v.Id,
        v.VoucherNumber,
        v.RequisitionId,
        v.Requisition.RequisitionNumber,
        v.IssuedToUserId,
        v.IssuedToUser.Username,
        v.DepartmentId,
        v.Department.Code,
        v.IssuedById,
        v.IssuedBy.Username,
        v.AuthorizedById,
        v.AuthorizedBy.Username,
        v.IssueDate,
        v.IsPartial,
        v.Status,
        v.Remarks,
        v.Items.Select(i => new GoodsIssuingItemResponse(
            i.Id,
            i.RequisitionItemId,
            i.ItemId,
            i.Item.ItemCode,
            i.Item.Name,
            i.ShelfId,
            i.Shelf.ShelfCode,
            i.QuantityIssued,
            i.UnitCost,
            i.TotalCost,
            i.Remarks)).ToList(),
        v.CreatedAt);
}
