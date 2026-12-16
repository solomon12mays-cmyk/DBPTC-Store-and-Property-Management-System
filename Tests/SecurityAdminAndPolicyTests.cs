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

public class SecurityAdminAndPolicyTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private sealed class AdminTestFactory : WebApplicationFactory<Program>
    {
        private readonly string _dbName = $"spms_sec_test_{Guid.NewGuid()}";

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureServices(services =>
            {
                services.AddDbContext<AppDbContext>(options =>
                    options.UseInMemoryDatabase(_dbName));
            });
        }

        public async Task SeedUsersAsync()
        {
            using var scope = Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Users.AddRange(
                new User
                {
                    Username = "sysadmin",
                    Email = "admin@dbptc.edu.et",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("AdminPass123!"),
                    FullName = "System Admin",
                    FatherName = "Kebede",
                    Role = Role.SYSTEM_ADMIN,
                    Active = true,
                    PasswordChangedAt = DateTimeOffset.UtcNow
                },
                new User
                {
                    Username = "store_user",
                    Email = "store@dbptc.edu.et",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("StorePass123!"),
                    FullName = "Store Officer",
                    FatherName = "Alemu",
                    Role = Role.STORE_OFFICER,
                    Active = true,
                    PasswordChangedAt = DateTimeOffset.UtcNow
                },
                new User
                {
                    Username = "expired_user",
                    Email = "expired@dbptc.edu.et",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("ExpiredPass123!"),
                    FullName = "Expired Officer",
                    FatherName = "Tesfaye",
                    Role = Role.FINANCE_OFFICER,
                    Active = true,
                    PasswordChangedAt = DateTimeOffset.UtcNow.AddDays(-120)
                });
            await db.SaveChangesAsync();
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

    [Fact]
    public async Task FailedLoginsLockAccountAndAdminCanUnlock_AndLogoutRevokesToken()
    {
        using var factory = new AdminTestFactory();
        await factory.SeedUsersAsync();
        using var client = factory.CreateClient();

        for (int i = 0; i < 5; i++)
        {
            var failResp = await client.PostAsJsonAsync("/api/auth/login",
                new LoginRequest("store_user", "WrongPass!"), JsonOptions);
            Assert.Equal(HttpStatusCode.Unauthorized, failResp.StatusCode);
        }

        var lockedResp = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("store_user", "StorePass123!"), JsonOptions);
        Assert.Equal(HttpStatusCode.Unauthorized, lockedResp.StatusCode);

        var adminLogin = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("sysadmin", "AdminPass123!"), JsonOptions);
        adminLogin.EnsureSuccessStatusCode();
        var adminToken = (await adminLogin.Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>(JsonOptions))!.Data!.AccessToken;

        var usersResp = await client.SendAsync(AuthorizedJson(HttpMethod.Get, "/api/users?search=store_user", adminToken));
        var storeId = (await usersResp.Content.ReadFromJsonAsync<ApiResponse<PageResponse<UserResponse>>>(JsonOptions))!.Data!.Content[0].Id;

        var unlockResp = await client.SendAsync(AuthorizedJson(HttpMethod.Post, $"/api/admin/users/{storeId}/unlock", adminToken));
        Assert.Equal(HttpStatusCode.OK, unlockResp.StatusCode);

        var okLogin = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("store_user", "StorePass123!"), JsonOptions);
        Assert.Equal(HttpStatusCode.OK, okLogin.StatusCode);
        var storeToken = (await okLogin.Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>(JsonOptions))!.Data!.AccessToken;

        var logoutResp = await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/auth/logout", storeToken));
        Assert.Equal(HttpStatusCode.OK, logoutResp.StatusCode);

        var afterLogout = await client.SendAsync(AuthorizedJson(HttpMethod.Get, "/api/auth/me", storeToken));
        Assert.Equal(HttpStatusCode.Unauthorized, afterLogout.StatusCode);
    }

    [Fact]
    public async Task ExpiredPasswordAndPasswordResetForcePasswordChangeBeforeAccess()
    {
        using var factory = new AdminTestFactory();
        await factory.SeedUsersAsync();
        using var client = factory.CreateClient();

        var expLogin = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("expired_user", "ExpiredPass123!"), JsonOptions);
        expLogin.EnsureSuccessStatusCode();
        var expAuth = (await expLogin.Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>(JsonOptions))!.Data!;
        Assert.True(expAuth.MustChangePassword);

        var blockedDash = await client.SendAsync(AuthorizedJson(HttpMethod.Get, "/api/reports/dashboard", expAuth.AccessToken));
        Assert.Equal(HttpStatusCode.Forbidden, blockedDash.StatusCode);

        var changeResp = await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/auth/change-password", expAuth.AccessToken,
            new ChangePasswordRequest("ExpiredPass123!", "NewValidPass123!")));
        Assert.Equal(HttpStatusCode.OK, changeResp.StatusCode);

        var okDash = await client.SendAsync(AuthorizedJson(HttpMethod.Get, "/api/reports/dashboard", expAuth.AccessToken));
        Assert.Equal(HttpStatusCode.OK, okDash.StatusCode);

        var resetReqResp = await client.PostAsJsonAsync("/api/auth/password-reset-requests",
            new SubmitPasswordResetRequest("store_user", Role.STORE_OFFICER, "Alemu"), JsonOptions);
        Assert.Equal(HttpStatusCode.Accepted, resetReqResp.StatusCode);
        var resetId = (await resetReqResp.Content.ReadFromJsonAsync<ApiResponse<PasswordResetRequestResponse>>(JsonOptions))!.Data!.Id;

        var adminLogin = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("sysadmin", "AdminPass123!"), JsonOptions);
        var adminToken = (await adminLogin.Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>(JsonOptions))!.Data!.AccessToken;

        var approveReset = await client.SendAsync(AuthorizedJson(
            HttpMethod.Post, $"/api/admin/password-resets/{resetId}/decision", adminToken,
            new ReviewPasswordResetRequest(true, "Identity verified")));
        Assert.Equal(HttpStatusCode.OK, approveReset.StatusCode);
        var tempPassword = (await approveReset.Content.ReadFromJsonAsync<ApiResponse<PasswordResetDecisionResponse>>(JsonOptions))!.Data!.TemporaryPassword!;
        Assert.Equal("store_user2219", tempPassword);

        var tempLogin = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("store_user", tempPassword), JsonOptions);
        Assert.Equal(HttpStatusCode.OK, tempLogin.StatusCode);
        var tempAuth = (await tempLogin.Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>(JsonOptions))!.Data!;
        Assert.True(tempAuth.MustChangePassword);

        Assert.Equal(HttpStatusCode.Forbidden,
            (await client.SendAsync(AuthorizedJson(HttpMethod.Get, "/api/reports/dashboard", tempAuth.AccessToken))).StatusCode);

        var updateSettings = await client.SendAsync(AuthorizedJson(HttpMethod.Put, "/api/admin/security-settings", adminToken,
            new UpdateSecuritySettingsRequest(90, 5, 10, 24)));
        Assert.Equal(HttpStatusCode.OK, updateSettings.StatusCode);
        var updatedSettings = (await updateSettings.Content.ReadFromJsonAsync<ApiResponse<SecuritySettingsResponse>>(JsonOptions))!.Data!;
        Assert.Equal(10, updatedSettings.MinRejectionWordCount);
    }
}
