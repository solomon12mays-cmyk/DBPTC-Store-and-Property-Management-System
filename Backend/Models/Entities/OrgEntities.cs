using DbptcSpms.Api.Common;
using DbptcSpms.Api.Domain.Enums;

namespace DbptcSpms.Api.Domain.Entities;

public class Department : BaseEntity
{
    public long Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int StaffCount { get; set; }
    public bool Active { get; set; } = true;

    public ICollection<AcademicStream> Streams { get; set; } = new List<AcademicStream>();
}

public class AcademicStream : BaseEntity
{
    public long Id { get; set; }
    public long DepartmentId { get; set; }
    public Department Department { get; set; } = null!;
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool Active { get; set; } = true;
}

public class User : BaseEntity
{
    public long Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? FatherName { get; set; }
    public Role Role { get; set; }
    public long? DepartmentId { get; set; }
    public Department? Department { get; set; }
    public long? StreamId { get; set; }
    public AcademicStream? Stream { get; set; }
    public bool Active { get; set; } = true;
    public DateTimeOffset? PasswordChangedAt { get; set; }
    public int FailedLoginAttempts { get; set; }
    public bool IsLocked { get; set; }
    public DateTimeOffset? LockedAt { get; set; }
    public bool MustChangePassword { get; set; }
    public DateTimeOffset? TempPasswordExpiresAt { get; set; }
}

public class DepartmentHeadChangeRequest : BaseEntity
{
    public long Id { get; set; }
    public long DepartmentId { get; set; }
    public Department Department { get; set; } = null!;
    public long RequestedById { get; set; }
    public User RequestedBy { get; set; } = null!;
    public long? CurrentHeadUserId { get; set; }
    public User? CurrentHeadUser { get; set; }
    public long? ProposedUserId { get; set; }
    public User? ProposedUser { get; set; }
    public string? ProposedUsername { get; set; }
    public string? ProposedEmail { get; set; }
    public string? ProposedFullName { get; set; }
    public string? ProposedFatherName { get; set; }
    public PreviousHeadAction PreviousHeadAction { get; set; } = PreviousHeadAction.DEACTIVATE;
    public long? PreviousHeadNewStreamId { get; set; }
    public AcademicStream? PreviousHeadNewStream { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DepartmentHeadChangeStatus Status { get; set; } = DepartmentHeadChangeStatus.PENDING;
    public long? ReviewedById { get; set; }
    public User? ReviewedBy { get; set; }
    public string? ReviewComment { get; set; }
    public DateTimeOffset? ReviewedAt { get; set; }
}
