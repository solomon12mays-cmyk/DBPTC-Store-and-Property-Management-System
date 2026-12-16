using DbptcSpms.Api.Common;
using DbptcSpms.Api.Data;
using DbptcSpms.Api.Domain.Entities;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Exceptions;
using DbptcSpms.Api.Mappers;
using DbptcSpms.Api.Security;
using DbptcSpms.Api.Services.System;
using Microsoft.EntityFrameworkCore;

namespace DbptcSpms.Api.Services.Org;

public sealed class DepartmentService(
    AppDbContext dbContext,
    CurrentUserService currentUserService,
    AuditLogService auditLogService)
{
    public async Task<DepartmentResponse> CreateAsync(DepartmentRequest request, CancellationToken ct = default)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        var name = request.Name.Trim();

        if (await dbContext.Departments.AnyAsync(d => d.Code.ToUpper() == code, ct))
        {
            throw new ConflictException($"Department code already exists: {code}");
        }
        if (await dbContext.Departments.AnyAsync(d => d.Name.ToLower() == name.ToLower(), ct))
        {
            throw new ConflictException($"Department name already exists: {name}");
        }

        var department = new Department
        {
            Code = code,
            Name = name,
            Description = request.Description,
            StaffCount = request.StaffCount ?? 0,
            Active = request.Active ?? true
        };
        dbContext.Departments.Add(department);
        await dbContext.SaveChangesAsync(ct);

        var actor = await currentUserService.GetCurrentUserAsync(ct);
        await auditLogService.RecordAsync(actor, "DEPARTMENT_CREATED", "Department", department.Id,
            new { code = department.Code, staffCount = department.StaffCount }, ct);

        return OrgMapper.ToDepartmentResponse(department);
    }

    public async Task<DepartmentResponse> UpdateAsync(long id, DepartmentRequest request, CancellationToken ct = default)
    {
        var department = await FindEntityAsync(id, ct);
        var code = request.Code.Trim().ToUpperInvariant();
        var name = request.Name.Trim();

        if (!department.Code.Equals(code, StringComparison.OrdinalIgnoreCase)
            && await dbContext.Departments.AnyAsync(d => d.Code.ToUpper() == code && d.Id != id, ct))
        {
            throw new ConflictException($"Department code already exists: {code}");
        }
        if (!department.Name.Equals(name, StringComparison.OrdinalIgnoreCase)
            && await dbContext.Departments.AnyAsync(d => d.Name.ToLower() == name.ToLower() && d.Id != id, ct))
        {
            throw new ConflictException($"Department name already exists: {name}");
        }

        department.Code = code;
        department.Name = name;
        department.Description = request.Description;
        if (request.StaffCount.HasValue)
        {
            department.StaffCount = request.StaffCount.Value;
        }
        if (request.Active.HasValue)
        {
            department.Active = request.Active.Value;
        }
        await dbContext.SaveChangesAsync(ct);

        var actor = await currentUserService.GetCurrentUserAsync(ct);
        await auditLogService.RecordAsync(actor, "DEPARTMENT_UPDATED", "Department", department.Id,
            new { code = department.Code, staffCount = department.StaffCount, active = department.Active }, ct);

        return OrgMapper.ToDepartmentResponse(department);
    }

    public async Task<DepartmentResponse> UpdateStaffCountAsync(long id, UpdateStaffCountRequest request, CancellationToken ct = default)
    {
        var department = await FindEntityAsync(id, ct);
        var previousCount = department.StaffCount;
        department.StaffCount = request.StaffCount;
        await dbContext.SaveChangesAsync(ct);

        var actor = await currentUserService.GetCurrentUserAsync(ct);
        await auditLogService.RecordAsync(actor, "DEPARTMENT_STAFF_COUNT_UPDATED", "Department", department.Id,
            new { previousStaffCount = previousCount, newStaffCount = department.StaffCount }, ct);

        return OrgMapper.ToDepartmentResponse(department);
    }

    public async Task<DepartmentResponse> GetByIdAsync(long id, CancellationToken ct = default)
    {
        var department = await FindEntityAsync(id, ct);
        return OrgMapper.ToDepartmentResponse(department);
    }

    public async Task<PageResponse<DepartmentResponse>> SearchAsync(
        string? search,
        bool? active,
        int page,
        int size,
        CancellationToken ct = default)
    {
        var query = dbContext.Departments.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(d => d.Code.ToLower().Contains(term) || d.Name.ToLower().Contains(term));
        }
        if (active.HasValue)
        {
            query = query.Where(d => d.Active == active.Value);
        }

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderBy(d => d.Name)
            .Skip(page * size)
            .Take(size)
            .Select(d => OrgMapper.ToDepartmentResponse(d))
            .ToListAsync(ct);

        return PageResponse<DepartmentResponse>.From(items, page, size, total);
    }

    public async Task<Department> FindEntityAsync(long id, CancellationToken ct = default) =>
        await dbContext.Departments.FirstOrDefaultAsync(d => d.Id == id, ct)
        ?? throw new ResourceNotFoundException("Department", id);
}
