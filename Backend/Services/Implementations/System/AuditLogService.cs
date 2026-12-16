using System.Text.Json;
using DbptcSpms.Api.Common;
using DbptcSpms.Api.Data;
using DbptcSpms.Api.Domain.Entities;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using Microsoft.EntityFrameworkCore;

namespace DbptcSpms.Api.Services.System;

public sealed class AuditLogService(AppDbContext dbContext, IHttpContextAccessor httpContextAccessor)
{
    public async Task RecordAsync(
        User? actor,
        string action,
        string entityType,
        long? entityId,
        object? details = null,
        CancellationToken ct = default)
    {
        var entry = new AuditLog
        {
            ActorId = actor?.Id,
            ActorUsername = actor?.Username,
            ActorRole = actor?.Role,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            DetailsJson = details is null ? null : JsonSerializer.Serialize(details),
            IpAddress = ResolveClientIp()
        };
        dbContext.AuditLogs.Add(entry);
        await dbContext.SaveChangesAsync(ct);
    }

    public async Task RecordAnonymousAsync(
        string username,
        Role? role,
        string action,
        string entityType,
        long? entityId,
        object? details = null,
        CancellationToken ct = default)
    {
        var entry = new AuditLog
        {
            ActorUsername = username,
            ActorRole = role,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            DetailsJson = details is null ? null : JsonSerializer.Serialize(details),
            IpAddress = ResolveClientIp()
        };
        dbContext.AuditLogs.Add(entry);
        await dbContext.SaveChangesAsync(ct);
    }

    public async Task<PageResponse<AuditLogResponse>> SearchAsync(
        string? actorUsername,
        string? action,
        string? entityType,
        long? entityId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        int page,
        int size,
        CancellationToken ct = default)
    {
        var query = dbContext.AuditLogs.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(actorUsername))
        {
            var term = actorUsername.Trim().ToLowerInvariant();
            query = query.Where(a => a.ActorUsername != null && a.ActorUsername.ToLower().Contains(term));
        }
        if (!string.IsNullOrWhiteSpace(action))
        {
            var term = action.Trim().ToLowerInvariant();
            query = query.Where(a => a.Action.ToLower().Contains(term));
        }
        if (!string.IsNullOrWhiteSpace(entityType))
        {
            var term = entityType.Trim().ToLowerInvariant();
            query = query.Where(a => a.EntityType.ToLower() == term);
        }
        if (entityId.HasValue)
        {
            query = query.Where(a => a.EntityId == entityId.Value);
        }
        if (from.HasValue)
        {
            query = query.Where(a => a.CreatedAt >= from.Value);
        }
        if (to.HasValue)
        {
            query = query.Where(a => a.CreatedAt <= to.Value);
        }

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderByDescending(a => a.CreatedAt)
            .ThenByDescending(a => a.Id)
            .Skip(page * size)
            .Take(size)
            .Select(a => new AuditLogResponse(
                a.Id,
                a.ActorId,
                a.ActorUsername,
                a.ActorRole,
                a.Action,
                a.EntityType,
                a.EntityId,
                a.DetailsJson,
                a.IpAddress,
                a.CreatedAt))
            .ToListAsync(ct);

        return PageResponse<AuditLogResponse>.From(items, page, size, total);
    }

    private string? ResolveClientIp()
    {
        var context = httpContextAccessor.HttpContext;
        if (context is null)
        {
            return null;
        }
        var forwarded = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(forwarded))
        {
            return forwarded.Split(',')[0].Trim();
        }
        return context.Connection.RemoteIpAddress?.ToString();
    }
}
