using System.ComponentModel.DataAnnotations;
using DbptcSpms.Api.Domain.Enums;

namespace DbptcSpms.Api.DTOs;

public sealed record CreateWorkshopRequest(
    [Required] WorkshopBorrowerType BorrowerType,
    [Required, MaxLength(150)] string BorrowerName,
    [MaxLength(60)] string? BorrowerIdNumber,
    [Required] long ItemId,
    long? AssetId,
    [Range(0.0001, double.MaxValue)] decimal QuantityRequested,
    DateOnly? ExpectedReturnDate,
    bool IssueImmediately,
    [MaxLength(500)] string? Remarks);

public sealed record WorkshopIssueRequest(
    [Range(0.0001, double.MaxValue)] decimal? QuantityIssued,
    DateOnly? ExpectedReturnDate,
    [MaxLength(500)] string? Remarks);

public sealed record WorkshopReturnRequest(
    [Range(0, double.MaxValue)] decimal QuantityReturned,
    bool DamageOrLossReported,
    [MaxLength(1000)] string? DamageOrLossNotes,
    [MaxLength(500)] string? Remarks);

public sealed record WorkshopDamageReportRequest(
    [Required, MaxLength(1000)] string DamageOrLossNotes);

public sealed record WorkshopTransactionResponse(
    long Id,
    string TransactionNumber,
    long DepartmentId,
    string DepartmentCode,
    long? StreamId,
    string? StreamCode,
    long ShopAssistantId,
    string ShopAssistantUsername,
    WorkshopBorrowerType BorrowerType,
    string BorrowerName,
    string? BorrowerIdNumber,
    long ItemId,
    string ItemCode,
    string ItemName,
    long? AssetId,
    string? AssetTag,
    decimal QuantityRequested,
    decimal QuantityIssued,
    decimal QuantityReturned,
    WorkshopTransactionStatus Status,
    DateTimeOffset? IssuedAt,
    DateOnly? ExpectedReturnDate,
    DateTimeOffset? ReturnedAt,
    bool DamageOrLossReported,
    string? DamageOrLossNotes,
    string? Remarks,
    DateTimeOffset CreatedAt);

public sealed record ShopUserCardResponse(
    long ShopAssistantId,
    string ShopAssistantUsername,
    string FullName,
    long? DepartmentId,
    string? DepartmentCode,
    long? StreamId,
    string? StreamCode,
    IReadOnlyList<AssetResponse> AssignedAssets,
    IReadOnlyList<WorkshopTransactionResponse> ActiveLoans);

public sealed record ShopReportResponse(
    long DepartmentId,
    string DepartmentCode,
    int TotalTransactions,
    int ActiveIssuedCount,
    int ReturnedCount,
    int DamagedOrLostCount,
    decimal TotalQuantityIssued,
    decimal TotalQuantityReturned,
    IReadOnlyList<WorkshopTransactionResponse> RecentTransactions);

public sealed record EmployeeUserCardResponse(
    long EmployeeId,
    string Username,
    string FullName,
    Role Role,
    long? DepartmentId,
    string? DepartmentCode,
    int ActiveAssignedAssetsCount,
    decimal UnsettledCompensationTotal,
    IReadOnlyList<AssetResponse> ActiveAssets,
    IReadOnlyList<CompensationRecordResponse> UnsettledCompensations);

public sealed record CreateEmployeeClearanceRequest(
    [MaxLength(500)] string? Remarks);

public sealed record EmployeeClearanceResponse(
    long Id,
    string ClearanceNumber,
    long EmployeeId,
    string EmployeeUsername,
    string EmployeeFullName,
    long? DepartmentId,
    string? DepartmentCode,
    long VerifiedById,
    string VerifiedByUsername,
    ClearanceStatus Status,
    int UnreturnedAssetsCount,
    decimal UnsettledCompensationAmount,
    string? Remarks,
    DateTimeOffset? ClearedAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record CreateAssetValuationRequest(
    [Required] DateOnly ValuationDate,
    [Required, MaxLength(50)] string ValuationMethod,
    [Range(0, double.MaxValue)] decimal AssessedValue,
    [MaxLength(500)] string? Notes);

public sealed record AssetValuationResponse(
    long Id,
    long AssetId,
    string AssetTag,
    DateOnly ValuationDate,
    string ValuationMethod,
    decimal PreviousValue,
    decimal AssessedValue,
    long ValuedById,
    string ValuedByUsername,
    string? Notes,
    DateTimeOffset CreatedAt);
