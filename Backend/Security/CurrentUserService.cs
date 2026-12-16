using System.Security.Claims;
using DbptcSpms.Api.Data;
using DbptcSpms.Api.Domain.Entities;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace DbptcSpms.Api.Security;

public sealed class CurrentUserService(IHttpContextAccessor httpContextAccessor, AppDbContext dbContext)
{
    public long UserId
    {
        get
        {
            var principal = httpContextAccessor.HttpContext?.User;
            var raw = principal?.FindFirstValue("uid")
                ?? principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!long.TryParse(raw, out var userId))
            {
                throw new UnauthorizedActionException("No authenticated user in request context");
            }
            return userId;
        }
    }

    public Role UserRole
    {
        get
        {
            var raw = httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.Role);
            if (!Enum.TryParse<Role>(raw, out var role))
            {
                throw new UnauthorizedActionException("Authenticated user role is missing");
            }
            return role;
        }
    }

    public long? DepartmentId
    {
        get
        {
            var raw = httpContextAccessor.HttpContext?.User.FindFirstValue("department_id");
            return long.TryParse(raw, out var deptId) ? deptId : null;
        }
    }

    public async Task<User> GetCurrentUserAsync(CancellationToken ct = default)
    {
        var userId = UserId;
        var user = await dbContext.Users
            .Include(u => u.Department)
            .Include(u => u.Stream)
            .FirstOrDefaultAsync(u => u.Id == userId, ct);

        return user ?? throw new ResourceNotFoundException("User", userId);
    }
}
