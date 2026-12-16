using DbptcSpms.Api.Common;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Services.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DbptcSpms.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(AuthService authService) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Login(
        [FromBody] LoginRequest request,
        CancellationToken ct)
    {
        var result = await authService.LoginAsync(request, ct);
        return Ok(ApiResponse<AuthResponse>.Ok(result, "Login successful"));
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Refresh(
        [FromBody] RefreshTokenRequest request,
        CancellationToken ct)
    {
        var result = await authService.RefreshAsync(request, ct);
        return Ok(ApiResponse<AuthResponse>.Ok(result, "Token refreshed"));
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<UserResponse>>> Me(CancellationToken ct)
    {
        var result = await authService.GetCurrentProfileAsync(ct);
        return Ok(ApiResponse<UserResponse>.Ok(result));
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<object?>>> ChangePassword(
        [FromBody] ChangePasswordRequest request,
        CancellationToken ct)
    {
        await authService.ChangePasswordAsync(request, ct);
        return Ok(ApiResponse<object?>.MessageOnly("Password updated successfully"));
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<object?>>> Logout(CancellationToken ct)
    {
        await authService.LogoutAsync(ct);
        return Ok(ApiResponse<object?>.MessageOnly("Logged out successfully"));
    }

    [HttpPost("password-reset-requests")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<PasswordResetRequestResponse>>> RequestPasswordReset(
        [FromBody] SubmitPasswordResetRequest request,
        CancellationToken ct)
    {
        var created = await authService.SubmitPasswordResetAsync(request, ct);
        return StatusCode(StatusCodes.Status202Accepted,
            ApiResponse<PasswordResetRequestResponse>.Ok(created, "Password reset request submitted for System Admin review"));
    }
}
