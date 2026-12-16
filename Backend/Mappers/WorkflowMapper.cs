using DbptcSpms.Api.Domain.Entities;
using DbptcSpms.Api.DTOs;

namespace DbptcSpms.Api.Mappers;

public static class WorkflowMapper
{
    public static RequisitionResponse ToRequisitionResponse(Requisition r) => new(
        r.Id,
        r.RequisitionNumber,
        r.RequisitionType,
        r.DepartmentId,
        r.Department.Code,
        r.Department.Name,
        r.StreamId,
        r.Stream?.Code,
        r.RequestedById,
        r.RequestedBy.Username,
        r.ParentConsolidatedId,
        r.IsConsolidated,
        r.Status,
        r.Purpose,
        r.NeededByDate,
        r.SubmittedAt,
        r.Items.Select(i => new RequisitionItemResponse(
            i.Id,
            i.ItemId,
            i.Item.ItemCode,
            i.Item.Name,
            i.Item.UnitOfMeasure,
            i.RequestedQuantity,
            i.ApprovedQuantity,
            i.IssuedQuantity,
            i.OutstandingQuantity,
            i.AvailabilityStatus,
            i.Remarks)).ToList(),
        r.CreatedAt,
        r.UpdatedAt);

    public static RequisitionApprovalResponse ToApprovalResponse(RequisitionApproval a) => new(
        a.Id,
        a.Stage,
        a.Decision,
        a.ActorId,
        a.Actor.Username,
        a.ActorRole,
        a.Comment,
        a.DecidedAt);

    public static PurchaseRequisitionResponse ToPurchaseResponse(PurchaseRequisition p) => new(
        p.Id,
        p.PurchaseNumber,
        p.SourceRequisitionId,
        p.SourceRequisition?.RequisitionNumber,
        p.PreparedById,
        p.PreparedBy.Username,
        p.ApprovedById,
        p.ApprovedBy?.Username,
        p.Status,
        p.Justification,
        p.EstimatedTotal,
        p.DecisionComment,
        p.ProcurementDocReference,
        p.ProcurementNotes,
        p.BudgetSource,
        p.BudgetAuthorizedById,
        p.BudgetAuthorizedBy?.Username,
        p.BudgetAuthorizedAt,
        p.SubmittedAt,
        p.DecidedAt,
        p.Items.Select(i => new PurchaseRequisitionItemResponse(
            i.Id,
            i.ItemId,
            i.Item.ItemCode,
            i.Item.Name,
            i.Item.UnitOfMeasure,
            i.RequestedQuantity,
            i.ReceivedQuantity,
            i.EstimatedUnitCost,
            i.Specifications)).ToList(),
        p.CreatedAt,
        p.UpdatedAt);
}
