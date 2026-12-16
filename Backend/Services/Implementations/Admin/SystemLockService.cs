using System.Data;
using DbptcSpms.Api.Common;
using DbptcSpms.Api.Configuration;
using DbptcSpms.Api.Data;
using DbptcSpms.Api.Domain.Entities;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Exceptions;
using DbptcSpms.Api.Security;
using DbptcSpms.Api.Services.Org;
using DbptcSpms.Api.Services.System;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;

namespace DbptcSpms.Api.Services.Admin;

public sealed class SystemLockService(
    AppDbContext dbContext,
    DepartmentService departmentService,
    CurrentUserService currentUserService,
    NotificationService notificationService,
    AuditLogService auditLogService,
    IOptions<PolicyOptions> policyOptions)
{
    public static readonly string[] ValidModules =
    [
        "STORE_OPERATIONS",
        "REQUISITIONS",
        "ASSETS",
        "WORKSHOP",
        "PLANNING_AND_REPORTS"
    ];

    private static readonly string[] AllowedExtensions = [".pdf", ".png", ".jpg", ".jpeg"];
    private const long MaxLetterFileSizeBytes = 10 * 1024 * 1024;

    public async Task<SystemLockRequestResponse> SubmitRequestAsync(
        SubmitSystemLockRequest request,
        CancellationToken ct = default)
    {
        var dean = await currentUserService.GetCurrentUserAsync(ct);
        if (dean.Role != Role.DEAN)
        {
            throw new UnauthorizedActionException("Only the Dean may submit official lock requests");
        }
        if (request.RequestType == LockRequestAction.UNLOCK)
        {
            throw new UnauthorizedActionException("Only System Admin may unlock active system locks");
        }

        var fullLock = await dbContext.SystemLocks
            .AsNoTracking()
            .FirstOrDefaultAsync(l => l.IsActive && l.ScopeType == LockScopeType.FULL_SYSTEM, ct);
        if (fullLock is not null)
        {
            throw new SystemLockedException(
                $"System is locked indefinitely per Dean letter '{fullLock.LetterReference}'. Not even the Dean can submit requests until System Admin unlocks it.");
        }

        if (string.IsNullOrWhiteSpace(request.LetterReference))
        {
            throw new BusinessRuleException("Official Dean letter reference is required");
        }
        if (string.IsNullOrWhiteSpace(request.LetterSummary))
        {
            throw new BusinessRuleException("Incident summary / reason is required");
        }

        string? targetModule = null;
        Department? targetDepartment = null;
        User? targetUser = null;

        switch (request.ScopeType)
        {
            case LockScopeType.FULL_SYSTEM:
                break;

            case LockScopeType.MODULE:
                if (string.IsNullOrWhiteSpace(request.TargetModule))
                {
                    throw new BusinessRuleException("Target module is required for MODULE scope");
                }
                targetModule = request.TargetModule.Trim().ToUpperInvariant();
                if (!ValidModules.Contains(targetModule, StringComparer.OrdinalIgnoreCase))
                {
                    throw new BusinessRuleException($"Invalid module '{request.TargetModule}'. Valid modules: {string.Join(", ", ValidModules)}");
                }
                break;

            case LockScopeType.DEPARTMENT:
                if (!request.TargetDepartmentId.HasValue)
                {
                    throw new BusinessRuleException("Target department is required for DEPARTMENT scope");
                }
                targetDepartment = await departmentService.FindEntityAsync(request.TargetDepartmentId.Value, ct);
                break;

            case LockScopeType.USER:
                if (!request.TargetUserId.HasValue)
                {
                    throw new BusinessRuleException("Target user is required for USER scope");
                }
                targetUser = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == request.TargetUserId.Value, ct)
                    ?? throw new ResourceNotFoundException("User", request.TargetUserId.Value);
                if (targetUser.Role is Role.SYSTEM_ADMIN or Role.DEAN)
                {
                    throw new BusinessRuleException($"Cannot target {targetUser.Role} account for operational lock");
                }
                break;

            default:
                throw new BusinessRuleException("Unsupported lock scope type");
        }

        var duplicatePending = await dbContext.SystemLockRequests.AnyAsync(r =>
            r.Status == LockRequestStatus.PENDING
            && r.RequestType == request.RequestType
            && r.ScopeType == request.ScopeType
            && r.TargetModule == targetModule
            && r.TargetDepartmentId == (targetDepartment != null ? targetDepartment.Id : null)
            && r.TargetUserId == (targetUser != null ? targetUser.Id : null), ct);

        if (duplicatePending)
        {
            throw new ConflictException($"A pending {request.RequestType} request already exists for this scope and target");
        }

        bool hasActiveMatchingLock = await dbContext.SystemLocks.AnyAsync(l =>
            l.IsActive
            && l.ScopeType == request.ScopeType
            && l.TargetModule == targetModule
            && l.TargetDepartmentId == (targetDepartment != null ? targetDepartment.Id : null)
            && l.TargetUserId == (targetUser != null ? targetUser.Id : null), ct);

        if (request.RequestType == LockRequestAction.LOCK && hasActiveMatchingLock)
        {
            throw new ConflictException("An active lock is already in place for this scope and target");
        }

        if (request.RequestType == LockRequestAction.UNLOCK && !hasActiveMatchingLock)
        {
            throw new BusinessRuleException("No active lock exists for this scope and target to unlock");
        }

        var entity = new SystemLockRequest
        {
            RequestType = request.RequestType,
            ScopeType = request.ScopeType,
            TargetModule = targetModule,
            TargetDepartmentId = targetDepartment?.Id,
            TargetDepartment = targetDepartment,
            TargetUserId = targetUser?.Id,
            TargetUser = targetUser,
            LetterReference = request.LetterReference.Trim(),
            LetterSummary = request.LetterSummary.Trim(),
            RequestedById = dean.Id,
            RequestedBy = dean,
            Status = LockRequestStatus.PENDING
        };

        dbContext.SystemLockRequests.Add(entity);
        await dbContext.SaveChangesAsync(ct);

        await notificationService.QueueForRoleAsync(
            Role.SYSTEM_ADMIN,
            $"Dean {request.RequestType} Request ({request.ScopeType})",
            $"Dean '{dean.Username}' sent letter '{entity.LetterReference}' requesting {request.RequestType} on {FormatTargetLabel(entity.ScopeType, entity.TargetModule, targetDepartment?.Code, targetUser?.Username)}.",
            NotificationType.SYSTEM_LOCK,
            "SystemLockRequest",
            entity.Id,
            ct);
        await dbContext.SaveChangesAsync(ct);

        await auditLogService.RecordAsync(
            dean,
            $"SYSTEM_{request.RequestType}_REQUESTED",
            "SystemLockRequest",
            entity.Id,
            new { scopeType = entity.ScopeType.ToString(), letterReference = entity.LetterReference },
            ct);

        return ToRequestResponse(entity);
    }

    public async Task<SystemLockRequestResponse> AttachLetterFileAsync(
        long requestId,
        IFormFile file,
        CancellationToken ct = default)
    {
        var dean = await currentUserService.GetCurrentUserAsync(ct);
        if (dean.Role != Role.DEAN)
        {
            throw new UnauthorizedActionException("Only the Dean may attach an official letter file");
        }

        if (file is null || file.Length <= 0)
        {
            throw new BusinessRuleException("Uploaded letter file is empty");
        }
        if (file.Length > MaxLetterFileSizeBytes)
        {
            throw new BusinessRuleException("Uploaded letter file exceeds 10 MB limit");
        }

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext, StringComparer.OrdinalIgnoreCase))
        {
            throw new BusinessRuleException("Only PDF, PNG, JPG, and JPEG letter files are supported");
        }

        var req = await dbContext.SystemLockRequests
            .Include(r => r.TargetDepartment)
            .Include(r => r.TargetUser)
            .Include(r => r.RequestedBy)
            .Include(r => r.ReviewedBy)
            .FirstOrDefaultAsync(r => r.Id == requestId, ct)
            ?? throw new ResourceNotFoundException("SystemLockRequest", requestId);

        if (req.Status != LockRequestStatus.PENDING)
        {
            throw new BusinessRuleException("Cannot modify attachment after request has been reviewed");
        }

        var folder = Path.Combine(Path.GetFullPath(policyOptions.Value.EvidenceStorageDir), "dean-letters");
        Directory.CreateDirectory(folder);
        var storedFileName = $"letter-{req.Id}-{Guid.NewGuid():N}{ext}";
        var fullPath = Path.Combine(folder, storedFileName);

        await using (var stream = File.Create(fullPath))
        {
            await file.CopyToAsync(stream, ct);
        }

        req.LetterFileName = Path.GetFileName(file.FileName);
        req.LetterFilePath = fullPath;
        await dbContext.SaveChangesAsync(ct);

        return ToRequestResponse(req);
    }

    public async Task<(byte[] Content, string FileName, string ContentType)> GetLetterFileAsync(
        long requestId,
        CancellationToken ct = default)
    {
        if (currentUserService.UserRole is not (Role.DEAN or Role.SYSTEM_ADMIN))
        {
            throw new UnauthorizedActionException("Only Dean and System Admin may view official lock request letters");
        }

        var req = await dbContext.SystemLockRequests
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == requestId, ct)
            ?? throw new ResourceNotFoundException("SystemLockRequest", requestId);

        if (string.IsNullOrWhiteSpace(req.LetterFilePath) || !File.Exists(req.LetterFilePath))
        {
            throw new ResourceNotFoundException("Attached letter file not found for request", requestId);
        }

        var ext = Path.GetExtension(req.LetterFilePath).ToLowerInvariant();
        var contentType = ext switch
        {
            ".pdf" => "application/pdf",
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            _ => "application/octet-stream"
        };

        var bytes = await File.ReadAllBytesAsync(req.LetterFilePath, ct);
        return (bytes, req.LetterFileName ?? Path.GetFileName(req.LetterFilePath), contentType);
    }

    public async Task<PageResponse<SystemLockRequestResponse>> SearchRequestsAsync(
        LockRequestStatus? status,
        LockScopeType? scopeType,
        int page,
        int size,
        CancellationToken ct = default)
    {
        if (currentUserService.UserRole is not (Role.DEAN or Role.SYSTEM_ADMIN))
        {
            throw new UnauthorizedActionException("Only Dean and System Admin may view lock requests");
        }

        var query = dbContext.SystemLockRequests
            .AsNoTracking()
            .Include(r => r.TargetDepartment)
            .Include(r => r.TargetUser)
            .Include(r => r.RequestedBy)
            .Include(r => r.ReviewedBy)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(r => r.Status == status.Value);
        }
        if (scopeType.HasValue)
        {
            query = query.Where(r => r.ScopeType == scopeType.Value);
        }

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderByDescending(r => r.CreatedAt)
            .ThenByDescending(r => r.Id)
            .Skip(page * size)
            .Take(size)
            .ToListAsync(ct);

        return PageResponse<SystemLockRequestResponse>.From(
            items.Select(ToRequestResponse).ToList(), page, size, total);
    }

    public async Task<SystemLockRequestResponse> ReviewDecisionAsync(
        long requestId,
        ReviewSystemLockRequest decision,
        CancellationToken ct = default)
    {
        var admin = await currentUserService.GetCurrentUserAsync(ct);
        if (admin.Role != Role.SYSTEM_ADMIN)
        {
            throw new UnauthorizedActionException("Only System Admin may approve or reject lock requests");
        }

        IDbContextTransaction? tx = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct)
            : null;

        try
        {
            var req = await dbContext.SystemLockRequests
                .Include(r => r.TargetDepartment)
                .Include(r => r.TargetUser)
                .Include(r => r.RequestedBy)
                .Include(r => r.ReviewedBy)
                .FirstOrDefaultAsync(r => r.Id == requestId, ct)
                ?? throw new ResourceNotFoundException("SystemLockRequest", requestId);

            if (req.Status != LockRequestStatus.PENDING)
            {
                throw new BusinessRuleException($"Lock request is already {req.Status}");
            }

            var now = DateTimeOffset.UtcNow;
            req.ReviewedById = admin.Id;
            req.ReviewedBy = admin;
            req.ReviewedAt = now;
            req.ReviewComment = decision.Comment?.Trim();

            if (!decision.Approve)
            {
                if (string.IsNullOrWhiteSpace(decision.Comment))
                {
                    throw new BusinessRuleException("Rejection comment is required");
                }

                req.Status = LockRequestStatus.REJECTED;
                await dbContext.SaveChangesAsync(ct);

                notificationService.QueueForUser(
                    req.RequestedById,
                    $"Dean {req.RequestType} Request Rejected",
                    $"System Admin rejected letter '{req.LetterReference}': {req.ReviewComment}",
                    NotificationType.SYSTEM_LOCK,
                    "SystemLockRequest",
                    req.Id);
                await dbContext.SaveChangesAsync(ct);

                await auditLogService.RecordAsync(
                    admin,
                    $"SYSTEM_{req.RequestType}_REQUEST_REJECTED",
                    "SystemLockRequest",
                    req.Id,
                    new { letterReference = req.LetterReference, comment = req.ReviewComment },
                    ct);

                if (tx is not null) await tx.CommitAsync(ct);
                return ToRequestResponse(req);
            }

            if (req.RequestType == LockRequestAction.LOCK)
            {
                var activeExists = await dbContext.SystemLocks.AnyAsync(l =>
                    l.IsActive
                    && l.ScopeType == req.ScopeType
                    && l.TargetModule == req.TargetModule
                    && l.TargetDepartmentId == req.TargetDepartmentId
                    && l.TargetUserId == req.TargetUserId, ct);

                if (activeExists)
                {
                    throw new ConflictException("An active lock already exists for this target");
                }

                var newLock = new SystemLock
                {
                    SourceRequestId = req.Id,
                    SourceRequest = req,
                    ScopeType = req.ScopeType,
                    TargetModule = req.TargetModule,
                    TargetDepartmentId = req.TargetDepartmentId,
                    TargetDepartment = req.TargetDepartment,
                    TargetUserId = req.TargetUserId,
                    TargetUser = req.TargetUser,
                    LetterReference = req.LetterReference,
                    Reason = req.LetterSummary,
                    IsActive = true,
                    LockedById = admin.Id,
                    LockedBy = admin,
                    LockedAt = now
                };
                dbContext.SystemLocks.Add(newLock);

                if (req.ScopeType == LockScopeType.USER && req.TargetUser is not null)
                {
                    req.TargetUser.IsLocked = true;
                    req.TargetUser.Active = false;
                    req.TargetUser.LockedAt = now;
                }
                if (req.ScopeType == LockScopeType.DEPARTMENT && req.TargetDepartment is not null)
                {
                    req.TargetDepartment.Active = false;
                }
            }
            else
            {
                var matchingLocks = await dbContext.SystemLocks
                    .Where(l =>
                        l.IsActive
                        && l.ScopeType == req.ScopeType
                        && l.TargetModule == req.TargetModule
                        && l.TargetDepartmentId == req.TargetDepartmentId
                        && l.TargetUserId == req.TargetUserId)
                    .ToListAsync(ct);

                foreach (var lk in matchingLocks)
                {
                    lk.IsActive = false;
                    lk.UnlockedById = admin.Id;
                    lk.UnlockedBy = admin;
                    lk.UnlockReason = string.IsNullOrWhiteSpace(decision.Comment)
                        ? $"Unlocked per Dean letter {req.LetterReference}"
                        : decision.Comment.Trim();
                    lk.UnlockedAt = now;
                }

                if (req.ScopeType == LockScopeType.USER && req.TargetUser is not null)
                {
                    req.TargetUser.IsLocked = false;
                    req.TargetUser.Active = true;
                    req.TargetUser.LockedAt = null;
                    req.TargetUser.FailedLoginAttempts = 0;
                }
                if (req.ScopeType == LockScopeType.DEPARTMENT && req.TargetDepartment is not null)
                {
                    req.TargetDepartment.Active = true;
                }
            }

            req.Status = LockRequestStatus.APPROVED;
            await dbContext.SaveChangesAsync(ct);

            notificationService.QueueForUser(
                req.RequestedById,
                $"Dean {req.RequestType} Request Approved",
                $"System Admin approved letter '{req.LetterReference}' ({req.ScopeType}).",
                NotificationType.SYSTEM_LOCK,
                "SystemLockRequest",
                req.Id);
            await dbContext.SaveChangesAsync(ct);

            await auditLogService.RecordAsync(
                admin,
                $"SYSTEM_{req.RequestType}_APPROVED",
                "SystemLockRequest",
                req.Id,
                new { scopeType = req.ScopeType.ToString(), letterReference = req.LetterReference },
                ct);

            if (tx is not null) await tx.CommitAsync(ct);
            return ToRequestResponse(req);
        }
        catch
        {
            if (tx is not null) await tx.RollbackAsync(ct);
            throw;
        }
        finally
        {
            if (tx is not null) await tx.DisposeAsync();
        }
    }

    public async Task<SystemLockResponse> UnlockDirectAsync(
        long lockId,
        UnlockSystemLockRequest request,
        CancellationToken ct = default)
    {
        var admin = await currentUserService.GetCurrentUserAsync(ct);
        if (admin.Role != Role.SYSTEM_ADMIN)
        {
            throw new UnauthorizedActionException("Only System Admin may unlock active locks");
        }
        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            throw new BusinessRuleException("Unlock reason is required");
        }

        var lk = await dbContext.SystemLocks
            .Include(l => l.SourceRequest)
            .Include(l => l.TargetDepartment)
            .Include(l => l.TargetUser)
            .Include(l => l.LockedBy)
            .Include(l => l.UnlockedBy)
            .FirstOrDefaultAsync(l => l.Id == lockId, ct)
            ?? throw new ResourceNotFoundException("SystemLock", lockId);

        if (!lk.IsActive)
        {
            throw new BusinessRuleException("This lock is already inactive");
        }

        var now = DateTimeOffset.UtcNow;
        lk.IsActive = false;
        lk.UnlockedById = admin.Id;
        lk.UnlockedBy = admin;
        lk.UnlockReason = request.Reason.Trim();
        lk.UnlockedAt = now;

        if (lk.ScopeType == LockScopeType.USER && lk.TargetUser is not null)
        {
            lk.TargetUser.IsLocked = false;
            lk.TargetUser.Active = true;
            lk.TargetUser.LockedAt = null;
            lk.TargetUser.FailedLoginAttempts = 0;
        }
        if (lk.ScopeType == LockScopeType.DEPARTMENT && lk.TargetDepartment is not null)
        {
            lk.TargetDepartment.Active = true;
        }

        await dbContext.SaveChangesAsync(ct);

        notificationService.QueueForUser(
            lk.SourceRequest.RequestedById,
            "System Lock Lifted",
            $"System Admin lifted indefinite lock #{lk.Id} ({lk.ScopeType}, letter '{lk.LetterReference}'): {lk.UnlockReason}",
            NotificationType.SYSTEM_LOCK,
            "SystemLock",
            lk.Id);
        await dbContext.SaveChangesAsync(ct);

        await auditLogService.RecordAsync(
            admin,
            "SYSTEM_LOCK_UNLOCKED",
            "SystemLock",
            lk.Id,
            new { scopeType = lk.ScopeType.ToString(), reason = lk.UnlockReason },
            ct);

        return ToLockResponse(lk);
    }

    public async Task<PageResponse<SystemLockResponse>> SearchLocksAsync(
        bool? activeOnly,
        int page,
        int size,
        CancellationToken ct = default)
    {
        if (currentUserService.UserRole is not (Role.DEAN or Role.SYSTEM_ADMIN))
        {
            throw new UnauthorizedActionException("Only Dean and System Admin may view system locks");
        }

        var query = dbContext.SystemLocks
            .AsNoTracking()
            .Include(l => l.TargetDepartment)
            .Include(l => l.TargetUser)
            .Include(l => l.LockedBy)
            .Include(l => l.UnlockedBy)
            .AsQueryable();

        if (activeOnly == true)
        {
            query = query.Where(l => l.IsActive);
        }

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderByDescending(l => l.IsActive)
            .ThenByDescending(l => l.LockedAt)
            .Skip(page * size)
            .Take(size)
            .ToListAsync(ct);

        return PageResponse<SystemLockResponse>.From(
            items.Select(ToLockResponse).ToList(), page, size, total);
    }

    public async Task<SystemLockStatusResponse> GetPublicLockStatusAsync(CancellationToken ct = default)
    {
        var activeLocks = await dbContext.SystemLocks
            .AsNoTracking()
            .Include(l => l.TargetDepartment)
            .Include(l => l.TargetUser)
            .Include(l => l.LockedBy)
            .Include(l => l.UnlockedBy)
            .Where(l => l.IsActive)
            .OrderByDescending(l => l.LockedAt)
            .ToListAsync(ct);

        var fullSystemLocked = activeLocks.Any(l => l.ScopeType == LockScopeType.FULL_SYSTEM);
        return new SystemLockStatusResponse(fullSystemLocked, activeLocks.Select(ToLockResponse).ToList());
    }

    public async Task<string?> ResolveBlockReasonAsync(
        Role userRole,
        long? userDepartmentId,
        string requestPath,
        string? queryString = null,
        CancellationToken ct = default)
    {
        if (userRole == Role.SYSTEM_ADMIN)
        {
            return null;
        }

        var activeLocks = await dbContext.SystemLocks
            .AsNoTracking()
            .Include(l => l.TargetDepartment)
            .Where(l => l.IsActive)
            .ToListAsync(ct);

        if (activeLocks.Count == 0)
        {
            return null;
        }

        var fullLock = activeLocks.FirstOrDefault(l => l.ScopeType == LockScopeType.FULL_SYSTEM);
        if (fullLock is not null)
        {
            return $"System is deactivated and locked indefinitely per Dean letter '{fullLock.LetterReference}': {fullLock.Reason}. No user (including Dean) may access or modify anything until System Admin unlocks it.";
        }

        foreach (var deptLock in activeLocks.Where(l => l.ScopeType == LockScopeType.DEPARTMENT && l.TargetDepartmentId.HasValue))
        {
            var deptId = deptLock.TargetDepartmentId!.Value;
            bool userInLockedDept = userDepartmentId.HasValue && userDepartmentId.Value == deptId && IsDepartmentOperationalPath(requestPath);
            bool pathTargetsLockedDept = PathOrQueryTargetsDepartment(requestPath, queryString, deptId);
            if (userInLockedDept || pathTargetsLockedDept)
            {
                return $"Department '{deptLock.TargetDepartment?.Code}' is deactivated and locked indefinitely per Dean letter '{deptLock.LetterReference}': {deptLock.Reason}";
            }
        }

        var targetModule = MapPathToModule(requestPath);
        if (targetModule is not null)
        {
            var modLock = activeLocks.FirstOrDefault(l =>
                l.ScopeType == LockScopeType.MODULE
                && string.Equals(l.TargetModule, targetModule, StringComparison.OrdinalIgnoreCase));
            if (modLock is not null)
            {
                return $"Service module '{targetModule}' is deactivated and locked indefinitely per Dean letter '{modLock.LetterReference}': {modLock.Reason}";
            }
        }

        return null;
    }

    private static bool PathOrQueryTargetsDepartment(string path, string? queryString, long departmentId)
    {
        var p = path.ToLowerInvariant();
        if (p.StartsWith($"/api/departments/{departmentId}", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }
        if (!string.IsNullOrWhiteSpace(queryString)
            && !p.StartsWith("/api/system-locks", StringComparison.OrdinalIgnoreCase)
            && queryString.Contains($"departmentId={departmentId}", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }
        return false;
    }

    public static string? MapPathToModule(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        var p = path.ToLowerInvariant();
        if (p.StartsWith("/api/shelves") || p.StartsWith("/api/items") || p.StartsWith("/api/inventory")
            || p.StartsWith("/api/receiving") || p.StartsWith("/api/issuing"))
        {
            return "STORE_OPERATIONS";
        }
        if (p.StartsWith("/api/requisitions") || p.StartsWith("/api/approvals") || p.StartsWith("/api/purchases"))
        {
            return "REQUISITIONS";
        }
        if (p.StartsWith("/api/assets") || p.StartsWith("/api/maintenance") || p.StartsWith("/api/technical-inspections")
            || p.StartsWith("/api/disposals") || p.StartsWith("/api/clearances") || p.StartsWith("/api/stock-taking"))
        {
            return "ASSETS";
        }
        if (p.StartsWith("/api/workshop"))
        {
            return "WORKSHOP";
        }
        if (p.StartsWith("/api/planning") || p.StartsWith("/api/reports"))
        {
            return "PLANNING_AND_REPORTS";
        }
        return null;
    }

    private static bool IsDepartmentOperationalPath(string path)
    {
        var p = path.ToLowerInvariant();
        if (p.StartsWith("/api/auth") || p.StartsWith("/api/notifications") || p.StartsWith("/api/system-locks")
            || p.StartsWith("/api/departments") || p.StartsWith("/api/streams") || p.StartsWith("/health"))
        {
            return false;
        }
        return p.StartsWith("/api/");
    }

    private static string FormatTargetLabel(LockScopeType scope, string? module, string? deptCode, string? username) =>
        scope switch
        {
            LockScopeType.FULL_SYSTEM => "FULL_SYSTEM",
            LockScopeType.MODULE => $"MODULE:{module}",
            LockScopeType.DEPARTMENT => $"DEPARTMENT:{deptCode}",
            LockScopeType.USER => $"USER:{username}",
            _ => scope.ToString()
        };

    private static SystemLockRequestResponse ToRequestResponse(SystemLockRequest r) => new(
        r.Id,
        r.RequestType,
        r.ScopeType,
        r.TargetModule,
        r.TargetDepartmentId,
        r.TargetDepartment?.Code,
        r.TargetDepartment?.Name,
        r.TargetUserId,
        r.TargetUser?.Username,
        r.LetterReference,
        r.LetterSummary,
        r.LetterFileName,
        !string.IsNullOrWhiteSpace(r.LetterFilePath),
        r.RequestedById,
        r.RequestedBy.Username,
        r.Status,
        r.ReviewedById,
        r.ReviewedBy?.Username,
        r.ReviewComment,
        r.ReviewedAt,
        r.CreatedAt);

    private static SystemLockResponse ToLockResponse(SystemLock l) => new(
        l.Id,
        l.SourceRequestId,
        l.ScopeType,
        l.TargetModule,
        l.TargetDepartmentId,
        l.TargetDepartment?.Code,
        l.TargetDepartment?.Name,
        l.TargetUserId,
        l.TargetUser?.Username,
        l.LetterReference,
        l.Reason,
        l.IsActive,
        l.LockedById,
        l.LockedBy.Username,
        l.LockedAt,
        l.UnlockedById,
        l.UnlockedBy?.Username,
        l.UnlockReason,
        l.UnlockedAt);
}
