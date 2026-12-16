using DbptcSpms.Api.Common;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Services.Org;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DbptcSpms.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize]
public sealed class UsersController(UserService userService) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = nameof(Role.SYSTEM_ADMIN))]
    public async Task<ActionResult<ApiResponse<UserResponse>>> Create(
        [FromBody] CreateUserRequest request,
        CancellationToken ct)
    {
        var created = await userService.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, ApiResponse<UserResponse>.Ok(created, "User created"));
    }

    [HttpPut("{id:long}")]
    [Authorize(Roles = nameof(Role.SYSTEM_ADMIN))]
    public async Task<ActionResult<ApiResponse<UserResponse>>> Update(
        long id,
        [FromBody] UpdateUserRequest request,
        CancellationToken ct)
    {
        var updated = await userService.UpdateAsync(id, request, ct);
        return Ok(ApiResponse<UserResponse>.Ok(updated, "User updated"));
    }

    [HttpPatch("{id:long}/status")]
    [Authorize(Roles = nameof(Role.SYSTEM_ADMIN))]
    public async Task<ActionResult<ApiResponse<UserResponse>>> UpdateStatus(
        long id,
        [FromBody] UpdateUserStatusRequest request,
        CancellationToken ct)
    {
        var updated = await userService.UpdateStatusAsync(id, request.Active, ct);
        return Ok(ApiResponse<UserResponse>.Ok(updated, "User status updated"));
    }

    [HttpGet("{id:long}")]
    [Authorize(Roles = $"{nameof(Role.SYSTEM_ADMIN)},{nameof(Role.DEPARTMENT_HEAD)},{nameof(Role.DEAN)}")]
    public async Task<ActionResult<ApiResponse<UserResponse>>> GetById(long id, CancellationToken ct)
    {
        var user = await userService.GetByIdAsync(id, ct);
        return Ok(ApiResponse<UserResponse>.Ok(user));
    }

    [HttpGet]
    [Authorize(Roles = $"{nameof(Role.SYSTEM_ADMIN)},{nameof(Role.DEPARTMENT_HEAD)},{nameof(Role.DEAN)}")]
    public async Task<ActionResult<ApiResponse<PageResponse<UserResponse>>>> Search(
        [FromQuery] string? search,
        [FromQuery] Role? role,
        [FromQuery] long? departmentId,
        [FromQuery] bool? active,
        [FromQuery] int page = 0,
        [FromQuery] int size = 20,
        CancellationToken ct = default)
    {
        var result = await userService.SearchAsync(search, role, departmentId, active, page, size, ct);
        return Ok(ApiResponse<PageResponse<UserResponse>>.Ok(result));
    }
}
