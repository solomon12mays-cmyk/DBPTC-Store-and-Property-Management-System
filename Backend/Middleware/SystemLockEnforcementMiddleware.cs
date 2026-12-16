using System.Security.Claims;
using DbptcSpms.Api.Data;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.Exceptions;
using DbptcSpms.Api.Services.Admin;
using Microsoft.EntityFrameworkCore;

namespace DbptcSpms.Api.Middleware;

/// <summary>
/// Enforces active indefinite SystemLock rules (full system, isolated department, or isolated module)
/// approved by System Admin from an official Dean letter request.
/// </summary>
public sealed class SystemLockEnforcementMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, AppDbContext dbContext, SystemLockService systemLockService)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var path = context.Request.Path.Value ?? string.Empty;
            bool exempt =
                path.Equals("/api/auth/logout", StringComparison.OrdinalIgnoreCase)
                || path.Equals("/api/system-locks/status", StringComparison.OrdinalIgnoreCase)
                || path.Equals("/health", StringComparison.OrdinalIgnoreCase)
                || path.StartsWith("/swagger", StringComparison.OrdinalIgnoreCase);

            if (!exempt)
            {
                var rawId = context.User.FindFirstValue("uid")
                    ?? context.User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (long.TryParse(rawId, out var userId))
                {
                    var userInfo = await dbContext.Users.AsNoTracking()
                        .Where(u => u.Id == userId)
                        .Select(u => new { u.Role, u.DepartmentId })
                        .FirstOrDefaultAsync(context.RequestAborted);

                    if (userInfo is not null)
                    {
                        var blockReason = await systemLockService.ResolveBlockReasonAsync(
                            userInfo.Role,
                            userInfo.DepartmentId,
                            path,
                            context.Request.QueryString.Value,
                            context.RequestAborted);

                        if (blockReason is not null)
                        {
                            context.Response.StatusCode = StatusCodes.Status423Locked;
                            await context.Response.WriteAsJsonAsync(new ApiError(
                                DateTimeOffset.UtcNow,
                                StatusCodes.Status423Locked,
                                "Locked",
                                blockReason,
                                path), context.RequestAborted);
                            return;
                        }
                    }
                }
            }
        }

        await next(context);
    }
}
