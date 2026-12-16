using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using DbptcSpms.Api.Common;
using DbptcSpms.Api.Configuration;
using DbptcSpms.Api.Data;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;
using Xunit.Abstractions;

namespace DbptcSpms.Tests;

public class PostgresEndToEndTests(ITestOutputHelper output) : IAsyncLifetime
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private string _adminConnString = string.Empty;
    private string _testDbName = string.Empty;
    private string _testConnString = string.Empty;

    public Task InitializeAsync()
    {
        var baseConn = Environment.GetEnvironmentVariable("DBPTC_PG_TEST_CONN");
        if (string.IsNullOrWhiteSpace(baseConn))
        {
            var appSettingsPath = Path.GetFullPath(
                Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Backend", "appsettings.json"));
            var config = new ConfigurationBuilder()
                .AddJsonFile(appSettingsPath, optional: false)
                .AddEnvironmentVariables()
                .Build();
            baseConn = config.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection was not found.");
        }

        _testDbName = $"dbptc_spms_e2e_{Guid.NewGuid():N}"[..28];

        var testBuilder = new NpgsqlConnectionStringBuilder(baseConn)
        {
            Database = _testDbName,
            Timeout = 60,
            CommandTimeout = 60
        };
        _testConnString = testBuilder.ConnectionString;

        var adminBuilder = new NpgsqlConnectionStringBuilder(baseConn)
        {
            Database = "postgres",
            Timeout = 60,
            CommandTimeout = 60
        };
        _adminConnString = adminBuilder.ConnectionString;

        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        if (string.IsNullOrWhiteSpace(_adminConnString) || string.IsNullOrWhiteSpace(_testDbName))
        {
            return;
        }

        NpgsqlConnection.ClearAllPools();
        await using var conn = new NpgsqlConnection(_adminConnString);
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = $"DROP DATABASE IF EXISTS \"{_testDbName}\" WITH (FORCE);";
        await cmd.ExecuteNonQueryAsync();
    }

    private sealed class PostgresApiFactory(string connString) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureServices(services =>
            {
                services.AddDbContext<AppDbContext>(options =>
                    options.UseNpgsql(connString));
                services.Configure<SeedOptions>(o =>
                {
                    o.Enabled = true;
                    o.AutoMigrate = true;
                    o.AdminUsername = "pg_sysadmin";
                    o.AdminEmail = "pg_sysadmin@dbptc.edu.et";
                    o.AdminPassword = "InitialPgPassword123!";
                    o.AdminFullName = "PostgreSQL System Admin";
                    o.AdminFatherName = "College";
                });
            });
        }
    }

    private static async Task<T> ReadDataAsync<T>(HttpResponseMessage resp)
    {
        var bodyText = await resp.Content.ReadAsStringAsync();
        Assert.True(resp.IsSuccessStatusCode, $"HTTP {(int)resp.StatusCode}: {bodyText}");
        var envelope = JsonSerializer.Deserialize<ApiResponse<T>>(bodyText, JsonOptions);
        Assert.NotNull(envelope);
        Assert.NotNull(envelope!.Data);
        return envelope.Data!;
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
    public async Task FullPostgreSqlEndToEnd_Migrations_Seeding_Transactions_And_Reports()
    {
        using var factory = new PostgresApiFactory(_testConnString);

        // 1. Run real EF Core migrations + seeding twice (verify idempotency on PostgreSQL)
        await DbInitializer.InitializeAsync(factory.Services);
        await DbInitializer.InitializeAsync(factory.Services);

        using var client = factory.CreateClient();

        // 2. Live /health check against isolated PostgreSQL DB
        var healthResp = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, healthResp.StatusCode);

        // 3. Login with seeded admin -> verify MustChangePassword=true blocks operational endpoints until changed
        var initLoginResp = await client.PostAsJsonAsync(
            "/api/auth/login", new LoginRequest("pg_sysadmin", "InitialPgPassword123!"), JsonOptions);
        var initAuth = await ReadDataAsync<AuthResponse>(initLoginResp);
        Assert.True(initAuth.MustChangePassword);

        var blockedUsers = await client.SendAsync(AuthorizedJson(HttpMethod.Get, "/api/users", initAuth.AccessToken));
        Assert.Equal(HttpStatusCode.Forbidden, blockedUsers.StatusCode);

        var chgResp = await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/auth/change-password", initAuth.AccessToken,
            new ChangePasswordRequest("InitialPgPassword123!", "UpdatedPgAdmin123!")));
        Assert.Equal(HttpStatusCode.OK, chgResp.StatusCode);

        var adminAuth = await ReadDataAsync<AuthResponse>(await client.PostAsJsonAsync(
            "/api/auth/login", new LoginRequest("pg_sysadmin", "UpdatedPgAdmin123!"), JsonOptions));
        Assert.False(adminAuth.MustChangePassword);
        var adminToken = adminAuth.AccessToken;

        // 4. Create Department, Stream, and role users in PostgreSQL
        var dept = await ReadDataAsync<DepartmentResponse>(await client.SendAsync(AuthorizedJson(
            HttpMethod.Post, "/api/departments", adminToken,
            new DepartmentRequest("ICT", "Information Technology", "ICT Trades", 10, true))));

        var stream = await ReadDataAsync<StreamResponse>(await client.SendAsync(AuthorizedJson(
            HttpMethod.Post, "/api/streams", adminToken,
            new StreamRequest(dept.Id, "ICT-WEB", "Web Development", null, true))));

        await ReadDataAsync<UserResponse>(await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/users", adminToken,
            new CreateUserRequest("pg_dean", "pg_dean@dbptc.edu.et", "Pass12345!", "Dean", Role.DEAN, null, null, "Abebe"))));
        await ReadDataAsync<UserResponse>(await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/users", adminToken,
            new CreateUserRequest("pg_head", "pg_head@dbptc.edu.et", "Pass12345!", "Head", Role.DEPARTMENT_HEAD, dept.Id, null, "Kebede"))));
        await ReadDataAsync<UserResponse>(await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/users", adminToken,
            new CreateUserRequest("pg_fin", "pg_fin@dbptc.edu.et", "Pass12345!", "Finance", Role.FINANCE_OFFICER, null, null, "Bekele"))));
        await ReadDataAsync<UserResponse>(await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/users", adminToken,
            new CreateUserRequest("pg_store", "pg_store@dbptc.edu.et", "Pass12345!", "Store", Role.STORE_OFFICER, null, null, "Tadesse"))));
        await ReadDataAsync<UserResponse>(await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/users", adminToken,
            new CreateUserRequest("pg_stream", "pg_stream@dbptc.edu.et", "Pass12345!", "Stream", Role.STREAM, dept.Id, stream.Id, "Hailu"))));

        var deanToken = (await ReadDataAsync<AuthResponse>(await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("pg_dean", "Pass12345!"), JsonOptions))).AccessToken;
        var headToken = (await ReadDataAsync<AuthResponse>(await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("pg_head", "Pass12345!"), JsonOptions))).AccessToken;
        var finToken = (await ReadDataAsync<AuthResponse>(await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("pg_fin", "Pass12345!"), JsonOptions))).AccessToken;
        var storeToken = (await ReadDataAsync<AuthResponse>(await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("pg_store", "Pass12345!"), JsonOptions))).AccessToken;
        var streamToken = (await ReadDataAsync<AuthResponse>(await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("pg_stream", "Pass12345!"), JsonOptions))).AccessToken;

        // 5. Shelf workflow + Catalog + Model 19 Serializable PostgreSQL transaction
        var shelf = await ReadDataAsync<ShelfResponse>(await client.SendAsync(AuthorizedJson(
            HttpMethod.Post, "/api/shelves", storeToken, new ShelfRequest("PG-SH-01", "PG Rack 1", "Central Store", null, 300))));
        await ReadDataAsync<ShelfResponse>(await client.SendAsync(AuthorizedJson(HttpMethod.Post, $"/api/shelves/{shelf.Id}/submit", storeToken)));
        await ReadDataAsync<ShelfResponse>(await client.SendAsync(AuthorizedJson(HttpMethod.Post, $"/api/shelves/{shelf.Id}/review", deanToken,
            new ShelfReviewRequest(ShelfReviewDecision.APPROVE, "Approved"))));
        var activeShelf = await ReadDataAsync<ShelfResponse>(await client.SendAsync(AuthorizedJson(HttpMethod.Post, $"/api/shelves/{shelf.Id}/activate", storeToken)));
        Assert.Equal(ShelfStatus.ACTIVE, activeShelf.Status);

        var cat = await ReadDataAsync<ItemCategoryResponse>(await client.SendAsync(AuthorizedJson(
            HttpMethod.Post, "/api/items/categories", storeToken, new ItemCategoryRequest("CONS", "Consumables", ItemType.CONSUMABLE, null))));
        var paper = await ReadDataAsync<ItemResponse>(await client.SendAsync(AuthorizedJson(
            HttpMethod.Post, "/api/items", storeToken,
            new ItemRequest(cat.Id, "PAP-A4", "A4 Paper", null, "Ream", ItemType.CONSUMABLE, 10m, 450m, null, null, true))));

        var m19 = await ReadDataAsync<GoodsReceivingVoucherResponse>(await client.SendAsync(AuthorizedJson(
            HttpMethod.Post, "/api/receiving", storeToken,
            new CreateGoodsReceivingRequest("M19-PG-01", null, "Ethio Stationery", "INV-1", null, new DateOnly(2026, 12, 15), "Verified",
                [new GoodsReceivingItemRequest(paper.Id, activeShelf.Id, 50m, 450m, "B1", null, null)]))));
        Assert.Equal(22500m, m19.TotalAmount);

        // 6. Requisition workflow (with 50-word rejection check) + Model 22 partial/full Serializable PostgreSQL transactions
        var req = await ReadDataAsync<RequisitionResponse>(await client.SendAsync(AuthorizedJson(
            HttpMethod.Post, "/api/requisitions", streamToken,
            new CreateRequisitionRequest(RequisitionType.MATERIAL, "Printing exam papers", new DateOnly(2026, 12, 20), true,
                [new RequisitionItemRequest(paper.Id, 12m, null)]))));

        var badReject = await client.SendAsync(AuthorizedJson(
            HttpMethod.Post, $"/api/approvals/requisitions/{req.Id}/department-review", headToken,
            new DepartmentReviewRequest(DepartmentReviewAction.REJECT, null, "Too short reason")));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, badReject.StatusCode);

        await ReadDataAsync<RequisitionResponse>(await client.SendAsync(AuthorizedJson(
            HttpMethod.Post, $"/api/approvals/requisitions/{req.Id}/department-review", headToken,
            new DepartmentReviewRequest(DepartmentReviewAction.FORWARD, null, "Forwarded"))));
        await ReadDataAsync<RequisitionResponse>(await client.SendAsync(AuthorizedJson(
            HttpMethod.Post, $"/api/approvals/requisitions/{req.Id}/dean-decision", deanToken,
            new DeanRequisitionDecisionRequest(DeanDecision.APPROVE, null, "Approved"))));
        await ReadDataAsync<RequisitionResponse>(await client.SendAsync(AuthorizedJson(
            HttpMethod.Post, $"/api/approvals/requisitions/{req.Id}/availability-check", storeToken, new WorkflowActionRequest("In stock"))));
        await ReadDataAsync<RequisitionResponse>(await client.SendAsync(AuthorizedJson(
            HttpMethod.Post, $"/api/approvals/requisitions/{req.Id}/finance-verify", finToken, new WorkflowActionRequest("Verified"))));
        await ReadDataAsync<RequisitionResponse>(await client.SendAsync(AuthorizedJson(
            HttpMethod.Post, $"/api/approvals/requisitions/{req.Id}/finance-authorize", finToken, new WorkflowActionRequest("Authorized"))));

        var reqItemId = req.Items[0].Id;
        var m22Partial = await ReadDataAsync<GoodsIssuingVoucherResponse>(await client.SendAsync(AuthorizedJson(
            HttpMethod.Post, "/api/issuing", storeToken,
            new CreateGoodsIssuingRequest("M22-PG-01", req.Id, null, new DateOnly(2026, 12, 15), "Part 1",
                [new GoodsIssuingItemRequest(reqItemId, activeShelf.Id, 5m, null)]))));
        Assert.True(m22Partial.IsPartial);

        var m22Final = await ReadDataAsync<GoodsIssuingVoucherResponse>(await client.SendAsync(AuthorizedJson(
            HttpMethod.Post, "/api/issuing", storeToken,
            new CreateGoodsIssuingRequest("M22-PG-02", req.Id, null, new DateOnly(2026, 12, 15), "Part 2",
                [new GoodsIssuingItemRequest(reqItemId, activeShelf.Id, 7m, null)]))));
        Assert.False(m22Final.IsPartial);

        var fulfilledReq = await ReadDataAsync<RequisitionResponse>(await client.SendAsync(AuthorizedJson(
            HttpMethod.Get, $"/api/requisitions/{req.Id}", streamToken)));
        Assert.Equal(RequisitionStatus.FULFILLED, fulfilledReq.Status);
        Assert.Equal(0m, fulfilledReq.Items[0].OutstandingQuantity);

        // 7. Monthly Consumable Planning + Inventory & PDF Report verification on real PostgreSQL
        await ReadDataAsync<AllocationStandardResponse>(await client.SendAsync(AuthorizedJson(
            HttpMethod.Post, "/api/planning/standards", deanToken,
            new AllocationStandardRequest(paper.Id, 2m, new DateOnly(2026, 12, 1), null, true))));
        var plan = await ReadDataAsync<MonthlyConsumablePlanResponse>(await client.SendAsync(AuthorizedJson(
            HttpMethod.Post, "/api/planning/calculate", deanToken, new CalculateMonthlyPlanRequest(2026, 12, dept.Id))));
        Assert.Equal(20m, plan.Items[0].CalculatedQuantity);

        var invPage = await ReadDataAsync<PageResponse<InventoryStockResponse>>(await client.SendAsync(AuthorizedJson(
            HttpMethod.Get, $"/api/inventory?itemId={paper.Id}", storeToken)));
        Assert.Single(invPage.Content);
        Assert.Equal(38m, invPage.Content[0].QuantityOnHand);

        var pdfResp = await client.SendAsync(AuthorizedJson(HttpMethod.Get, "/api/reports/pdf/store-inventory", storeToken));
        Assert.Equal(HttpStatusCode.OK, pdfResp.StatusCode);
        var pdfBytes = await pdfResp.Content.ReadAsByteArrayAsync();
        Assert.StartsWith("%PDF-", Encoding.ASCII.GetString(pdfBytes, 0, 5));

        output.WriteLine($"PostgreSQL E2E verified on isolated DB '{_testDbName}': M19=50, M22=5+7, Stock=38, Plan=20, PDF={pdfBytes.Length} bytes.");
    }
}
