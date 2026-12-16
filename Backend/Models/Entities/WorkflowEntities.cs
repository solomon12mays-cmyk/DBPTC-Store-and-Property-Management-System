using DbptcSpms.Api.Common;
using DbptcSpms.Api.Domain.Enums;

namespace DbptcSpms.Api.Domain.Entities;

public class Requisition : BaseEntity
{
    public long Id { get; set; }
    public string RequisitionNumber { get; set; } = string.Empty;
    public RequisitionType RequisitionType { get; set; }
    public long DepartmentId { get; set; }
    public Department Department { get; set; } = null!;
    public long? StreamId { get; set; }
    public AcademicStream? Stream { get; set; }
    public long RequestedById { get; set; }
    public User RequestedBy { get; set; } = null!;
    public long? ParentConsolidatedId { get; set; }
    public Requisition? ParentConsolidated { get; set; }
    public bool IsConsolidated { get; set; }
    public RequisitionStatus Status { get; set; } = RequisitionStatus.DRAFT;
    public string Purpose { get; set; } = string.Empty;
    public DateOnly? NeededByDate { get; set; }
    public DateTimeOffset? SubmittedAt { get; set; }
    public DateTimeOffset? FinanceVerificationRequestedAt { get; set; }
    public DateTimeOffset? StoreVerificationRespondedAt { get; set; }
    public string? StoreVerificationNote { get; set; }
    public ICollection<RequisitionItem> Items { get; set; } = new List<RequisitionItem>();
}

public class RequisitionItem : BaseEntity
{
    public long Id { get; set; }
    public long RequisitionId { get; set; }
    public Requisition Requisition { get; set; } = null!;
    public long ItemId { get; set; }
    public Item Item { get; set; } = null!;
    public decimal RequestedQuantity { get; set; }
    public decimal? ApprovedQuantity { get; set; }
    public decimal IssuedQuantity { get; set; }
    public decimal OutstandingQuantity { get; set; }
    public AvailabilityStatus AvailabilityStatus { get; set; } = AvailabilityStatus.UNCHECKED;
    public string? Remarks { get; set; }
}

public class RequisitionApproval
{
    public long Id { get; set; }
    public long RequisitionId { get; set; }
    public Requisition Requisition { get; set; } = null!;
    public ApprovalStage Stage { get; set; }
    public ApprovalDecision Decision { get; set; }
    public long ActorId { get; set; }
    public User Actor { get; set; } = null!;
    public Role ActorRole { get; set; }
    public string? Comment { get; set; }
    public DateTimeOffset DecidedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class PurchaseRequisition : BaseEntity
{
    public long Id { get; set; }
    public string PurchaseNumber { get; set; } = string.Empty;
    public long? SourceRequisitionId { get; set; }
    public Requisition? SourceRequisition { get; set; }
    public long PreparedById { get; set; }
    public User PreparedBy { get; set; } = null!;
    public long? ApprovedById { get; set; }
    public User? ApprovedBy { get; set; }
    public PurchaseRequisitionStatus Status { get; set; } = PurchaseRequisitionStatus.DRAFT;
    public string Justification { get; set; } = string.Empty;
    public decimal EstimatedTotal { get; set; }
    public string? DecisionComment { get; set; }
    public string? ProcurementDocReference { get; set; }
    public string? ProcurementNotes { get; set; }
    public string? BudgetSource { get; set; }
    public long? BudgetAuthorizedById { get; set; }
    public User? BudgetAuthorizedBy { get; set; }
    public DateTimeOffset? BudgetAuthorizedAt { get; set; }
    public DateTimeOffset? SubmittedAt { get; set; }
    public DateTimeOffset? DecidedAt { get; set; }
    public ICollection<PurchaseRequisitionItem> Items { get; set; } = new List<PurchaseRequisitionItem>();
}

public class PurchaseRequisitionItem : BaseEntity
{
    public long Id { get; set; }
    public long PurchaseRequisitionId { get; set; }
    public PurchaseRequisition PurchaseRequisition { get; set; } = null!;
    public long ItemId { get; set; }
    public Item Item { get; set; } = null!;
    public decimal RequestedQuantity { get; set; }
    public decimal ReceivedQuantity { get; set; }
    public decimal EstimatedUnitCost { get; set; }
    public string? Specifications { get; set; }
}

public class WorkflowStepConfig : BaseEntity
{
    public long Id { get; set; }
    public string WorkflowType { get; set; } = "REQUISITION";
    public string StepKey { get; set; } = string.Empty;
    public string StepName { get; set; } = string.Empty;
    public int StepOrder { get; set; }
    public Role AssignedRole { get; set; }
    public bool Enabled { get; set; } = true;
    public bool CanReject { get; set; }
    public bool RequiresComment { get; set; }
    public bool HasAvailabilityBranch { get; set; }
    public string? YesNextStepKey { get; set; }
    public string? NoNextStepKey { get; set; }
    public long? UpdatedById { get; set; }
    public User? UpdatedBy { get; set; }
}
