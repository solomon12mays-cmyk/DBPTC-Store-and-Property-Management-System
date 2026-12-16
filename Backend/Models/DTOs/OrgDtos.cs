using System.ComponentModel.DataAnnotations;
using DbptcSpms.Api.Domain.Enums;

namespace DbptcSpms.Api.DTOs;

public sealed record UserResponse(
    long Id,
    string Username,
    string Email,
    string FullName,
    string? FatherName,
    Role Role,
    long? DepartmentId,
    string? DepartmentCode,
    string? DepartmentName,
    long? StreamId,
    string? StreamCode,
    string? StreamName,
    bool Active,
    bool IsLocked,
    bool MustChangePassword,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record CreateUserRequest(
    [Required, MinLength(3), MaxLength(60)] string Username,
    [Required, EmailAddress, MaxLength(150)] string Email,
    [Required, MinLength(8), MaxLength(128)] string Password,
    [Required, MaxLength(150)] string FullName,
    [Required] Role Role,
    long? DepartmentId,
    long? StreamId,
    [MaxLength(150)] string? FatherName = null);

public sealed record UpdateUserRequest(
    [Required, EmailAddress, MaxLength(150)] string Email,
    [Required, MaxLength(150)] string FullName,
    [Required] Role Role,
    long? DepartmentId,
    long? StreamId,
    bool? Active,
    [MaxLength(150)] string? FatherName = null);

public sealed record UpdateUserStatusRequest(
    [Required] bool Active);

public sealed record DepartmentResponse(
    long Id,
    string Code,
    string Name,
    string? Description,
    int StaffCount,
    bool Active,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record DepartmentRequest(
    [Required, MaxLength(30)] string Code,
    [Required, MaxLength(150)] string Name,
    [MaxLength(500)] string? Description,
    [Range(0, int.MaxValue)] int? StaffCount,
    bool? Active);

public sealed record UpdateStaffCountRequest(
    [Range(0, int.MaxValue)] int StaffCount);

public sealed record StreamResponse(
    long Id,
    long DepartmentId,
    string DepartmentCode,
    string DepartmentName,
    string Code,
    string Name,
    string? Description,
    bool Active,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record StreamRequest(
    [Required] long DepartmentId,
    [Required, MaxLength(30)] string Code,
    [Required, MaxLength(150)] string Name,
    [MaxLength(500)] string? Description,
    bool? Active);

public sealed record CreateDepartmentHeadChangeRequest(
    [Required] long DepartmentId,
    long? ProposedUserId,
    [MaxLength(60)] string? ProposedUsername,
    [EmailAddress, MaxLength(150)] string? ProposedEmail,
    [MaxLength(150)] string? ProposedFullName,
    [MaxLength(150)] string? ProposedFatherName,
    PreviousHeadAction PreviousHeadAction = PreviousHeadAction.DEACTIVATE,
    long? PreviousHeadNewStreamId = null,
    [Required, MaxLength(1000)] string Reason = "");

public sealed record ReviewDepartmentHeadChangeRequest(
    [Required] bool Approve,
    [MaxLength(500)] string? Comment);

public sealed record DepartmentHeadChangeRequestResponse(
    long Id,
    long DepartmentId,
    string DepartmentCode,
    string DepartmentName,
    long RequestedById,
    string RequestedByUsername,
    long? CurrentHeadUserId,
    string? CurrentHeadUsername,
    string? CurrentHeadFullName,
    long? ProposedUserId,
    string? ProposedUsername,
    string? ProposedEmail,
    string? ProposedFullName,
    string? ProposedFatherName,
    PreviousHeadAction PreviousHeadAction,
    long? PreviousHeadNewStreamId,
    string? PreviousHeadNewStreamCode,
    string Reason,
    DepartmentHeadChangeStatus Status,
    long? ReviewedById,
    string? ReviewedByUsername,
    string? ReviewComment,
    DateTimeOffset? ReviewedAt,
    DateTimeOffset CreatedAt);

public sealed record DepartmentHeadChangeDecisionResponse(
    DepartmentHeadChangeRequestResponse Request,
    string? TemporaryPassword);
