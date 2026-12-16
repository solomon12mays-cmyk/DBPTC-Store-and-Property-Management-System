using System.Data;
using DbptcSpms.Api.Common;
using DbptcSpms.Api.Data;
using DbptcSpms.Api.Domain.Entities;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Exceptions;
using DbptcSpms.Api.Security;
using DbptcSpms.Api.Services.System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace DbptcSpms.Api.Services.Org;

public sealed class DepartmentHeadChangeService(
    AppDbContext dbContext,
    DepartmentService departmentService,
    StreamService streamService,
    CurrentUserService currentUserService,
    NotificationService notificationService,
    AuditLogService auditLogService)
{
    public async Task<DepartmentHeadChangeRequestResponse> SubmitRequestAsync(
        CreateDepartmentHeadChangeRequest request,
        CancellationToken ct = default)
    {
        var dean = await currentUserService.GetCurrentUserAsync(ct);
        if (dean.Role != Role.DEAN)
        {
            throw new UnauthorizedActionException("Only the Dean may submit a Department Head change request");
        }

        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            throw new BusinessRuleException("Reason for Department Head change is required");
        }

        var department = await departmentService.FindEntityAsync(request.DepartmentId, ct);
        if (!department.Active)
        {
            throw new BusinessRuleException($"Department '{department.Code}' is inactive");
        }

        if (await dbContext.DepartmentHeadChangeRequests.AnyAsync(
                r => r.DepartmentId == department.Id && r.Status == DepartmentHeadChangeStatus.PENDING, ct))
        {
            throw new ConflictException($"A pending Department Head change request already exists for {department.Code}");
        }

        var currentHead = await dbContext.Users
            .FirstOrDefaultAsync(u =>
                u.DepartmentId == department.Id
                && u.Role == Role.DEPARTMENT_HEAD
                && u.Active, ct);

        User? proposedUser = null;
        string? proposedUsername = null;
        string? proposedEmail = null;
        string? proposedFullName = null;
        string? proposedFatherName = null;

        if (request.ProposedUserId.HasValue)
        {
            proposedUser = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == request.ProposedUserId.Value, ct)
                ?? throw new ResourceNotFoundException("User", request.ProposedUserId.Value);

            if (!proposedUser.Active || proposedUser.IsLocked)
            {
                throw new BusinessRuleException($"Proposed user '{proposedUser.Username}' must be active and unlocked");
            }
            if (proposedUser.Role is Role.SYSTEM_ADMIN or Role.DEAN)
            {
                throw new BusinessRuleException($"Cannot reassign {proposedUser.Role} account via Department Head change");
            }
            if (proposedUser.Role == Role.DEPARTMENT_HEAD && proposedUser.DepartmentId == department.Id)
            {
                throw new BusinessRuleException($"User '{proposedUser.Username}' is already the active Department Head for {department.Code}");
            }

            proposedUsername = proposedUser.Username;
            proposedEmail = proposedUser.Email;
            proposedFullName = proposedUser.FullName;
            proposedFatherName = proposedUser.FatherName;
        }
        else
        {
            if (string.IsNullOrWhiteSpace(request.ProposedUsername)
                || string.IsNullOrWhiteSpace(request.ProposedEmail)
                || string.IsNullOrWhiteSpace(request.ProposedFullName))
            {
                throw new BusinessRuleException(
                    "Select an existing user or provide username, email, and full name for the new Department Head");
            }

            proposedUsername = request.ProposedUsername.Trim();
            proposedEmail = request.ProposedEmail.Trim().ToLowerInvariant();
            proposedFullName = request.ProposedFullName.Trim();
            proposedFatherName = request.ProposedFatherName?.Trim();

            if (await dbContext.Users.AnyAsync(u => u.Username.ToLower() == proposedUsername.ToLower(), ct))
            {
                throw new ConflictException($"Username already exists: {proposedUsername}");
            }
            if (await dbContext.Users.AnyAsync(u => u.Email.ToLower() == proposedEmail.ToLower(), ct))
            {
                throw new ConflictException($"Email already exists: {proposedEmail}");
            }
        }

        AcademicStream? newStreamForPrev = null;
        if (request.PreviousHeadAction == PreviousHeadAction.REASSIGN_TO_STREAM)
        {
            if (!request.PreviousHeadNewStreamId.HasValue)
            {
                throw new BusinessRuleException("Target stream is required when reassigning previous head to a stream");
            }
            newStreamForPrev = await streamService.FindEntityAsync(request.PreviousHeadNewStreamId.Value, ct);
            if (!newStreamForPrev.Active)
            {
                throw new BusinessRuleException($"Stream '{newStreamForPrev.Code}' is inactive");
            }
        }

        var entity = new DepartmentHeadChangeRequest
        {
            DepartmentId = department.Id,
            Department = department,
            RequestedById = dean.Id,
            RequestedBy = dean,
            CurrentHeadUserId = currentHead?.Id,
            CurrentHeadUser = currentHead,
            ProposedUserId = proposedUser?.Id,
            ProposedUser = proposedUser,
            ProposedUsername = proposedUsername,
            ProposedEmail = proposedEmail,
            ProposedFullName = proposedFullName,
            ProposedFatherName = proposedFatherName,
            PreviousHeadAction = request.PreviousHeadAction,
            PreviousHeadNewStreamId = newStreamForPrev?.Id,
            PreviousHeadNewStream = newStreamForPrev,
            Reason = request.Reason.Trim(),
            Status = DepartmentHeadChangeStatus.PENDING
        };

        dbContext.DepartmentHeadChangeRequests.Add(entity);
        await dbContext.SaveChangesAsync(ct);

        await notificationService.QueueForRoleAsync(
            Role.SYSTEM_ADMIN,
            "Department Head Change Request",
            $"Dean '{dean.Username}' requested a Department Head update for {department.Code} ({department.Name}) -> '{proposedUsername}'.",
            NotificationType.DEPT_HEAD_CHANGE,
            "DepartmentHeadChangeRequest",
            entity.Id,
            ct);
        await dbContext.SaveChangesAsync(ct);

        await auditLogService.RecordAsync(
            dean,
            "DEPT_HEAD_CHANGE_REQUESTED",
            "DepartmentHeadChangeRequest",
            entity.Id,
            new { departmentCode = department.Code, proposedUsername },
            ct);

        return ToResponse(entity);
    }

    public async Task<PageResponse<DepartmentHeadChangeRequestResponse>> SearchAsync(
        DepartmentHeadChangeStatus? status,
        long? departmentId,
        int page,
        int size,
        CancellationToken ct = default)
    {
        if (currentUserService.UserRole is not (Role.DEAN or Role.SYSTEM_ADMIN))
        {
            throw new UnauthorizedActionException("Only Dean and System Admin may view Department Head change requests");
        }

        var query = dbContext.DepartmentHeadChangeRequests
            .AsNoTracking()
            .Include(r => r.Department)
            .Include(r => r.RequestedBy)
            .Include(r => r.CurrentHeadUser)
            .Include(r => r.ProposedUser)
            .Include(r => r.PreviousHeadNewStream)
            .Include(r => r.ReviewedBy)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(r => r.Status == status.Value);
        }
        if (departmentId.HasValue)
        {
            query = query.Where(r => r.DepartmentId == departmentId.Value);
        }

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderByDescending(r => r.CreatedAt)
            .ThenByDescending(r => r.Id)
            .Skip(page * size)
            .Take(size)
            .ToListAsync(ct);

        return PageResponse<DepartmentHeadChangeRequestResponse>.From(
            items.Select(ToResponse).ToList(),
            page,
            size,
            total);
    }

    public async Task<DepartmentHeadChangeDecisionResponse> ReviewDecisionAsync(
        long requestId,
        ReviewDepartmentHeadChangeRequest decision,
        CancellationToken ct = default)
    {
        var admin = await currentUserService.GetCurrentUserAsync(ct);
        if (admin.Role != Role.SYSTEM_ADMIN)
        {
            throw new UnauthorizedActionException("Only System Admin may approve or execute Department Head changes");
        }

        IDbContextTransaction? tx = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct)
            : null;

        try
        {
            var req = await dbContext.DepartmentHeadChangeRequests
                .Include(r => r.Department)
                .Include(r => r.RequestedBy)
                .Include(r => r.CurrentHeadUser)
                .Include(r => r.ProposedUser)
                .Include(r => r.PreviousHeadNewStream)
                .Include(r => r.ReviewedBy)
                .FirstOrDefaultAsync(r => r.Id == requestId, ct)
                ?? throw new ResourceNotFoundException("DepartmentHeadChangeRequest", requestId);

            if (req.Status != DepartmentHeadChangeStatus.PENDING)
            {
                throw new BusinessRuleException($"Department Head change request is already {req.Status}");
            }

            req.ReviewedById = admin.Id;
            req.ReviewedBy = admin;
            req.ReviewedAt = DateTimeOffset.UtcNow;
            req.ReviewComment = decision.Comment?.Trim();

            if (!decision.Approve)
            {
                if (string.IsNullOrWhiteSpace(decision.Comment))
                {
                    throw new BusinessRuleException("Rejection comment is required");
                }

                req.Status = DepartmentHeadChangeStatus.REJECTED;
                await dbContext.SaveChangesAsync(ct);

                notificationService.QueueForUser(
                    req.RequestedById,
                    "Department Head Request Rejected",
                    $"Your Department Head change request for {req.Department.Code} was rejected by System Admin: {req.ReviewComment}",
                    NotificationType.DEPT_HEAD_CHANGE,
                    "DepartmentHeadChangeRequest",
                    req.Id);
                await dbContext.SaveChangesAsync(ct);

                await auditLogService.RecordAsync(
                    admin,
                    "DEPT_HEAD_CHANGE_REJECTED",
                    "DepartmentHeadChangeRequest",
                    req.Id,
                    new { departmentCode = req.Department.Code, comment = req.ReviewComment },
                    ct);

                if (tx is not null) await tx.CommitAsync(ct);
                return new DepartmentHeadChangeDecisionResponse(ToResponse(req), null);
            }

            var outgoingHeads = await dbContext.Users
                .Where(u => u.DepartmentId == req.DepartmentId
                    && u.Role == Role.DEPARTMENT_HEAD
                    && u.Active
                    && (!req.ProposedUserId.HasValue || u.Id != req.ProposedUserId.Value))
                .ToListAsync(ct);

            foreach (var oldHead in outgoingHeads)
            {
                if (req.PreviousHeadAction == PreviousHeadAction.REASSIGN_TO_STREAM && req.PreviousHeadNewStream is not null)
                {
                    oldHead.Role = Role.STREAM;
                    oldHead.StreamId = req.PreviousHeadNewStream.Id;
                    oldHead.Stream = req.PreviousHeadNewStream;
                    oldHead.DepartmentId = req.PreviousHeadNewStream.DepartmentId;
                }
                else
                {
                    oldHead.Active = false;
                }
            }

            string? temporaryPassword = null;
            User incomingHead;

            if (req.ProposedUserId.HasValue)
            {
                incomingHead = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == req.ProposedUserId.Value, ct)
                    ?? throw new ResourceNotFoundException("User", req.ProposedUserId.Value);

                if (!incomingHead.Active || incomingHead.IsLocked)
                {
                    throw new BusinessRuleException($"Proposed user '{incomingHead.Username}' is inactive or locked");
                }
                if (incomingHead.Role is Role.SYSTEM_ADMIN or Role.DEAN)
                {
                    throw new BusinessRuleException($"Cannot reassign {incomingHead.Role} account via Department Head change");
                }

                incomingHead.Role = Role.DEPARTMENT_HEAD;
                incomingHead.DepartmentId = req.DepartmentId;
                incomingHead.Department = req.Department;
                incomingHead.StreamId = null;
                incomingHead.Stream = null;
                incomingHead.Active = true;
            }
            else
            {
                var username = req.ProposedUsername?.Trim()
                    ?? throw new BusinessRuleException("Proposed username is missing");
                var email = req.ProposedEmail?.Trim().ToLowerInvariant()
                    ?? throw new BusinessRuleException("Proposed email is missing");
                var fullName = req.ProposedFullName?.Trim()
                    ?? throw new BusinessRuleException("Proposed full name is missing");

                if (await dbContext.Users.AnyAsync(u => u.Username.ToLower() == username.ToLower(), ct))
                {
                    throw new ConflictException($"Username already exists: {username}");
                }
                if (await dbContext.Users.AnyAsync(u => u.Email.ToLower() == email.ToLower(), ct))
                {
                    throw new ConflictException($"Email already exists: {email}");
                }

                temporaryPassword = $"{username}2219";
                incomingHead = new User
                {
                    Username = username,
                    Email = email,
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(temporaryPassword),
                    FullName = fullName,
                    FatherName = req.ProposedFatherName?.Trim(),
                    Role = Role.DEPARTMENT_HEAD,
                    DepartmentId = req.DepartmentId,
                    Department = req.Department,
                    StreamId = null,
                    Active = true,
                    MustChangePassword = true,
                    PasswordChangedAt = DateTimeOffset.UtcNow
                };
                dbContext.Users.Add(incomingHead);
                await dbContext.SaveChangesAsync(ct);

                req.ProposedUserId = incomingHead.Id;
                req.ProposedUser = incomingHead;
            }

            req.Status = DepartmentHeadChangeStatus.APPROVED;
            await dbContext.SaveChangesAsync(ct);

            notificationService.QueueForUser(
                req.RequestedById,
                "Department Head Change Approved",
                $"System Admin approved and updated the Department Head for {req.Department.Code} to '{incomingHead.Username}'.",
                NotificationType.DEPT_HEAD_CHANGE,
                "DepartmentHeadChangeRequest",
                req.Id);

            notificationService.QueueForUser(
                incomingHead.Id,
                "Assigned as Department Head",
                $"You have been assigned as Department Head for {req.Department.Code} ({req.Department.Name}).",
                NotificationType.DEPT_HEAD_CHANGE,
                "DepartmentHeadChangeRequest",
                req.Id);

            await dbContext.SaveChangesAsync(ct);

            await auditLogService.RecordAsync(
                admin,
                "DEPT_HEAD_CHANGE_APPROVED",
                "DepartmentHeadChangeRequest",
                req.Id,
                new
                {
                    departmentCode = req.Department.Code,
                    newHeadUsername = incomingHead.Username,
                    previousHeadAction = req.PreviousHeadAction.ToString()
                },
                ct);

            if (tx is not null) await tx.CommitAsync(ct);
            return new DepartmentHeadChangeDecisionResponse(ToResponse(req), temporaryPassword);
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

    private static DepartmentHeadChangeRequestResponse ToResponse(DepartmentHeadChangeRequest r) => new(
        r.Id,
        r.DepartmentId,
        r.Department.Code,
        r.Department.Name,
        r.RequestedById,
        r.RequestedBy.Username,
        r.CurrentHeadUserId,
        r.CurrentHeadUser?.Username,
        r.CurrentHeadUser?.FullName,
        r.ProposedUserId,
        r.ProposedUser?.Username ?? r.ProposedUsername,
        r.ProposedUser?.Email ?? r.ProposedEmail,
        r.ProposedUser?.FullName ?? r.ProposedFullName,
        r.ProposedUser?.FatherName ?? r.ProposedFatherName,
        r.PreviousHeadAction,
        r.PreviousHeadNewStreamId,
        r.PreviousHeadNewStream?.Code,
        r.Reason,
        r.Status,
        r.ReviewedById,
        r.ReviewedBy?.Username,
        r.ReviewComment,
        r.ReviewedAt,
        r.CreatedAt);
}
