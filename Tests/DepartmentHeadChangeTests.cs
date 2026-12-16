using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DbptcSpms.Api.Common;
using DbptcSpms.Api.Data;
using DbptcSpms.Api.Domain.Entities;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DbptcSpms.Tests;

public class DepartmentHeadChangeTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private sealed class DeptHeadTestFactory : WebApplicationFactory<Program>
    {
        private readonly string _dbName = $"spms_dept_head_test_{Guid.NewGuid()}";

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureServices(services =>
            {
                services.AddDbContext<AppDbContext>(options =>
                    options.UseInMemoryDatabase(_dbName));
            });
        }

        public async Task<(long DeptId, long StreamId, long ExistingStaffId)> SeedAsync()
        {
            using var scope = Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var dept = new Department { Code = "COMP", Name = "Computer Science", StaffCount = 10, Active = true };
            db.Departments.Add(dept);
            await db.SaveChangesAsync();

            var stream = new AcademicStream { DepartmentId = dept.Id, Code = "WEB", Name = "Web Dev", Active = true };
            db.Streams.Add(stream);
            await db.SaveChangesAsync();

            var staff = new User
            {
                Username = "trainer_ali",
                Email = "ali@dbptc.edu.et",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Pass12345!"),
                FullName = "Ali Trainer",
                FatherName = "Bekele",
                Role = Role.STREAM,
                DepartmentId = dept.Id,
                StreamId = stream.Id,
                Active = true,
                PasswordChangedAt = DateTimeOffset.UtcNow
            };

            db.Users.AddRange(
                new User
                {
                    Username = "sysadmin",
                    Email = "sysadmin@dbptc.edu.et",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("AdminPass123!"),
                    FullName = "System Admin",
                    FatherName = "DBPTC",
                    Role = Role.SYSTEM_ADMIN,
                    Active = true,
                    PasswordChangedAt = DateTimeOffset.UtcNow
                },
                new User
                {
                    Username = "dean_user",
                    Email = "dean@dbptc.edu.et",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Pass12345!"),
                    FullName = "College Dean",
                    FatherName = "Tadesse",
                    Role = Role.DEAN,
                    Active = true,
                    PasswordChangedAt = DateTimeOffset.UtcNow
                },
                new User
                {
                    Username = "old_head",
                    Email = "old_head@dbptc.edu.et",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Pass12345!"),
                    FullName = "Old Department Head",
                    FatherName = "Tesfaye",
                    Role = Role.DEPARTMENT_HEAD,
                    DepartmentId = dept.Id,
                    Active = true,
                    PasswordChangedAt = DateTimeOffset.UtcNow
                },
                staff);
            await db.SaveChangesAsync();
            return (dept.Id, stream.Id, staff.Id);
        }
    }

    private static HttpRequestMessage AuthorizedJson(HttpMethod method, string url, string token, object? payload = null)
    {
        var req = new HttpRequestMessage(method, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (payload is not null)
        {
            req.Content = JsonContent.Create(payload, options: JsonOptions);
        }
        return req;
    }

    private static async Task<string> LoginAsync(HttpClient client, string username, string password)
    {
        var resp = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(username, password), JsonOptions);
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>(JsonOptions))!.Data!.AccessToken;
    }

    [Fact]
    public async Task OnlyDeanCanSubmit_OnlyAdminCanExecute_ReplacingDeptHeadCreatesNewAccountWithDefaultPassword()
    {
        using var factory = new DeptHeadTestFactory();
        var (deptId, _, _) = await factory.SeedAsync();
        using var client = factory.CreateClient();

        var deanToken = await LoginAsync(client, "dean_user", "Pass12345!");
        var adminToken = await LoginAsync(client, "sysadmin", "AdminPass123!");
        var oldHeadToken = await LoginAsync(client, "old_head", "Pass12345!");

        // Non-Dean (old_head or sysadmin) cannot submit Dean request
        var forbiddenSubmit = await client.SendAsync(AuthorizedJson(
            HttpMethod.Post, "/api/department-head-requests", adminToken,
            new CreateDepartmentHeadChangeRequest(
                deptId, null, "new_head", "new_head@dbptc.edu.et", "New Head", "Girma",
                PreviousHeadAction.DEACTIVATE, null, "Admin cannot bypass Dean")));
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenSubmit.StatusCode);

        // Direct duplicate active DEPARTMENT_HEAD creation via /api/users is blocked when department already has active head
        var blockedDirect = await client.SendAsync(AuthorizedJson(
            HttpMethod.Post, "/api/users", adminToken,
            new CreateUserRequest("new_head_direct", "direct@dbptc.edu.et", "Pass12345!", "Direct Head",
                Role.DEPARTMENT_HEAD, deptId, null, "Girma")));
        Assert.Equal(HttpStatusCode.Conflict, blockedDirect.StatusCode);

        // Dean submits request nominating a new Department Head
        var submitResp = await client.SendAsync(AuthorizedJson(
            HttpMethod.Post, "/api/department-head-requests", deanToken,
            new CreateDepartmentHeadChangeRequest(
                deptId, null, "new_head", "new_head@dbptc.edu.et", "New Head", "Girma",
                PreviousHeadAction.DEACTIVATE, null, "Annual rotation approved by college council")));
        Assert.Equal(HttpStatusCode.Created, submitResp.StatusCode);
        var created = (await submitResp.Content.ReadFromJsonAsync<ApiResponse<DepartmentHeadChangeRequestResponse>>(JsonOptions))!.Data!;
        Assert.Equal(DepartmentHeadChangeStatus.PENDING, created.Status);
        Assert.Equal("old_head", created.CurrentHeadUsername);

        // Dean cannot self-approve their own request
        var deanApproveAttempt = await client.SendAsync(AuthorizedJson(
            HttpMethod.Post, $"/api/department-head-requests/{created.Id}/decision", deanToken,
            new ReviewDepartmentHeadChangeRequest(true, "Self approve")));
        Assert.Equal(HttpStatusCode.Forbidden, deanApproveAttempt.StatusCode);

        // System Admin approves & executes
        var approveResp = await client.SendAsync(AuthorizedJson(
            HttpMethod.Post, $"/api/department-head-requests/{created.Id}/decision", adminToken,
            new ReviewDepartmentHeadChangeRequest(true, "Approved and processed by System Admin")));
        Assert.Equal(HttpStatusCode.OK, approveResp.StatusCode);
        var decision = (await approveResp.Content.ReadFromJsonAsync<ApiResponse<DepartmentHeadChangeDecisionResponse>>(JsonOptions))!.Data!;
        Assert.Equal(DepartmentHeadChangeStatus.APPROVED, decision.Request.Status);
        Assert.Equal("new_head2219", decision.TemporaryPassword);

        // Old head is deactivated and cannot access API
        var oldHeadMe = await client.SendAsync(AuthorizedJson(HttpMethod.Get, "/api/auth/me", oldHeadToken));
        Assert.Equal(HttpStatusCode.Unauthorized, oldHeadMe.StatusCode);

        // New head logs in with new_head2219 and must change password
        var newHeadLogin = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("new_head", "new_head2219"), JsonOptions);
        Assert.Equal(HttpStatusCode.OK, newHeadLogin.StatusCode);
        var newHeadAuth = (await newHeadLogin.Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>(JsonOptions))!.Data!;
        Assert.True(newHeadAuth.MustChangePassword);
        Assert.Equal(Role.DEPARTMENT_HEAD, newHeadAuth.User.Role);
        Assert.Equal(deptId, newHeadAuth.User.DepartmentId);
    }

    [Fact]
    public async Task ReassignExistingTrainerAsHead_AndMoveOutgoingHeadToStream()
    {
        using var factory = new DeptHeadTestFactory();
        var (deptId, streamId, staffId) = await factory.SeedAsync();
        using var client = factory.CreateClient();

        var deanToken = await LoginAsync(client, "dean_user", "Pass12345!");
        var adminToken = await LoginAsync(client, "sysadmin", "AdminPass123!");

        var submitResp = await client.SendAsync(AuthorizedJson(
            HttpMethod.Post, "/api/department-head-requests", deanToken,
            new CreateDepartmentHeadChangeRequest(
                deptId, staffId, null, null, null, null,
                PreviousHeadAction.REASSIGN_TO_STREAM, streamId, "Promote trainer_ali and move old_head back to Web Dev stream")));
        Assert.Equal(HttpStatusCode.Created, submitResp.StatusCode);
        var reqId = (await submitResp.Content.ReadFromJsonAsync<ApiResponse<DepartmentHeadChangeRequestResponse>>(JsonOptions))!.Data!.Id;

        var approveResp = await client.SendAsync(AuthorizedJson(
            HttpMethod.Post, $"/api/department-head-requests/{reqId}/decision", adminToken,
            new ReviewDepartmentHeadChangeRequest(true, "Processed")));
        Assert.Equal(HttpStatusCode.OK, approveResp.StatusCode);
        var decision = (await approveResp.Content.ReadFromJsonAsync<ApiResponse<DepartmentHeadChangeDecisionResponse>>(JsonOptions))!.Data!;
        Assert.Null(decision.TemporaryPassword);

        var oldHeadLogin = await LoginAsync(client, "old_head", "Pass12345!");
        var oldHeadProfile = await client.SendAsync(AuthorizedJson(HttpMethod.Get, "/api/auth/me", oldHeadLogin));
        var oldHeadUser = (await oldHeadProfile.Content.ReadFromJsonAsync<ApiResponse<UserResponse>>(JsonOptions))!.Data!;
        Assert.Equal(Role.STREAM, oldHeadUser.Role);
        Assert.Equal(streamId, oldHeadUser.StreamId);

        var newHeadLogin = await LoginAsync(client, "trainer_ali", "Pass12345!");
        var newHeadProfile = await client.SendAsync(AuthorizedJson(HttpMethod.Get, "/api/auth/me", newHeadLogin));
        var newHeadUser = (await newHeadProfile.Content.ReadFromJsonAsync<ApiResponse<UserResponse>>(JsonOptions))!.Data!;
        Assert.Equal(Role.DEPARTMENT_HEAD, newHeadUser.Role);
        Assert.Equal(deptId, newHeadUser.DepartmentId);
        Assert.Null(newHeadUser.StreamId);
    }
}
