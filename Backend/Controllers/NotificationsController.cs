using DbptcSpms.Api.Common;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Services.System;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DbptcSpms.Api.Controllers;

[ApiController]
[Route("api/notifications")]
[Authorize]
public sealed class NotificationsController(NotificationService notificationService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PageResponse<NotificationResponse>>>> GetMine(
        [FromQuery] bool? unreadOnly,
        [FromQuery] int page = 0,
        [FromQuery] int size = 20,
        CancellationToken ct = default)
    {
        var result = await notificationService.GetMyNotificationsAsync(unreadOnly, page, size, ct);
        return Ok(ApiResponse<PageResponse<NotificationResponse>>.Ok(result));
    }

    [HttpGet("unread-count")]
    public async Task<ActionResult<ApiResponse<UnreadCountResponse>>> GetUnreadCount(CancellationToken ct)
    {
        var result = await notificationService.GetUnreadCountAsync(ct);
        return Ok(ApiResponse<UnreadCountResponse>.Ok(result));
    }

    [HttpPatch("{id:long}/read")]
    public async Task<ActionResult<ApiResponse<NotificationResponse>>> MarkRead(long id, CancellationToken ct)
    {
        var updated = await notificationService.MarkReadAsync(id, ct);
        return Ok(ApiResponse<NotificationResponse>.Ok(updated, "Notification marked as read"));
    }

    [HttpPost("read-all")]
    public async Task<ActionResult<ApiResponse<object?>>> MarkAllRead(CancellationToken ct)
    {
        var count = await notificationService.MarkAllReadAsync(ct);
        return Ok(ApiResponse<object?>.MessageOnly($"Marked {count} notifications as read"));
    }
}
