using DbptcSpms.Api.Common;
using DbptcSpms.Api.Domain.Enums;

namespace DbptcSpms.Api.Domain.Entities;

public class SecuritySettings : BaseEntity
{
    public long Id { get; set; }
    public int PasswordExpiryDays { get; set; } = 90;
    public int MaxLoginAttempts { get; set; } = 5;
    public int MinRejectionWordCount { get; set; } = 50;
    public int TempPasswordValidityHours { get; set; } = 24;
    public long? UpdatedById { get; set; }
    public User? UpdatedBy { get; set; }
}

public class PasswordResetRequest : BaseEntity
{
    public long Id { get; set; }
    public long? UserId { get; set; }
    public User? User { get; set; }
    public string RequestedUsername { get; set; } = string.Empty;
    public Role RequestedRole { get; set; }
    public string FatherName { get; set; } = string.Empty;
    public PasswordResetStatus Status { get; set; } = PasswordResetStatus.PENDING;
    public long? ReviewedById { get; set; }
    public User? ReviewedBy { get; set; }
    public string? ReviewComment { get; set; }
    public DateTimeOffset? TempPasswordExpiresAt { get; set; }
    public DateTimeOffset? ReviewedAt { get; set; }
}

public class RevokedToken
{
    public long Id { get; set; }
    public string TokenJti { get; set; } = string.Empty;
    public long UserId { get; set; }
    public User User { get; set; } = null!;
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset RevokedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class SystemLockRequest : BaseEntity
{
    public long Id { get; set; }
    public LockRequestAction RequestType { get; set; } = LockRequestAction.LOCK;
    public LockScopeType ScopeType { get; set; }
    public string? TargetModule { get; set; }
    public long? TargetDepartmentId { get; set; }
    public Department? TargetDepartment { get; set; }
    public long? TargetUserId { get; set; }
    public User? TargetUser { get; set; }
    public string LetterReference { get; set; } = string.Empty;
    public string LetterSummary { get; set; } = string.Empty;
    public string? LetterFileName { get; set; }
    public string? LetterFilePath { get; set; }
    public long RequestedById { get; set; }
    public User RequestedBy { get; set; } = null!;
    public LockRequestStatus Status { get; set; } = LockRequestStatus.PENDING;
    public long? ReviewedById { get; set; }
    public User? ReviewedBy { get; set; }
    public string? ReviewComment { get; set; }
    public DateTimeOffset? ReviewedAt { get; set; }
}

public class SystemLock : BaseEntity
{
    public long Id { get; set; }
    public long SourceRequestId { get; set; }
    public SystemLockRequest SourceRequest { get; set; } = null!;
    public LockScopeType ScopeType { get; set; }
    public string? TargetModule { get; set; }
    public long? TargetDepartmentId { get; set; }
    public Department? TargetDepartment { get; set; }
    public long? TargetUserId { get; set; }
    public User? TargetUser { get; set; }
    public string LetterReference { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public long LockedById { get; set; }
    public User LockedBy { get; set; } = null!;
    public DateTimeOffset LockedAt { get; set; } = DateTimeOffset.UtcNow;
    public long? UnlockedById { get; set; }
    public User? UnlockedBy { get; set; }
    public string? UnlockReason { get; set; }
    public DateTimeOffset? UnlockedAt { get; set; }
}
