using System.ComponentModel.DataAnnotations;

namespace DbptcSpms.Api.DTOs;

public sealed record LoginRequest(
    [Required] string Username,
    [Required] string Password);

public sealed record RefreshTokenRequest(
    [Required] string RefreshToken);

public sealed record ChangePasswordRequest(
    [Required] string CurrentPassword,
    [Required, MinLength(8), MaxLength(128)] string NewPassword);

public sealed record AuthResponse(
    string AccessToken,
    string RefreshToken,
    string TokenType,
    int ExpiresInSeconds,
    bool MustChangePassword,
    UserResponse User);
