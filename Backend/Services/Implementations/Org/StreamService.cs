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

public sealed class StreamService(
    AppDbContext dbContext,
    DepartmentService departmentService,
    CurrentUserService currentUserService,
    AuditLogService auditLogService)
{
    public async Task<StreamResponse> CreateAsync(StreamRequest request, CancellationToken ct = default)
    {
        var department = await departmentService.FindEntityAsync(request.DepartmentId, ct);
        var code = request.Code.Trim().ToUpperInvariant();

        if (await dbContext.Streams.AnyAsync(s => s.DepartmentId == department.Id && s.Code.ToUpper() == code, ct))
        {
            throw new ConflictException($"Stream code '{code}' already exists in department {department.Code}");
        }

        var stream = new AcademicStream
        {
            DepartmentId = department.Id,
            Department = department,
            Code = code,
            Name = request.Name.Trim(),
            Description = request.Description,
            Active = request.Active ?? true
        };
        dbContext.Streams.Add(stream);
        await dbContext.SaveChangesAsync(ct);

        var actor = await currentUserService.GetCurrentUserAsync(ct);
        await auditLogService.RecordAsync(actor, "STREAM_CREATED", "Stream", stream.Id,
            new { code = stream.Code, departmentId = department.Id }, ct);

        return OrgMapper.ToStreamResponse(stream);
    }

    public async Task<StreamResponse> UpdateAsync(long id, StreamRequest request, CancellationToken ct = default)
    {
        var stream = await FindEntityAsync(id, ct);
        var department = await departmentService.FindEntityAsync(request.DepartmentId, ct);
        var code = request.Code.Trim().ToUpperInvariant();

        if ((stream.DepartmentId != department.Id || !stream.Code.Equals(code, StringComparison.OrdinalIgnoreCase))
            && await dbContext.Streams.AnyAsync(s => s.DepartmentId == department.Id && s.Code.ToUpper() == code && s.Id != id, ct))
        {
            throw new ConflictException($"Stream code '{code}' already exists in department {department.Code}");
        }

        stream.DepartmentId = department.Id;
        stream.Department = department;
        stream.Code = code;
        stream.Name = request.Name.Trim();
        stream.Description = request.Description;
        if (request.Active.HasValue)
        {
            stream.Active = request.Active.Value;
        }
        await dbContext.SaveChangesAsync(ct);

        var actor = await currentUserService.GetCurrentUserAsync(ct);
        await auditLogService.RecordAsync(actor, "STREAM_UPDATED", "Stream", stream.Id,
            new { code = stream.Code, departmentId = department.Id, active = stream.Active }, ct);

        return OrgMapper.ToStreamResponse(stream);
    }

    public async Task<StreamResponse> GetByIdAsync(long id, CancellationToken ct = default)
    {
        var stream = await FindEntityAsync(id, ct);
        return OrgMapper.ToStreamResponse(stream);
    }

    public async Task<PageResponse<StreamResponse>> SearchAsync(
        long? departmentId,
        string? search,
        bool? active,
        int page,
        int size,
        CancellationToken ct = default)
    {
        var query = dbContext.Streams.AsNoTracking().Include(s => s.Department).AsQueryable();
        if (departmentId.HasValue)
        {
            query = query.Where(s => s.DepartmentId == departmentId.Value);
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(s => s.Code.ToLower().Contains(term) || s.Name.ToLower().Contains(term));
        }
        if (active.HasValue)
        {
            query = query.Where(s => s.Active == active.Value);
        }

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderBy(s => s.Name)
            .Skip(page * size)
            .Take(size)
            .ToListAsync(ct);

        return PageResponse<StreamResponse>.From(items.Select(OrgMapper.ToStreamResponse).ToList(), page, size, total);
    }

    public async Task<AcademicStream> FindEntityAsync(long id, CancellationToken ct = default) =>
        await dbContext.Streams.Include(s => s.Department).FirstOrDefaultAsync(s => s.Id == id, ct)
        ?? throw new ResourceNotFoundException("Stream", id);
}
