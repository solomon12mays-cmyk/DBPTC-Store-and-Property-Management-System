using System.Security.Claims;
using DbptcSpms.Api.Configuration;
using DbptcSpms.Api.Data;
using DbptcSpms.Api.Domain.Entities;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Exceptions;
using DbptcSpms.Api.Security;
using DbptcSpms.Api.Services.Admin;
using DbptcSpms.Api.Services.Auth;
using DbptcSpms.Api.Services.Org;
using DbptcSpms.Api.Services.System;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace DbptcSpms.Tests;

public class UserAndDepartmentServiceTests
{
    private static AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    private static IHttpContextAccessor CreateAccessorForUser(User user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.Role, user.Role.ToString())
        };
        if (user.DepartmentId.HasValue)
        {
            claims.Add(new Claim("department_id", user.DepartmentId.Value.ToString()));
        }

        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"))
        };
        var mock = new Mock<IHttpContextAccessor>();
        mock.Setup(x => x.HttpContext).Returns(httpContext);
        return mock.Object;
    }

    [Fact]
    public async Task LoginAndStaffCountUpdateWorkWithAuditLogging()
    {
        await using var db = CreateDbContext();
        var dean = new User
        {
            Username = "dean",
            Email = "dean@dbptc.edu.et",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("StrongPass123!"),
            FullName = "College Dean",
            Role = Role.DEAN,
            Active = true
        };
        db.Users.Add(dean);
        await db.SaveChangesAsync();

        var accessor = CreateAccessorForUser(dean);
        var currentUser = new CurrentUserService(accessor, db);
        var auditService = new AuditLogService(db, accessor);
        var notifications = new NotificationService(db, currentUser);
        var policyService = new SecurityPolicyService(db, currentUser, auditService);
        var jwtOptions = Options.Create(new JwtOptions
        {
            Secret = "test-only-256-bit-jwt-signing-secret-key-for-automated-tests-123456",
            Issuer = "dbptc-spms",
            Audience = "dbptc-spms-clients",
            AccessTokenExpirationMinutes = 60,
            RefreshTokenExpirationDays = 7
        });
        var jwtService = new JwtTokenService(jwtOptions);
        var authService = new AuthService(db, jwtService, jwtOptions, currentUser, auditService, notifications, policyService, accessor);
        var deptService = new DepartmentService(db, currentUser, auditService);

        var auth = await authService.LoginAsync(new LoginRequest("dean", "StrongPass123!"));
        Assert.Equal("Bearer", auth.TokenType);
        Assert.NotEmpty(auth.AccessToken);

        var dept = await deptService.CreateAsync(new DepartmentRequest("ICT", "Information Technology", null, 10, true));
        var updated = await deptService.UpdateStaffCountAsync(dept.Id, new UpdateStaffCountRequest(24));
        Assert.Equal(24, updated.StaffCount);
        Assert.True(await db.AuditLogs.AnyAsync(a => a.Action == "DEPARTMENT_STAFF_COUNT_UPDATED"));
    }

    [Fact]
    public async Task StreamUserWithoutStreamIsRejected()
    {
        await using var db = CreateDbContext();
        var dean = new User
        {
            Username = "dean",
            Email = "dean@dbptc.edu.et",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("StrongPass123!"),
            FullName = "College Dean",
            Role = Role.DEAN,
            Active = true
        };
        db.Users.Add(dean);
        await db.SaveChangesAsync();

        var accessor = CreateAccessorForUser(dean);
        var currentUser = new CurrentUserService(accessor, db);
        var auditService = new AuditLogService(db, accessor);
        var deptService = new DepartmentService(db, currentUser, auditService);
        var streamService = new StreamService(db, deptService, currentUser, auditService);
        var userService = new UserService(db, deptService, streamService, currentUser, auditService);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            userService.CreateAsync(new CreateUserRequest(
                "trainer1",
                "trainer1@dbptc.edu.et",
                "StrongPass123!",
                "Trainer One",
                Role.STREAM,
                null,
                null)));
    }
}
