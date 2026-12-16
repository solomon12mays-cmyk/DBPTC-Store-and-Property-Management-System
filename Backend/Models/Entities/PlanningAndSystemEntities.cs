using DbptcSpms.Api.Common;
using DbptcSpms.Api.Domain.Enums;

namespace DbptcSpms.Api.Domain.Entities;

public class ConsumableAllocationStandard : BaseEntity
{
    public long Id { get; set; }
    public long ItemId { get; set; }
    public Item Item { get; set; } = null!;
    public decimal QuantityPerStaff { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public bool Active { get; set; } = true;
    public long ConfiguredById { get; set; }
    public User ConfiguredBy { get; set; } = null!;
}

public class MonthlyConsumablePlan : BaseEntity
{
    public long Id { get; set; }
    public string PlanCode { get; set; } = string.Empty;
    public int PlanYear { get; set; }
    public int PlanMonth { get; set; }
    public long DepartmentId { get; set; }
    public Department Department { get; set; } = null!;
    public int StaffCountSnapshot { get; set; }
    public MonthlyPlanStatus Status { get; set; } = MonthlyPlanStatus.CALCULATED;
    public long GeneratedById { get; set; }
    public User GeneratedBy { get; set; } = null!;
    public long? AuthorizedById { get; set; }
    public User? AuthorizedBy { get; set; }
    public ICollection<MonthlyConsumablePlanItem> Items { get; set; } = new List<MonthlyConsumablePlanItem>();
}

public class MonthlyConsumablePlanItem
{
    public long Id { get; set; }
    public long PlanId { get; set; }
    public MonthlyConsumablePlan Plan { get; set; } = null!;
    public long ItemId { get; set; }
    public Item Item { get; set; } = null!;
    public decimal AllocationPerPerson { get; set; }
    public decimal CalculatedQuantity { get; set; }
    public decimal? ApprovedQuantity { get; set; }
    public decimal IssuedQuantity { get; set; }
    public long? LinkedRequisitionId { get; set; }
    public Requisition? LinkedRequisition { get; set; }
}

public class Notification
{
    public long Id { get; set; }
    public long RecipientId { get; set; }
    public User Recipient { get; set; } = null!;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public NotificationType NotificationType { get; set; }
    public string? ReferenceType { get; set; }
    public long? ReferenceId { get; set; }
    public bool IsRead { get; set; }
    public DateTimeOffset? ReadAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class AuditLog
{
    public long Id { get; set; }
    public long? ActorId { get; set; }
    public User? Actor { get; set; }
    public string? ActorUsername { get; set; }
    public Role? ActorRole { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public long? EntityId { get; set; }
    public string? DetailsJson { get; set; }
    public string? IpAddress { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
