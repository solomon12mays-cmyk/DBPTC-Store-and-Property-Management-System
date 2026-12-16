using DbptcSpms.Api.Common;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Services.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DbptcSpms.Api.Controllers;

[ApiController]
[Route("api/system-locks")]
[Authorize]
public sealed class SystemLocksController(SystemLockService systemLockService) : ControllerBase
{
    [HttpGet("status")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<SystemLockStatusResponse>>> GetStatus(CancellationToken ct)
    {
        var status = await systemLockService.GetPublicLockStatusAsync(ct);
        return Ok(ApiResponse<SystemLockStatusResponse>.Ok(status));
    }

    [HttpPost("requests")]
    [Authorize(Roles = nameof(Role.DEAN))]
    public async Task<ActionResult<ApiResponse<SystemLockRequestResponse>>> SubmitRequest(
        [FromBody] SubmitSystemLockRequest request,
        CancellationToken ct)
    {
        var created = await systemLockService.SubmitRequestAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<SystemLockRequestResponse>.Ok(created, "Official lock/unlock request submitted to System Admin"));
    }

    [HttpPost("requests/{id:long}/letter")]
    [Authorize(Roles = nameof(Role.DEAN))]
    public async Task<ActionResult<ApiResponse<SystemLockRequestResponse>>> UploadLetter(
        long id,
        IFormFile file,
        CancellationToken ct)
    {
        var updated = await systemLockService.AttachLetterFileAsync(id, file, ct);
        return Ok(ApiResponse<SystemLockRequestResponse>.Ok(updated, "Official Dean letter attached"));
    }

    [HttpGet("requests/{id:long}/letter")]
    [Authorize(Roles = $"{nameof(Role.DEAN)},{nameof(Role.SYSTEM_ADMIN)}")]
    public async Task<IActionResult> DownloadLetter(long id, CancellationToken ct)
    {
        var (content, fileName, contentType) = await systemLockService.GetLetterFileAsync(id, ct);
        return File(content, contentType, fileName);
    }

    [HttpGet("requests")]
    [Authorize(Roles = $"{nameof(Role.DEAN)},{nameof(Role.SYSTEM_ADMIN)}")]
    public async Task<ActionResult<ApiResponse<PageResponse<SystemLockRequestResponse>>>> SearchRequests(
        [FromQuery] LockRequestStatus? status,
        [FromQuery] LockScopeType? scopeType,
        [FromQuery] int page = 0,
        [FromQuery] int size = 30,
        CancellationToken ct = default)
    {
        var result = await systemLockService.SearchRequestsAsync(status, scopeType, page, size, ct);
        return Ok(ApiResponse<PageResponse<SystemLockRequestResponse>>.Ok(result));
    }

    [HttpPost("requests/{id:long}/decision")]
    [Authorize(Roles = nameof(Role.SYSTEM_ADMIN))]
    public async Task<ActionResult<ApiResponse<SystemLockRequestResponse>>> ReviewDecision(
        long id,
        [FromBody] ReviewSystemLockRequest request,
        CancellationToken ct)
    {
        var reviewed = await systemLockService.ReviewDecisionAsync(id, request, ct);
        return Ok(ApiResponse<SystemLockRequestResponse>.Ok(reviewed, "System lock request decision processed"));
    }

    [HttpGet]
    [Authorize(Roles = $"{nameof(Role.DEAN)},{nameof(Role.SYSTEM_ADMIN)}")]
    public async Task<ActionResult<ApiResponse<PageResponse<SystemLockResponse>>>> SearchLocks(
        [FromQuery] bool? activeOnly,
        [FromQuery] int page = 0,
        [FromQuery] int size = 30,
        CancellationToken ct = default)
    {
        var result = await systemLockService.SearchLocksAsync(activeOnly, page, size, ct);
        return Ok(ApiResponse<PageResponse<SystemLockResponse>>.Ok(result));
    }

    [HttpPost("{id:long}/unlock")]
    [Authorize(Roles = nameof(Role.SYSTEM_ADMIN))]
    public async Task<ActionResult<ApiResponse<SystemLockResponse>>> Unlock(
        long id,
        [FromBody] UnlockSystemLockRequest request,
        CancellationToken ct)
    {
        var unlocked = await systemLockService.UnlockDirectAsync(id, request, ct);
        return Ok(ApiResponse<SystemLockResponse>.Ok(unlocked, "System lock lifted"));
    }
}
