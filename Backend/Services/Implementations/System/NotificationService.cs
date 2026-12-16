using DbptcSpms.Api.Common;
using DbptcSpms.Api.Data;
using DbptcSpms.Api.Domain.Entities;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Exceptions;
using DbptcSpms.Api.Security;
using Microsoft.EntityFrameworkCore;

namespace DbptcSpms.Api.Services.System;

public sealed class NotificationService(AppDbContext dbContext, CurrentUserService currentUserService)
{
    public void QueueForUser(
        long recipientId,
        string title,
        string message,
        NotificationType type,
        string? referenceType = null,
        long? referenceId = null)
    {
        dbContext.Notifications.Add(new Notification
        {
            RecipientId = recipientId,
            Title = title,
            Message = message,
            NotificationType = type,
            ReferenceType = referenceType,
            ReferenceId = referenceId,
            IsRead = false
        });
    }

    public async Task QueueForRoleAsync(
        Role role,
        string title,
        string message,
        NotificationType type,
        string? referenceType = null,
        long? referenceId = null,
        CancellationToken ct = default)
    {
        var recipientIds = await dbContext.Users
            .Where(u => u.Role == role && u.Active)
            .Select(u => u.Id)
            .ToListAsync(ct);

        foreach (var recipientId in recipientIds)
        {
            QueueForUser(recipientId, title, message, type, referenceType, referenceId);
        }
    }

    public async Task<PageResponse<NotificationResponse>> GetMyNotificationsAsync(
        bool? unreadOnly,
        int page,
        int size,
        CancellationToken ct = default)
    {
        var userId = currentUserService.UserId;
        var query = dbContext.Notifications
            .AsNoTracking()
            .Where(n => n.RecipientId == userId);

        if (unreadOnly == true)
        {
            query = query.Where(n => !n.IsRead);
        }

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderByDescending(n => n.CreatedAt)
            .ThenByDescending(n => n.Id)
            .Skip(page * size)
            .Take(size)
            .Select(n => new NotificationResponse(
                n.Id,
                n.Title,
                n.Message,
                n.NotificationType,
                n.ReferenceType,
                n.ReferenceId,
                n.IsRead,
                n.ReadAt,
                n.CreatedAt))
            .ToListAsync(ct);

        return PageResponse<NotificationResponse>.From(items, page, size, total);
    }

    public async Task<UnreadCountResponse> GetUnreadCountAsync(CancellationToken ct = default)
    {
        var count = await dbContext.Notifications
            .LongCountAsync(n => n.RecipientId == currentUserService.UserId && !n.IsRead, ct);
        return new UnreadCountResponse(count);
    }

    public async Task<NotificationResponse> MarkReadAsync(long notificationId, CancellationToken ct = default)
    {
        var notification = await dbContext.Notifications
            .FirstOrDefaultAsync(n => n.Id == notificationId, ct)
            ?? throw new ResourceNotFoundException("Notification", notificationId);

        if (notification.RecipientId != currentUserService.UserId)
        {
            throw new UnauthorizedActionException("You may only mark your own notifications as read");
        }

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            notification.ReadAt = DateTimeOffset.UtcNow;
            await dbContext.SaveChangesAsync(ct);
        }

        return new NotificationResponse(
            notification.Id,
            notification.Title,
            notification.Message,
            notification.NotificationType,
            notification.ReferenceType,
            notification.ReferenceId,
            notification.IsRead,
            notification.ReadAt,
            notification.CreatedAt);
    }

    public async Task<int> MarkAllReadAsync(CancellationToken ct = default)
    {
        var unread = await dbContext.Notifications
            .Where(n => n.RecipientId == currentUserService.UserId && !n.IsRead)
            .ToListAsync(ct);

        var now = DateTimeOffset.UtcNow;
        foreach (var n in unread)
        {
            n.IsRead = true;
            n.ReadAt = now;
        }
        await dbContext.SaveChangesAsync(ct);
        return unread.Count;
    }
}
