using System.ComponentModel.DataAnnotations;
using DbptcSpms.Api.Domain.Enums;

namespace DbptcSpms.Api.DTOs;

public sealed record SecuritySettingsResponse(
    long Id,
    int PasswordExpiryDays,
    int MaxLoginAttempts,
    int MinRejectionWordCount,
    int TempPasswordValidityHours,
    long? UpdatedById,
    string? UpdatedByUsername,
    DateTimeOffset UpdatedAt);

public sealed record UpdateSecuritySettingsRequest(
    [Range(1, 3650)] int PasswordExpiryDays,
    [Range(1, 50)] int MaxLoginAttempts,
    [Range(1, 1000)] int MinRejectionWordCount,
    [Range(1, 720)] int TempPasswordValidityHours);

public sealed record SubmitPasswordResetRequest(
    [Required, MaxLength(60)] string Username,
    [Required] Role Role,
    [Required, MaxLength(150)] string FatherName);

public sealed record ReviewPasswordResetRequest(
    [Required] bool Approve,
    [MaxLength(500)] string? Comment);

public sealed record PasswordResetRequestResponse(
    long Id,
    long? UserId,
    string RequestedUsername,
    Role RequestedRole,
    string FatherName,
    PasswordResetStatus Status,
    long? ReviewedById,
    string? ReviewedByUsername,
    string? ReviewComment,
    DateTimeOffset? TempPasswordExpiresAt,
    DateTimeOffset? ReviewedAt,
    DateTimeOffset CreatedAt);

public sealed record PasswordResetDecisionResponse(
    PasswordResetRequestResponse Request,
    string? TemporaryPassword);

public sealed record SubmitSystemLockRequest(
    [Required] LockRequestAction RequestType,
    [Required] LockScopeType ScopeType,
    [MaxLength(50)] string? TargetModule,
    long? TargetDepartmentId,
    long? TargetUserId,
    [Required, MaxLength(120)] string LetterReference,
    [Required, MaxLength(1500)] string LetterSummary);

public sealed record ReviewSystemLockRequest(
    [Required] bool Approve,
    [MaxLength(500)] string? Comment);

public sealed record UnlockSystemLockRequest(
    [Required, MaxLength(500)] string Reason);

public sealed record SystemLockRequestResponse(
    long Id,
    LockRequestAction RequestType,
    LockScopeType ScopeType,
    string? TargetModule,
    long? TargetDepartmentId,
    string? TargetDepartmentCode,
    string? TargetDepartmentName,
    long? TargetUserId,
    string? TargetUsername,
    string LetterReference,
    string LetterSummary,
    string? LetterFileName,
    bool HasLetterFile,
    long RequestedById,
    string RequestedByUsername,
    LockRequestStatus Status,
    long? ReviewedById,
    string? ReviewedByUsername,
    string? ReviewComment,
    DateTimeOffset? ReviewedAt,
    DateTimeOffset CreatedAt);

public sealed record SystemLockResponse(
    long Id,
    long SourceRequestId,
    LockScopeType ScopeType,
    string? TargetModule,
    long? TargetDepartmentId,
    string? TargetDepartmentCode,
    string? TargetDepartmentName,
    long? TargetUserId,
    string? TargetUsername,
    string LetterReference,
    string Reason,
    bool IsActive,
    long LockedById,
    string LockedByUsername,
    DateTimeOffset LockedAt,
    long? UnlockedById,
    string? UnlockedByUsername,
    string? UnlockReason,
    DateTimeOffset? UnlockedAt);

public sealed record SystemLockStatusResponse(
    bool FullSystemLocked,
    IReadOnlyList<SystemLockResponse> ActiveLocks);
