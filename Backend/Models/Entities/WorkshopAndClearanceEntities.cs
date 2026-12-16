using DbptcSpms.Api.Common;
using DbptcSpms.Api.Domain.Enums;

namespace DbptcSpms.Api.Domain.Entities;

public class WorkshopTransaction : BaseEntity
{
    public long Id { get; set; }
    public string TransactionNumber { get; set; } = string.Empty;
    public long DepartmentId { get; set; }
    public Department Department { get; set; } = null!;
    public long? StreamId { get; set; }
    public AcademicStream? Stream { get; set; }
    public long ShopAssistantId { get; set; }
    public User ShopAssistant { get; set; } = null!;
    public WorkshopBorrowerType BorrowerType { get; set; }
    public string BorrowerName { get; set; } = string.Empty;
    public string? BorrowerIdNumber { get; set; }
    public long ItemId { get; set; }
    public Item Item { get; set; } = null!;
    public long? AssetId { get; set; }
    public Asset? Asset { get; set; }
    public decimal QuantityRequested { get; set; }
    public decimal QuantityIssued { get; set; }
    public decimal QuantityReturned { get; set; }
    public WorkshopTransactionStatus Status { get; set; } = WorkshopTransactionStatus.REQUESTED;
    public DateTimeOffset? IssuedAt { get; set; }
    public DateOnly? ExpectedReturnDate { get; set; }
    public DateTimeOffset? ReturnedAt { get; set; }
    public bool DamageOrLossReported { get; set; }
    public string? DamageOrLossNotes { get; set; }
    public string? Remarks { get; set; }
}

public class EmployeeClearance : BaseEntity
{
    public long Id { get; set; }
    public string ClearanceNumber { get; set; } = string.Empty;
    public long EmployeeId { get; set; }
    public User Employee { get; set; } = null!;
    public long? DepartmentId { get; set; }
    public Department? Department { get; set; }
    public long VerifiedById { get; set; }
    public User VerifiedBy { get; set; } = null!;
    public ClearanceStatus Status { get; set; } = ClearanceStatus.PENDING;
    public int UnreturnedAssetsCount { get; set; }
    public decimal UnsettledCompensationAmount { get; set; }
    public string? Remarks { get; set; }
    public DateTimeOffset? ClearedAt { get; set; }
}

public class AssetValuation
{
    public long Id { get; set; }
    public long AssetId { get; set; }
    public Asset Asset { get; set; } = null!;
    public DateOnly ValuationDate { get; set; }
    public string ValuationMethod { get; set; } = string.Empty;
    public decimal PreviousValue { get; set; }
    public decimal AssessedValue { get; set; }
    public long ValuedById { get; set; }
    public User ValuedBy { get; set; } = null!;
    public string? Notes { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
