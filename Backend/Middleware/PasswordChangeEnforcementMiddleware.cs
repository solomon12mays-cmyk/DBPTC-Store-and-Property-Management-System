using System.Security.Claims;
using DbptcSpms.Api.Data;
using DbptcSpms.Api.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace DbptcSpms.Api.Middleware;

/// <summary>
/// Blocks operational endpoints when a user is flagged with MustChangePassword until they update their password.
/// </summary>
public sealed class PasswordChangeEnforcementMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, AppDbContext dbContext)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var path = context.Request.Path.Value ?? string.Empty;
            bool allowedWhileMustChange =
                path.Equals("/api/auth/change-password", StringComparison.OrdinalIgnoreCase)
                || path.Equals("/api/auth/logout", StringComparison.OrdinalIgnoreCase)
                || path.Equals("/api/auth/me", StringComparison.OrdinalIgnoreCase)
                || path.Equals("/health", StringComparison.OrdinalIgnoreCase)
                || path.StartsWith("/swagger", StringComparison.OrdinalIgnoreCase);

            if (!allowedWhileMustChange)
            {
                var rawId = context.User.FindFirstValue("uid")
                    ?? context.User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (long.TryParse(rawId, out var userId))
                {
                    bool mustChange = await dbContext.Users.AsNoTracking()
                        .Where(u => u.Id == userId)
                        .Select(u => u.MustChangePassword)
                        .FirstOrDefaultAsync(context.RequestAborted);
                    if (mustChange)
                    {
                        context.Response.StatusCode = StatusCodes.Status403Forbidden;
                        await context.Response.WriteAsJsonAsync(new ApiError(
                            DateTimeOffset.UtcNow,
                            StatusCodes.Status403Forbidden,
                            "Forbidden",
                            "Password change is required before accessing system functions",
                            path), context.RequestAborted);
                        return;
                    }
                }
            }
        }

        await next(context);
    }
}
