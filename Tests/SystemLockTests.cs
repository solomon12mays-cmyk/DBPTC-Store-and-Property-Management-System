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

public class SystemLockTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private sealed class LockTestFactory : WebApplicationFactory<Program>
    {
        private readonly string _dbName = $"spms_lock_test_{Guid.NewGuid()}";

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureServices(services =>
            {
                services.AddDbContext<AppDbContext>(options =>
                    options.UseInMemoryDatabase(_dbName));
            });
        }

        public async Task<(long Dept1Id, long Dept2Id)> SeedAsync()
        {
            using var scope = Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var dept1 = new Department { Code = "COMP", Name = "Computer Science", StaffCount = 10, Active = true };
            var dept2 = new Department { Code = "ELEC", Name = "Electronics", StaffCount = 8, Active = true };
            db.Departments.AddRange(dept1, dept2);
            await db.SaveChangesAsync();

            var s1 = new AcademicStream { DepartmentId = dept1.Id, Code = "WEB", Name = "Web", Active = true };
            var s2 = new AcademicStream { DepartmentId = dept2.Id, Code = "PWR", Name = "Power", Active = true };
            db.Streams.AddRange(s1, s2);
            await db.SaveChangesAsync();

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
                    FullName = "Dean User",
                    FatherName = "Tadesse",
                    Role = Role.DEAN,
                    Active = true,
                    PasswordChangedAt = DateTimeOffset.UtcNow
                },
                new User
                {
                    Username = "store_user",
                    Email = "store@dbptc.edu.et",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Pass12345!"),
                    FullName = "Store Officer",
                    FatherName = "Alemu",
                    Role = Role.STORE_OFFICER,
                    Active = true,
                    PasswordChangedAt = DateTimeOffset.UtcNow
                },
                new User
                {
                    Username = "comp_stream",
                    Email = "comp@dbptc.edu.et",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Pass12345!"),
                    FullName = "COMP Stream",
                    FatherName = "Bekele",
                    Role = Role.STREAM,
                    DepartmentId = dept1.Id,
                    StreamId = s1.Id,
                    Active = true,
                    PasswordChangedAt = DateTimeOffset.UtcNow
                },
                new User
                {
                    Username = "elec_stream",
                    Email = "elec@dbptc.edu.et",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Pass12345!"),
                    FullName = "ELEC Stream",
                    FatherName = "Girma",
                    Role = Role.STREAM,
                    DepartmentId = dept2.Id,
                    StreamId = s2.Id,
                    Active = true,
                    PasswordChangedAt = DateTimeOffset.UtcNow
                });
            await db.SaveChangesAsync();
            return (dept1.Id, dept2.Id);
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
    public async Task ModuleAndDepartmentIsolationLock_RequiresDeanLetterAndAdminApproval()
    {
        using var factory = new LockTestFactory();
        var (dept1Id, _) = await factory.SeedAsync();
        using var client = factory.CreateClient();

        var deanToken = await LoginAsync(client, "dean_user", "Pass12345!");
        var adminToken = await LoginAsync(client, "sysadmin", "AdminPass123!");
        var storeToken = await LoginAsync(client, "store_user", "Pass12345!");
        var compToken = await LoginAsync(client, "comp_stream", "Pass12345!");
        var elecToken = await LoginAsync(client, "elec_stream", "Pass12345!");

        // Admin cannot submit lock request without Dean
        var adminSubmit = await client.SendAsync(AuthorizedJson(
            HttpMethod.Post, "/api/system-locks/requests", adminToken,
            new SubmitSystemLockRequest(LockRequestAction.LOCK, LockScopeType.MODULE, "STORE_OPERATIONS", null, null,
                "REF-01", "Direct admin attempt")));
        Assert.Equal(HttpStatusCode.Forbidden, adminSubmit.StatusCode);

        // Dean submits official letter to isolate STORE_OPERATIONS
        var modReqResp = await client.SendAsync(AuthorizedJson(
            HttpMethod.Post, "/api/system-locks/requests", deanToken,
            new SubmitSystemLockRequest(LockRequestAction.LOCK, LockScopeType.MODULE, "STORE_OPERATIONS", null, null,
                "DBPTC/DEAN/2019/101", "Inventory discrepancy under investigation in Central Store")));
        Assert.Equal(HttpStatusCode.Created, modReqResp.StatusCode);
        var modReq = (await modReqResp.Content.ReadFromJsonAsync<ApiResponse<SystemLockRequestResponse>>(JsonOptions))!.Data!;

        // Still unlocked before System Admin approves
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(AuthorizedJson(HttpMethod.Get, "/api/shelves", storeToken))).StatusCode);

        // System Admin approves -> STORE_OPERATIONS locked indefinitely
        var approveMod = await client.SendAsync(AuthorizedJson(
            HttpMethod.Post, $"/api/system-locks/requests/{modReq.Id}/decision", adminToken,
            new ReviewSystemLockRequest(true, "Approved per Dean letter DBPTC/DEAN/2019/101")));
        Assert.Equal(HttpStatusCode.OK, approveMod.StatusCode);

        // Store endpoints now return 423 Locked, while Requisitions module continues working
        var blockedStore = await client.SendAsync(AuthorizedJson(HttpMethod.Get, "/api/shelves", storeToken));
        Assert.Equal(HttpStatusCode.Locked, blockedStore.StatusCode);
        var okReq = await client.SendAsync(AuthorizedJson(HttpMethod.Get, "/api/requisitions", storeToken));
        Assert.Equal(HttpStatusCode.OK, okReq.StatusCode);

        // Also test isolated DEPARTMENT lock on COMP
        var deptReqResp = await client.SendAsync(AuthorizedJson(
            HttpMethod.Post, "/api/system-locks/requests", deanToken,
            new SubmitSystemLockRequest(LockRequestAction.LOCK, LockScopeType.DEPARTMENT, null, dept1Id, null,
                "DBPTC/DEAN/2019/102", "Audit hold on Computer Science department")));
        Assert.Equal(HttpStatusCode.Created, deptReqResp.StatusCode);
        var deptReqId = (await deptReqResp.Content.ReadFromJsonAsync<ApiResponse<SystemLockRequestResponse>>(JsonOptions))!.Data!.Id;

        var approveDept = await client.SendAsync(AuthorizedJson(
            HttpMethod.Post, $"/api/system-locks/requests/{deptReqId}/decision", adminToken,
            new ReviewSystemLockRequest(true, "Approved")));
        Assert.Equal(HttpStatusCode.OK, approveDept.StatusCode);

        // COMP user blocked (423), Dean cannot touch locked COMP department (423), ELEC user unaffected (200)
        Assert.Equal(HttpStatusCode.Locked, (await client.SendAsync(AuthorizedJson(HttpMethod.Get, "/api/requisitions", compToken))).StatusCode);
        Assert.Equal(HttpStatusCode.Locked, (await client.SendAsync(AuthorizedJson(HttpMethod.Patch, $"/api/departments/{dept1Id}/staff-count", deanToken, new UpdateStaffCountRequest(25)))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(AuthorizedJson(HttpMethod.Get, "/api/requisitions", elecToken))).StatusCode);

        // Dean cannot unlock active locks (only System Admin can unlock)
        var deanUnlockAttempt = await client.SendAsync(AuthorizedJson(
            HttpMethod.Post, "/api/system-locks/requests", deanToken,
            new SubmitSystemLockRequest(LockRequestAction.UNLOCK, LockScopeType.MODULE, "STORE_OPERATIONS", null, null,
                "DBPTC/DEAN/2019/103", "Dean unlock attempt")));
        Assert.Equal(HttpStatusCode.Forbidden, deanUnlockAttempt.StatusCode);

        // System Admin unlocks STORE_OPERATIONS
        var locksResp = await client.SendAsync(AuthorizedJson(HttpMethod.Get, "/api/system-locks?activeOnly=true", adminToken));
        var locks = (await locksResp.Content.ReadFromJsonAsync<ApiResponse<PageResponse<SystemLockResponse>>>(JsonOptions))!.Data!.Content;
        var storeLock = Assert.Single(locks, l => l.ScopeType == LockScopeType.MODULE && l.TargetModule == "STORE_OPERATIONS");

        var unlockResp = await client.SendAsync(AuthorizedJson(
            HttpMethod.Post, $"/api/system-locks/{storeLock.Id}/unlock", adminToken,
            new UnlockSystemLockRequest("Audit investigation cleared")));
        Assert.Equal(HttpStatusCode.OK, unlockResp.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(AuthorizedJson(HttpMethod.Get, "/api/shelves", storeToken))).StatusCode);
    }

    [Fact]
    public async Task FullSystemLock_BlocksAllNonAdminUsersUntilUnlocked()
    {
        using var factory = new LockTestFactory();
        await factory.SeedAsync();
        using var client = factory.CreateClient();

        var deanToken = await LoginAsync(client, "dean_user", "Pass12345!");
        var adminToken = await LoginAsync(client, "sysadmin", "AdminPass123!");
        var storeToken = await LoginAsync(client, "store_user", "Pass12345!");

        var fullReqResp = await client.SendAsync(AuthorizedJson(
            HttpMethod.Post, "/api/system-locks/requests", deanToken,
            new SubmitSystemLockRequest(LockRequestAction.LOCK, LockScopeType.FULL_SYSTEM, null, null, null,
                "DBPTC/DEAN/2019/999", "Critical security incident - full college system shutdown")));
        Assert.Equal(HttpStatusCode.Created, fullReqResp.StatusCode);
        var reqId = (await fullReqResp.Content.ReadFromJsonAsync<ApiResponse<SystemLockRequestResponse>>(JsonOptions))!.Data!.Id;

        var approveResp = await client.SendAsync(AuthorizedJson(
            HttpMethod.Post, $"/api/system-locks/requests/{reqId}/decision", adminToken,
            new ReviewSystemLockRequest(true, "Full system locked indefinitely")));
        Assert.Equal(HttpStatusCode.OK, approveResp.StatusCode);

        // Public status confirms full system lock
        var statusResp = await client.GetAsync("/api/system-locks/status");
        statusResp.EnsureSuccessStatusCode();
        var status = (await statusResp.Content.ReadFromJsonAsync<ApiResponse<SystemLockStatusResponse>>(JsonOptions))!.Data!;
        Assert.True(status.FullSystemLocked);

        // Existing non-admin tokens (INCLUDING DEAN!) get 423 Locked on all endpoints, and logins get 423 Locked
        Assert.Equal(HttpStatusCode.Locked, (await client.SendAsync(AuthorizedJson(HttpMethod.Get, "/api/requisitions", storeToken))).StatusCode);
        Assert.Equal(HttpStatusCode.Locked, (await client.SendAsync(AuthorizedJson(HttpMethod.Get, "/api/auth/me", deanToken))).StatusCode);
        Assert.Equal(HttpStatusCode.Locked, (await client.SendAsync(AuthorizedJson(HttpMethod.Get, "/api/departments", deanToken))).StatusCode);
        Assert.Equal(HttpStatusCode.Locked, (await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/system-locks/requests", deanToken,
            new SubmitSystemLockRequest(LockRequestAction.UNLOCK, LockScopeType.FULL_SYSTEM, null, null, null, "REF-U", "Dean cannot bypass full lock")))).StatusCode);
        var blockedLogin = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("store_user", "Pass12345!"), JsonOptions);
        Assert.Equal(HttpStatusCode.Locked, blockedLogin.StatusCode);
        var blockedDeanLogin = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("dean_user", "Pass12345!"), JsonOptions);
        Assert.Equal(HttpStatusCode.Locked, blockedDeanLogin.StatusCode);

        // System Admin remains able to operate and lift the lock
        var fullLock = Assert.Single(status.ActiveLocks, l => l.ScopeType == LockScopeType.FULL_SYSTEM);
        var unlockResp = await client.SendAsync(AuthorizedJson(
            HttpMethod.Post, $"/api/system-locks/{fullLock.Id}/unlock", adminToken,
            new UnlockSystemLockRequest("Incident resolved")));
        Assert.Equal(HttpStatusCode.OK, unlockResp.StatusCode);

        // Non-admin logins & API access resume
        var restoredLogin = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("store_user", "Pass12345!"), JsonOptions);
        Assert.Equal(HttpStatusCode.OK, restoredLogin.StatusCode);
    }
}
