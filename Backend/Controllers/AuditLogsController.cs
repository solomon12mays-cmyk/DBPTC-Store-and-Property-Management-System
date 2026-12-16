using DbptcSpms.Api.Common;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Services.System;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DbptcSpms.Api.Controllers;

[ApiController]
[Route("api/audit-logs")]
[Authorize(Roles = $"{nameof(Role.DEAN)},{nameof(Role.STORE_OFFICER)},{nameof(Role.SYSTEM_ADMIN)}")]
public sealed class AuditLogsController(AuditLogService auditLogService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PageResponse<AuditLogResponse>>>> Search(
        [FromQuery] string? actorUsername,
        [FromQuery] string? action,
        [FromQuery] string? entityType,
        [FromQuery] long? entityId,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        [FromQuery] int page = 0,
        [FromQuery] int size = 20,
        CancellationToken ct = default)
    {
        var result = await auditLogService.SearchAsync(
            actorUsername, action, entityType, entityId, from, to, page, size, ct);
        return Ok(ApiResponse<PageResponse<AuditLogResponse>>.Ok(result));
    }
}
