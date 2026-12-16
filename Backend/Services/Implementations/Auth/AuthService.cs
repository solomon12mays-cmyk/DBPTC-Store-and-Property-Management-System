using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using DbptcSpms.Api.Configuration;
using DbptcSpms.Api.Data;
using DbptcSpms.Api.Domain.Entities;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Exceptions;
using DbptcSpms.Api.Mappers;
using DbptcSpms.Api.Security;
using DbptcSpms.Api.Services.Admin;
using DbptcSpms.Api.Services.System;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DbptcSpms.Api.Services.Auth;

public sealed class AuthService(
    AppDbContext dbContext,
    JwtTokenService jwtTokenService,
    IOptions<JwtOptions> jwtOptions,
    CurrentUserService currentUserService,
    AuditLogService auditLogService,
    NotificationService notificationService,
    SecurityPolicyService securityPolicyService,
    IHttpContextAccessor httpContextAccessor)
{
    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var normalized = request.Username.Trim().ToLowerInvariant();
        var user = await dbContext.Users
            .Include(u => u.Department)
            .Include(u => u.Stream)
            .FirstOrDefaultAsync(u => u.Username.ToLower() == normalized, ct);

        if (user is null)
        {
            await auditLogService.RecordAnonymousAsync(
                request.Username.Trim(), null, "LOGIN_FAILURE", "User", null,
                new { reason = "UserNotFound" }, ct);
            throw new AuthenticationFailedException("Invalid username or password");
        }

        if (!user.Active)
        {
            await auditLogService.RecordAnonymousAsync(
                user.Username, user.Role, "LOGIN_FAILURE", "User", user.Id,
                new { reason = "AccountInactive" }, ct);
            throw new AuthenticationFailedException("User account is inactive");
        }

        if (user.IsLocked)
        {
            await auditLogService.RecordAnonymousAsync(
                user.Username, user.Role, "LOGIN_FAILURE", "User", user.Id,
                new { reason = "AccountLocked" }, ct);
            throw new AuthenticationFailedException("User account is locked. Contact System Admin.");
        }

        if (user.Role != Role.SYSTEM_ADMIN)
        {
            var blockingLock = await dbContext.SystemLocks
                .AsNoTracking()
                .FirstOrDefaultAsync(l =>
                    l.IsActive
                    && (l.ScopeType == LockScopeType.FULL_SYSTEM
                        || (user.DepartmentId.HasValue
                            && l.ScopeType == LockScopeType.DEPARTMENT
                            && l.TargetDepartmentId == user.DepartmentId.Value)), ct);
            if (blockingLock is not null)
            {
                await auditLogService.RecordAnonymousAsync(
                    user.Username, user.Role, "LOGIN_BLOCKED_SYSTEM_LOCK", "SystemLock", blockingLock.Id,
                    new { scope = blockingLock.ScopeType.ToString(), letterReference = blockingLock.LetterReference }, ct);
                throw new SystemLockedException(
                    $"Access deactivated and locked indefinitely per Dean letter '{blockingLock.LetterReference}': {blockingLock.Reason}");
            }
        }

        var settings = await securityPolicyService.GetOrInitializeSettingsEntityAsync(ct);

        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            user.FailedLoginAttempts++;
            if (user.FailedLoginAttempts >= settings.MaxLoginAttempts)
            {
                user.IsLocked = true;
                user.LockedAt = DateTimeOffset.UtcNow;
                await dbContext.SaveChangesAsync(ct);
                await auditLogService.RecordAsync(user, "ACCOUNT_LOCKED", "User", user.Id,
                    new { attempts = user.FailedLoginAttempts }, ct);
                throw new AuthenticationFailedException("Account locked due to too many failed login attempts");
            }

            await dbContext.SaveChangesAsync(ct);
            await auditLogService.RecordAnonymousAsync(
                user.Username, user.Role, "LOGIN_FAILURE", "User", user.Id,
                new { reason = "InvalidCredentials", attempts = user.FailedLoginAttempts }, ct);
            throw new AuthenticationFailedException("Invalid username or password");
        }

        var now = DateTimeOffset.UtcNow;
        if (user.MustChangePassword
            && user.TempPasswordExpiresAt.HasValue
            && user.TempPasswordExpiresAt.Value < now)
        {
            throw new AuthenticationFailedException(
                "Temporary password has expired. Please submit a new password reset request.");
        }

        user.FailedLoginAttempts = 0;
        if (user.PasswordChangedAt.HasValue
            && user.PasswordChangedAt.Value.AddDays(settings.PasswordExpiryDays) < now)
        {
            user.MustChangePassword = true;
        }

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(user, "LOGIN_SUCCESS", "User", user.Id,
            new { role = user.Role.ToString(), mustChangePassword = user.MustChangePassword }, ct);

        return BuildAuthResponse(user);
    }

    public async Task<AuthResponse> RefreshAsync(RefreshTokenRequest request, CancellationToken ct = default)
    {
        var principal = jwtTokenService.ValidateRefreshToken(request.RefreshToken)
            ?? throw new AuthenticationFailedException("Invalid or expired refresh token");

        var rawId = principal.FindFirstValue("uid") ?? principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!long.TryParse(rawId, out var userId))
        {
            throw new AuthenticationFailedException("Invalid refresh token subject");
        }

        var user = await dbContext.Users
            .Include(u => u.Department)
            .Include(u => u.Stream)
            .FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new AuthenticationFailedException("User associated with refresh token not found");

        if (!user.Active || user.IsLocked)
        {
            throw new AuthenticationFailedException("User account is inactive or locked");
        }

        return BuildAuthResponse(user);
    }

    public async Task LogoutAsync(CancellationToken ct = default)
    {
        var user = await currentUserService.GetCurrentUserAsync(ct);
        var principal = httpContextAccessor.HttpContext?.User;
        var jti = principal?.FindFirstValue(JwtRegisteredClaimNames.Jti);

        if (!string.IsNullOrWhiteSpace(jti)
            && !await dbContext.RevokedTokens.AnyAsync(t => t.TokenJti == jti, ct))
        {
            var expClaim = principal?.FindFirstValue(JwtRegisteredClaimNames.Exp);
            var expiresAt = long.TryParse(expClaim, out var epochSeconds)
                ? DateTimeOffset.FromUnixTimeSeconds(epochSeconds)
                : DateTimeOffset.UtcNow.AddHours(1);

            dbContext.RevokedTokens.Add(new RevokedToken
            {
                TokenJti = jti,
                UserId = user.Id,
                User = user,
                ExpiresAt = expiresAt,
                RevokedAt = DateTimeOffset.UtcNow
            });
            await dbContext.SaveChangesAsync(ct);
        }

        await auditLogService.RecordAsync(user, "LOGOUT", "User", user.Id, null, ct);
    }

    public async Task<UserResponse> GetCurrentProfileAsync(CancellationToken ct = default)
    {
        var user = await currentUserService.GetCurrentUserAsync(ct);
        return OrgMapper.ToUserResponse(user);
    }

    public async Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken ct = default)
    {
        var user = await currentUserService.GetCurrentUserAsync(ct);
        if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.PasswordHash))
        {
            throw new BusinessRuleException("Current password is incorrect");
        }
        if (BCrypt.Net.BCrypt.Verify(request.NewPassword, user.PasswordHash))
        {
            throw new BusinessRuleException("New password must differ from current password");
        }

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        user.MustChangePassword = false;
        user.TempPasswordExpiresAt = null;
        user.PasswordChangedAt = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAsync(user, "PASSWORD_CHANGED", "User", user.Id, null, ct);
    }

    public async Task<PasswordResetRequestResponse> SubmitPasswordResetAsync(
        SubmitPasswordResetRequest request,
        CancellationToken ct = default)
    {
        var username = request.Username.Trim();
        var fatherName = request.FatherName.Trim();

        var matchedUser = await dbContext.Users
            .FirstOrDefaultAsync(u =>
                u.Username.ToLower() == username.ToLower()
                && u.Role == request.Role
                && u.FatherName != null
                && u.FatherName.ToLower() == fatherName.ToLower(), ct);

        var resetRequest = new PasswordResetRequest
        {
            UserId = matchedUser?.Id,
            User = matchedUser,
            RequestedUsername = username,
            RequestedRole = request.Role,
            FatherName = fatherName,
            Status = PasswordResetStatus.PENDING
        };

        dbContext.PasswordResetRequests.Add(resetRequest);
        await notificationService.QueueForRoleAsync(
            Role.SYSTEM_ADMIN,
            "Password Reset Request",
            $"User '{username}' ({request.Role}) submitted a password reset request.",
            NotificationType.PASSWORD_RESET,
            "PasswordResetRequest",
            null,
            ct);

        await dbContext.SaveChangesAsync(ct);
        await auditLogService.RecordAnonymousAsync(
            username, request.Role, "PASSWORD_RESET_REQUESTED", "PasswordResetRequest", resetRequest.Id, null, ct);

        return new PasswordResetRequestResponse(
            resetRequest.Id,
            resetRequest.UserId,
            resetRequest.RequestedUsername,
            resetRequest.RequestedRole,
            resetRequest.FatherName,
            resetRequest.Status,
            null,
            null,
            null,
            null,
            null,
            resetRequest.CreatedAt);
    }

    private AuthResponse BuildAuthResponse(User user)
    {
        var accessToken = jwtTokenService.GenerateAccessToken(user);
        var refreshToken = jwtTokenService.GenerateRefreshToken(user);
        return new AuthResponse(
            accessToken,
            refreshToken,
            "Bearer",
            jwtOptions.Value.AccessTokenExpirationMinutes * 60,
            user.MustChangePassword,
            OrgMapper.ToUserResponse(user));
    }
}
