using DbptcSpms.Api.Common;
using DbptcSpms.Api.Data;
using DbptcSpms.Api.Domain.Entities;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Exceptions;
using DbptcSpms.Api.Mappers;
using DbptcSpms.Api.Security;
using DbptcSpms.Api.Services.System;
using Microsoft.EntityFrameworkCore;

namespace DbptcSpms.Api.Services.Admin;

public sealed class SecurityAdminService(
    AppDbContext dbContext,
    CurrentUserService currentUserService,
    SecurityPolicyService securityPolicyService,
    AuditLogService auditLogService)
{
    public async Task<UserResponse> LockUserAsync(long userId, CancellationToken ct = default)
    {
        var admin = await currentUserService.GetCurrentUserAsync(ct);
        if (admin.Id == userId)
        {
            throw new BusinessRuleException("You cannot lock your own account");
        }

        var target = await dbContext.Users
            .Include(u => u.Department)
            .Include(u => u.Stream)
            .FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new ResourceNotFoundException("User", userId);

        target.IsLocked = true;
        target.LockedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(ct);

        await auditLogService.RecordAsync(admin, "USER_LOCKED", "User", target.Id,
            new { username = target.Username }, ct);

        return OrgMapper.ToUserResponse(target);
    }

    public async Task<UserResponse> UnlockUserAsync(long userId, CancellationToken ct = default)
    {
        var admin = await currentUserService.GetCurrentUserAsync(ct);
        var target = await dbContext.Users
            .Include(u => u.Department)
            .Include(u => u.Stream)
            .FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new ResourceNotFoundException("User", userId);

        target.IsLocked = false;
        target.LockedAt = null;
        target.FailedLoginAttempts = 0;
        await dbContext.SaveChangesAsync(ct);

        await auditLogService.RecordAsync(admin, "USER_UNLOCKED", "User", target.Id,
            new { username = target.Username }, ct);

        return OrgMapper.ToUserResponse(target);
    }

    public async Task<PageResponse<PasswordResetRequestResponse>> SearchPasswordResetRequestsAsync(
        PasswordResetStatus? status,
        int page,
        int size,
        CancellationToken ct = default)
    {
        var query = dbContext.PasswordResetRequests
            .AsNoTracking()
            .Include(r => r.ReviewedBy)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(r => r.Status == status.Value);
        }

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderByDescending(r => r.CreatedAt)
            .Skip(page * size)
            .Take(size)
            .ToListAsync(ct);

        return PageResponse<PasswordResetRequestResponse>.From(
            items.Select(ToResetResponse).ToList(), page, size, total);
    }

    public async Task<PasswordResetDecisionResponse> ReviewPasswordResetAsync(
        long requestId,
        ReviewPasswordResetRequest decision,
        CancellationToken ct = default)
    {
        var admin = await currentUserService.GetCurrentUserAsync(ct);
        if (admin.Role != Role.SYSTEM_ADMIN)
        {
            throw new UnauthorizedActionException("Only System Admin may review password reset requests");
        }

        var resetReq = await dbContext.PasswordResetRequests
            .Include(r => r.User)
            .Include(r => r.ReviewedBy)
            .FirstOrDefaultAsync(r => r.Id == requestId, ct)
            ?? throw new ResourceNotFoundException("PasswordResetRequest", requestId);

        if (resetReq.Status != PasswordResetStatus.PENDING)
        {
            throw new BusinessRuleException($"Password reset request is already {resetReq.Status}");
        }

        resetReq.ReviewedById = admin.Id;
        resetReq.ReviewedBy = admin;
        resetReq.ReviewedAt = DateTimeOffset.UtcNow;
        resetReq.ReviewComment = decision.Comment?.Trim();

        string? temporaryPassword = null;
        if (decision.Approve)
        {
            var user = resetReq.User
                ?? await dbContext.Users.FirstOrDefaultAsync(u =>
                    u.Username.ToLower() == resetReq.RequestedUsername.ToLower()
                    && u.Role == resetReq.RequestedRole
                    && u.FatherName != null
                    && u.FatherName.ToLower() == resetReq.FatherName.ToLower(), ct)
                ?? throw new BusinessRuleException(
                    "Cannot approve password reset: username, role, and father's name do not match an active user record.");

            var settings = await securityPolicyService.GetOrInitializeSettingsEntityAsync(ct);
            temporaryPassword = $"{user.Username}2219";
            var expiresAt = DateTimeOffset.UtcNow.AddHours(settings.TempPasswordValidityHours);

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(temporaryPassword);
            user.MustChangePassword = true;
            user.TempPasswordExpiresAt = expiresAt;
            user.IsLocked = false;
            user.LockedAt = null;
            user.FailedLoginAttempts = 0;

            resetReq.UserId = user.Id;
            resetReq.User = user;
            resetReq.Status = PasswordResetStatus.APPROVED;
            resetReq.TempPasswordExpiresAt = expiresAt;
        }
        else
        {
            resetReq.Status = PasswordResetStatus.REJECTED;
        }

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(admin, $"PASSWORD_RESET_{resetReq.Status}", "PasswordResetRequest", resetReq.Id,
            new { username = resetReq.RequestedUsername }, ct);

        return new PasswordResetDecisionResponse(ToResetResponse(resetReq), temporaryPassword);
    }

    private static PasswordResetRequestResponse ToResetResponse(PasswordResetRequest r) => new(
        r.Id,
        r.UserId,
        r.RequestedUsername,
        r.RequestedRole,
        r.FatherName,
        r.Status,
        r.ReviewedById,
        r.ReviewedBy?.Username,
        r.ReviewComment,
        r.TempPasswordExpiresAt,
        r.ReviewedAt,
        r.CreatedAt);
}
