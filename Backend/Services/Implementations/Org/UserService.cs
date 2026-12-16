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

namespace DbptcSpms.Api.Services.Org;

public sealed class UserService(
    AppDbContext dbContext,
    DepartmentService departmentService,
    StreamService streamService,
    CurrentUserService currentUserService,
    AuditLogService auditLogService)
{
    public async Task<UserResponse> CreateAsync(CreateUserRequest request, CancellationToken ct = default)
    {
        var username = request.Username.Trim();
        var email = request.Email.Trim().ToLowerInvariant();

        if (await dbContext.Users.AnyAsync(u => u.Username.ToLower() == username.ToLower(), ct))
        {
            throw new ConflictException($"Username already exists: {username}");
        }
        if (await dbContext.Users.AnyAsync(u => u.Email.ToLower() == email, ct))
        {
            throw new ConflictException($"Email already exists: {email}");
        }

        var (department, stream) = await ResolveAndValidateScopeAsync(request.Role, request.DepartmentId, request.StreamId, ct);

        if (request.Role == Role.DEPARTMENT_HEAD && department is not null)
        {
            var existingHead = await dbContext.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u =>
                    u.DepartmentId == department.Id
                    && u.Role == Role.DEPARTMENT_HEAD
                    && u.Active, ct);
            if (existingHead is not null)
            {
                throw new ConflictException(
                    $"Department '{department.Code}' already has an active Department Head ({existingHead.Username}). Submit and approve a Dean Department Head Change Request to replace them.");
            }
        }

        var user = new User
        {
            Username = username,
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            FullName = request.FullName.Trim(),
            FatherName = request.FatherName?.Trim(),
            Role = request.Role,
            DepartmentId = department?.Id,
            Department = department,
            StreamId = stream?.Id,
            Stream = stream,
            Active = true,
            PasswordChangedAt = DateTimeOffset.UtcNow
        };
        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync(ct);

        var actor = await currentUserService.GetCurrentUserAsync(ct);
        await auditLogService.RecordAsync(actor, "USER_CREATED", "User", user.Id,
            new { username = user.Username, role = user.Role.ToString() }, ct);

        return OrgMapper.ToUserResponse(user);
    }

    public async Task<UserResponse> UpdateAsync(long id, UpdateUserRequest request, CancellationToken ct = default)
    {
        var user = await FindEntityAsync(id, ct);
        var email = request.Email.Trim().ToLowerInvariant();

        if (!user.Email.Equals(email, StringComparison.OrdinalIgnoreCase)
            && await dbContext.Users.AnyAsync(u => u.Email.ToLower() == email && u.Id != id, ct))
        {
            throw new ConflictException($"Email already exists: {email}");
        }

        var (department, stream) = await ResolveAndValidateScopeAsync(request.Role, request.DepartmentId, request.StreamId, ct);
        var actor = await currentUserService.GetCurrentUserAsync(ct);

        var targetActive = request.Active ?? user.Active;
        if (request.Role == Role.DEPARTMENT_HEAD && targetActive && department is not null)
        {
            var otherActiveHead = await dbContext.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u =>
                    u.DepartmentId == department.Id
                    && u.Role == Role.DEPARTMENT_HEAD
                    && u.Active
                    && u.Id != user.Id, ct);
            if (otherActiveHead is not null)
            {
                throw new ConflictException(
                    $"Department '{department.Code}' already has an active Department Head ({otherActiveHead.Username}). Submit and approve a Dean Department Head Change Request to replace them.");
            }
        }

        if (request.Active == false && actor.Id == user.Id)
        {
            throw new BusinessRuleException("You cannot deactivate your own user account");
        }

        user.Email = email;
        user.FullName = request.FullName.Trim();
        if (request.FatherName is not null)
        {
            user.FatherName = request.FatherName.Trim();
        }
        user.Role = request.Role;
        user.DepartmentId = department?.Id;
        user.Department = department;
        user.StreamId = stream?.Id;
        user.Stream = stream;
        if (request.Active.HasValue)
        {
            user.Active = request.Active.Value;
        }
        await dbContext.SaveChangesAsync(ct);

        await auditLogService.RecordAsync(actor, "USER_UPDATED", "User", user.Id,
            new { role = user.Role.ToString(), active = user.Active }, ct);

        return OrgMapper.ToUserResponse(user);
    }

    public async Task<UserResponse> UpdateStatusAsync(long id, bool active, CancellationToken ct = default)
    {
        var user = await FindEntityAsync(id, ct);
        var actor = await currentUserService.GetCurrentUserAsync(ct);

        if (!active && actor.Id == user.Id)
        {
            throw new BusinessRuleException("You cannot deactivate your own user account");
        }

        user.Active = active;
        await dbContext.SaveChangesAsync(ct);

        await auditLogService.RecordAsync(actor, active ? "USER_ACTIVATED" : "USER_DEACTIVATED", "User", user.Id,
            new { username = user.Username }, ct);

        return OrgMapper.ToUserResponse(user);
    }

    public async Task<UserResponse> GetByIdAsync(long id, CancellationToken ct = default)
    {
        var user = await FindEntityAsync(id, ct);
        if (currentUserService.UserRole == Role.DEPARTMENT_HEAD)
        {
            if (!currentUserService.DepartmentId.HasValue || user.DepartmentId != currentUserService.DepartmentId.Value)
            {
                throw new UnauthorizedActionException("Department Head may only view users in their own department");
            }
        }
        return OrgMapper.ToUserResponse(user);
    }

    public async Task<PageResponse<UserResponse>> SearchAsync(
        string? search,
        Role? role,
        long? departmentId,
        bool? active,
        int page,
        int size,
        CancellationToken ct = default)
    {
        var effectiveDepartmentId = departmentId;
        if (currentUserService.UserRole == Role.DEPARTMENT_HEAD)
        {
            var callerDeptId = currentUserService.DepartmentId
                ?? throw new UnauthorizedActionException("Department Head is not assigned to a department");
            if (departmentId.HasValue && departmentId.Value != callerDeptId)
            {
                throw new UnauthorizedActionException("Department Head may only list users in their own department");
            }
            effectiveDepartmentId = callerDeptId;
        }

        var query = dbContext.Users
            .AsNoTracking()
            .Include(u => u.Department)
            .Include(u => u.Stream)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(u =>
                u.Username.ToLower().Contains(term)
                || u.FullName.ToLower().Contains(term)
                || u.Email.ToLower().Contains(term));
        }
        if (role.HasValue)
        {
            query = query.Where(u => u.Role == role.Value);
        }
        if (effectiveDepartmentId.HasValue)
        {
            query = query.Where(u => u.DepartmentId == effectiveDepartmentId.Value);
        }
        if (active.HasValue)
        {
            query = query.Where(u => u.Active == active.Value);
        }

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderBy(u => u.Username)
            .Skip(page * size)
            .Take(size)
            .ToListAsync(ct);

        return PageResponse<UserResponse>.From(items.Select(OrgMapper.ToUserResponse).ToList(), page, size, total);
    }

    public async Task<User> FindEntityAsync(long id, CancellationToken ct = default) =>
        await dbContext.Users
            .Include(u => u.Department)
            .Include(u => u.Stream)
            .FirstOrDefaultAsync(u => u.Id == id, ct)
        ?? throw new ResourceNotFoundException("User", id);

    private async Task<(Department? Department, AcademicStream? Stream)> ResolveAndValidateScopeAsync(
        Role role,
        long? departmentId,
        long? streamId,
        CancellationToken ct)
    {
        var department = departmentId.HasValue ? await departmentService.FindEntityAsync(departmentId.Value, ct) : null;
        var stream = streamId.HasValue ? await streamService.FindEntityAsync(streamId.Value, ct) : null;

        switch (role)
        {
            case Role.STREAM:
            case Role.SHOP_ASSISTANT:
                if (stream is null)
                {
                    throw new BusinessRuleException($"{role} users must be assigned to a stream");
                }
                if (department is not null && stream.DepartmentId != department.Id)
                {
                    throw new BusinessRuleException("Assigned stream does not belong to the specified department");
                }
                department = stream.Department;
                break;

            case Role.DEPARTMENT_HEAD:
                if (department is null)
                {
                    throw new BusinessRuleException("DEPARTMENT_HEAD users must be assigned to a department");
                }
                if (stream is not null)
                {
                    throw new BusinessRuleException("DEPARTMENT_HEAD users must not be assigned to a specific stream");
                }
                break;

            case Role.DEAN:
            case Role.FINANCE_OFFICER:
            case Role.STORE_OFFICER:
            case Role.TECHNICAL_COMMITTEE:
            case Role.SYSTEM_ADMIN:
                if (stream is not null)
                {
                    throw new BusinessRuleException($"{role} users must not be assigned to a stream");
                }
                break;
        }

        return (department, stream);
    }
}
