using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DbptcSpms.Api.Common;
using DbptcSpms.Api.Configuration;
using DbptcSpms.Api.Data;
using DbptcSpms.Api.Domain.Entities;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;
using Xunit.Abstractions;

namespace DbptcSpms.Tests;

public class ApiSecurityAndIntegrationTests(ITestOutputHelper output)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private sealed class TestApiFactory : WebApplicationFactory<Program>
    {
        private readonly string _dbName = $"spms_api_test_{Guid.NewGuid()}";

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureServices(services =>
            {
                services.AddDbContext<AppDbContext>(options =>
                    options.UseInMemoryDatabase(_dbName));
            });
        }

        public async Task SeedAdminAndDeanAsync(
            string adminUsername = "sysadmin",
            string deanUsername = "dean_admin",
            string password = "DeanPassword123!")
        {
            using var scope = Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            if (!await db.Users.AnyAsync(u => u.Username == adminUsername))
            {
                db.Users.Add(new User
                {
                    Username = adminUsername,
                    Email = $"{adminUsername}@dbptc.edu.et",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
                    FullName = "System Administrator",
                    FatherName = "Abebe",
                    Role = Role.SYSTEM_ADMIN,
                    Active = true,
                    PasswordChangedAt = DateTimeOffset.UtcNow
                });
            }
            if (!await db.Users.AnyAsync(u => u.Username == deanUsername))
            {
                db.Users.Add(new User
                {
                    Username = deanUsername,
                    Email = $"{deanUsername}@dbptc.edu.et",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
                    FullName = "College Dean",
                    FatherName = "Tadesse",
                    Role = Role.DEAN,
                    Active = true,
                    PasswordChangedAt = DateTimeOffset.UtcNow
                });
            }
            await db.SaveChangesAsync();
        }
    }

    private static async Task<AuthResponse> LoginAsync(HttpClient client, string username, string password)
    {
        var resp = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(username, password), JsonOptions);
        resp.EnsureSuccessStatusCode();
        var body = await resp.Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>(JsonOptions);
        return body!.Data!;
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
    public async Task SwaggerDocumentIsGeneratedAndUnauthenticatedRequestsReturn401()
    {
        using var factory = new TestApiFactory();
        using var client = factory.CreateClient();

        var swaggerResp = await client.GetAsync("/swagger/v1/swagger.json");
        Assert.Equal(HttpStatusCode.OK, swaggerResp.StatusCode);
        var swaggerJson = await swaggerResp.Content.ReadAsStringAsync();
        Assert.Contains("/api/auth/login", swaggerJson);
        Assert.Contains("/api/shelves", swaggerJson);
        Assert.Contains("/api/requisitions", swaggerJson);
        Assert.Contains("/api/receiving", swaggerJson);
        Assert.Contains("/api/issuing", swaggerJson);
        Assert.Contains("/api/assets", swaggerJson);
        Assert.Contains("/api/planning/calculate", swaggerJson);
        Assert.Contains("/api/reports/dashboard", swaggerJson);

        var unauthUsers = await client.GetAsync("/api/users");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthUsers.StatusCode);

        var unauthShelves = await client.GetAsync("/api/shelves");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthShelves.StatusCode);
    }

    [Fact]
    public async Task SwaggerUiAndOpenApiSpecificationVerifyAll24ControllersAndSecurityScheme()
    {
        using var factory = new TestApiFactory();
        using var client = factory.CreateClient();

        var uiResp = await client.GetAsync("/swagger/index.html");
        Assert.Equal(HttpStatusCode.OK, uiResp.StatusCode);
        var uiHtml = await uiResp.Content.ReadAsStringAsync();
        Assert.Contains("Swagger UI", uiHtml, StringComparison.OrdinalIgnoreCase);

        var jsonResp = await client.GetAsync("/swagger/v1/swagger.json");
        Assert.Equal(HttpStatusCode.OK, jsonResp.StatusCode);
        var jsonText = await jsonResp.Content.ReadAsStringAsync();

        using var doc = JsonDocument.Parse(jsonText);
        var root = doc.RootElement;

        Assert.StartsWith("3.0.", root.GetProperty("openapi").GetString());
        Assert.Equal("DBPTC Store and Property Management System API", root.GetProperty("info").GetProperty("title").GetString());
        Assert.Equal("v1", root.GetProperty("info").GetProperty("version").GetString());

        var securitySchemes = root.GetProperty("components").GetProperty("securitySchemes");
        Assert.True(securitySchemes.TryGetProperty("Bearer", out var bearerScheme));
        Assert.Equal("http", bearerScheme.GetProperty("type").GetString());
        Assert.Equal("bearer", bearerScheme.GetProperty("scheme").GetString());
        Assert.Equal("JWT", bearerScheme.GetProperty("bearerFormat").GetString());

        var paths = root.GetProperty("paths");
        var pathList = paths.EnumerateObject().Select(p => p.Name).OrderBy(p => p).ToList();

        var expectedRoutePrefixes = new[]
        {
            "/api/admin",
            "/api/approvals",
            "/api/assets",
            "/api/audit-logs",
            "/api/auth",
            "/api/clearances",
            "/api/departments",
            "/api/disposals",
            "/api/inventory",
            "/api/issuing",
            "/api/items",
            "/api/maintenance",
            "/api/notifications",
            "/api/planning",
            "/api/purchases",
            "/api/receiving",
            "/api/reports",
            "/api/requisitions",
            "/api/shelves",
            "/api/stock-taking",
            "/api/streams",
            "/api/technical-inspections",
            "/api/users",
            "/api/workshop",
            "/health"
        };

        foreach (var prefix in expectedRoutePrefixes)
        {
            Assert.Contains(pathList, p => p == prefix || p.StartsWith(prefix + "/", StringComparison.Ordinal));
        }

        var operationCount = 0;
        var tagSet = new HashSet<string>(StringComparer.Ordinal);
        foreach (var pathProp in paths.EnumerateObject())
        {
            foreach (var methodProp in pathProp.Value.EnumerateObject())
            {
                operationCount++;
                Assert.True(methodProp.Value.TryGetProperty("tags", out var tags) && tags.GetArrayLength() > 0,
                    $"Missing tags for {methodProp.Name.ToUpperInvariant()} {pathProp.Name}");
                foreach (var tag in tags.EnumerateArray())
                {
                    tagSet.Add(tag.GetString()!);
                }
                Assert.True(methodProp.Value.TryGetProperty("responses", out var responses) && responses.EnumerateObject().Any(),
                    $"Missing responses for {methodProp.Name.ToUpperInvariant()} {pathProp.Name}");
            }
        }

        var schemaCount = root.GetProperty("components").GetProperty("schemas").EnumerateObject().Count();
        Assert.True(schemaCount > 0);
        Assert.Equal(27, tagSet.Count);
        Assert.Contains("Health", tagSet);
        Assert.Contains("DepartmentHeadRequests", tagSet);
        Assert.Contains("SystemLocks", tagSet);

        var xmlPath = Path.Combine(AppContext.BaseDirectory, "DbptcSpms.Api.xml");
        Assert.True(File.Exists(xmlPath), $"Expected Swagger XML documentation file at {xmlPath}");

        output.WriteLine($"Swagger check summary: paths={pathList.Count}, operations={operationCount}, tags={tagSet.Count}, schemas={schemaCount}, xmlExists={File.Exists(xmlPath)}");
        output.WriteLine("Tags: " + string.Join(", ", tagSet.OrderBy(t => t)));
    }

    [Fact]
    public async Task HealthEndpointReturns200HealthyWithDatabaseConnected()
    {
        using var factory = new TestApiFactory();
        using var client = factory.CreateClient();

        var resp = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var body = await resp.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        Assert.Equal("Healthy", doc.RootElement.GetProperty("status").GetString());
        Assert.Equal("Connected", doc.RootElement.GetProperty("database").GetString());
    }

    [Fact]
    public async Task DbInitializerSeedsSecuritySettingsAndInitialAdminIdempotently()
    {
        var dbName = $"seed_test_{Guid.NewGuid()}";
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(dbName));
        services.Configure<SeedOptions>(o =>
        {
            o.Enabled = true;
            o.AutoMigrate = false;
            o.AdminUsername = "root_admin";
            o.AdminEmail = "root_admin@dbptc.edu.et";
            o.AdminPassword = "InitialSeedPassword123!";
            o.AdminFullName = "DBPTC Root Admin";
            o.AdminFatherName = "College";
        });

        await using var provider = services.BuildServiceProvider();
        await DbInitializer.InitializeAsync(provider);
        await DbInitializer.InitializeAsync(provider);

        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(1, await db.SecuritySettings.CountAsync());
        Assert.Equal(1, await db.Users.CountAsync(u => u.Role == Role.SYSTEM_ADMIN));

        var admin = await db.Users.SingleAsync(u => u.Username == "root_admin");
        Assert.True(admin.Active);
        Assert.True(admin.MustChangePassword);
        Assert.True(BCrypt.Net.BCrypt.Verify("InitialSeedPassword123!", admin.PasswordHash));
    }

    [Fact]
    public async Task RefreshTokenCannotBeUsedAsBearerAccessToken()
    {
        using var factory = new TestApiFactory();
        await factory.SeedAdminAndDeanAsync();
        using var client = factory.CreateClient();

        var auth = await LoginAsync(client, "dean_admin", "DeanPassword123!");
        using var req = AuthorizedJson(HttpMethod.Get, "/api/auth/me", auth.RefreshToken);
        var resp = await client.SendAsync(req);

        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task FullHttpWorkflow_EnforcesRbacValidationAndExecutesStoreRequisitionFlow()
    {
        using var factory = new TestApiFactory();
        await factory.SeedAdminAndDeanAsync();
        using var client = factory.CreateClient();

        var adminToken = (await LoginAsync(client, "sysadmin", "DeanPassword123!")).AccessToken;
        var deanToken = (await LoginAsync(client, "dean_admin", "DeanPassword123!")).AccessToken;

        var deptResp = await client.SendAsync(AuthorizedJson(
            HttpMethod.Post, "/api/departments", adminToken,
            new DepartmentRequest("ICT", "Information Technology", "ICT Dept", 18, true)));
        Assert.Equal(HttpStatusCode.Created, deptResp.StatusCode);
        var dept = (await deptResp.Content.ReadFromJsonAsync<ApiResponse<DepartmentResponse>>(JsonOptions))!.Data!;

        var streamResp = await client.SendAsync(AuthorizedJson(
            HttpMethod.Post, "/api/streams", adminToken,
            new StreamRequest(dept.Id, "ICT-SW", "Software Engineering", null, true)));
        Assert.Equal(HttpStatusCode.Created, streamResp.StatusCode);
        var stream = (await streamResp.Content.ReadFromJsonAsync<ApiResponse<StreamResponse>>(JsonOptions))!.Data!;

        await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/users", adminToken,
            new CreateUserRequest("shop_u", "shop@dbptc.edu.et", "Pass12345!", "Shop Assistant", Role.SHOP_ASSISTANT, dept.Id, stream.Id, "Bekele")));
        await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/users", adminToken,
            new CreateUserRequest("head_u", "head@dbptc.edu.et", "Pass12345!", "Dept Head", Role.DEPARTMENT_HEAD, dept.Id, null, "Dawit")));
        await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/users", adminToken,
            new CreateUserRequest("fin_u", "fin@dbptc.edu.et", "Pass12345!", "Finance Officer", Role.FINANCE_OFFICER, null, null, "Girma")));
        await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/users", adminToken,
            new CreateUserRequest("store_u", "store@dbptc.edu.et", "Pass12345!", "Store Officer", Role.STORE_OFFICER, null, null, "Hailu")));

        var streamToken = (await LoginAsync(client, "shop_u", "Pass12345!")).AccessToken;
        var headToken = (await LoginAsync(client, "head_u", "Pass12345!")).AccessToken;
        var financeToken = (await LoginAsync(client, "fin_u", "Pass12345!")).AccessToken;
        var storeToken = (await LoginAsync(client, "store_u", "Pass12345!")).AccessToken;

        Assert.Equal(HttpStatusCode.Forbidden,
            (await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/shelves", adminToken,
                new ShelfRequest("SH-ADM", "X", "Loc", null, 10)))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await client.SendAsync(AuthorizedJson(HttpMethod.Get, "/api/admin/security-settings", deanToken))).StatusCode);

        Assert.Equal(HttpStatusCode.Forbidden,
            (await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/shelves", streamToken,
                new ShelfRequest("SH-X", "X", "Loc", null, 10)))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/users", storeToken,
                new CreateUserRequest("x", "x@dbptc.edu.et", "Pass12345!", "X", Role.STORE_OFFICER, null, null)))).StatusCode);

        Assert.Equal(HttpStatusCode.BadRequest,
            (await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/shelves", storeToken,
                new ShelfRequest("", "", "", null, 0)))).StatusCode);

        var catResp = await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/items/categories", storeToken,
            new ItemCategoryRequest("STAT", "Stationery", ItemType.CONSUMABLE, null)));
        Assert.Equal(HttpStatusCode.Created, catResp.StatusCode);
        var cat = (await catResp.Content.ReadFromJsonAsync<ApiResponse<ItemCategoryResponse>>(JsonOptions))!.Data!;

        var itemResp = await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/items", storeToken,
            new ItemRequest(cat.Id, "A4-PAPER", "A4 Paper", null, "REAM", ItemType.CONSUMABLE, 5m, 250m, null, null, true)));
        Assert.Equal(HttpStatusCode.Created, itemResp.StatusCode);
        var item = (await itemResp.Content.ReadFromJsonAsync<ApiResponse<ItemResponse>>(JsonOptions))!.Data!;

        var shelfResp = await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/shelves", storeToken,
            new ShelfRequest("SH-01", "Main Shelf 1", "Aisle A", null, 100)));
        Assert.Equal(HttpStatusCode.Created, shelfResp.StatusCode);
        var shelf = (await shelfResp.Content.ReadFromJsonAsync<ApiResponse<ShelfResponse>>(JsonOptions))!.Data!;

        var directActivate = await client.SendAsync(AuthorizedJson(HttpMethod.Post, $"/api/shelves/{shelf.Id}/activate", storeToken));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, directActivate.StatusCode);

        await client.SendAsync(AuthorizedJson(HttpMethod.Post, $"/api/shelves/{shelf.Id}/submit", storeToken));

        Assert.Equal(HttpStatusCode.Forbidden,
            (await client.SendAsync(AuthorizedJson(HttpMethod.Post, $"/api/shelves/{shelf.Id}/review", storeToken,
                new ShelfReviewRequest(ShelfReviewDecision.APPROVE, "Self")))).StatusCode);

        Assert.Equal(HttpStatusCode.OK,
            (await client.SendAsync(AuthorizedJson(HttpMethod.Post, $"/api/shelves/{shelf.Id}/review", deanToken,
                new ShelfReviewRequest(ShelfReviewDecision.APPROVE, "Approved")))).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await client.SendAsync(AuthorizedJson(HttpMethod.Post, $"/api/shelves/{shelf.Id}/activate", storeToken))).StatusCode);

        var m19Resp = await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/receiving", storeToken,
            new CreateGoodsReceivingRequest(
                "M19-HTTP-01", null, "Addis Stationery", "INV-1", null, null, null,
                [new GoodsReceivingItemRequest(item.Id, shelf.Id, 20m, 250m, null, null, null)])));
        Assert.Equal(HttpStatusCode.Created, m19Resp.StatusCode);

        var reqResp = await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/requisitions", streamToken,
            new CreateRequisitionRequest(RequisitionType.MATERIAL, "Exam printing", null, true,
                [new RequisitionItemRequest(item.Id, 8m, null)])));
        Assert.Equal(HttpStatusCode.Created, reqResp.StatusCode);
        var requisition = (await reqResp.Content.ReadFromJsonAsync<ApiResponse<RequisitionResponse>>(JsonOptions))!.Data!;

        Assert.Equal(HttpStatusCode.OK,
            (await client.SendAsync(AuthorizedJson(HttpMethod.Post, $"/api/approvals/requisitions/{requisition.Id}/department-review", headToken,
                new DepartmentReviewRequest(DepartmentReviewAction.FORWARD, null, "Forwarded")))).StatusCode);

        Assert.Equal(HttpStatusCode.Forbidden,
            (await client.SendAsync(AuthorizedJson(HttpMethod.Post, $"/api/approvals/requisitions/{requisition.Id}/dean-decision", financeToken,
                new DeanRequisitionDecisionRequest(DeanDecision.APPROVE, null, null)))).StatusCode);

        Assert.Equal(HttpStatusCode.OK,
            (await client.SendAsync(AuthorizedJson(HttpMethod.Post, $"/api/approvals/requisitions/{requisition.Id}/dean-decision", deanToken,
                new DeanRequisitionDecisionRequest(DeanDecision.APPROVE, null, "Approved")))).StatusCode);

        Assert.Equal(HttpStatusCode.OK,
            (await client.SendAsync(AuthorizedJson(HttpMethod.Post, $"/api/approvals/requisitions/{requisition.Id}/availability-check", storeToken))).StatusCode);

        Assert.Equal(HttpStatusCode.Forbidden,
            (await client.SendAsync(AuthorizedJson(HttpMethod.Post, $"/api/approvals/requisitions/{requisition.Id}/finance-authorize", headToken))).StatusCode);

        Assert.Equal(HttpStatusCode.OK,
            (await client.SendAsync(AuthorizedJson(HttpMethod.Post, $"/api/approvals/requisitions/{requisition.Id}/finance-authorize", financeToken))).StatusCode);

        var m22Resp = await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/issuing", storeToken,
            new CreateGoodsIssuingRequest(
                "M22-HTTP-01", requisition.Id, null, null, "Issued",
                [new GoodsIssuingItemRequest(requisition.Items[0].Id, shelf.Id, 8m, null)])));
        Assert.Equal(HttpStatusCode.Created, m22Resp.StatusCode);

        var dashResp = await client.SendAsync(AuthorizedJson(HttpMethod.Get, "/api/reports/dashboard", deanToken));
        Assert.Equal(HttpStatusCode.OK, dashResp.StatusCode);
        var dash = (await dashResp.Content.ReadFromJsonAsync<ApiResponse<DashboardSummaryResponse>>(JsonOptions))!.Data!;
        Assert.Equal(1, dash.ActiveShelvesCount);
        Assert.Equal(1, dash.TotalActiveItems);

        var invResp = await client.SendAsync(AuthorizedJson(HttpMethod.Get, $"/api/inventory?itemId={item.Id}", storeToken));
        var inv = (await invResp.Content.ReadFromJsonAsync<ApiResponse<PageResponse<InventoryStockResponse>>>(JsonOptions))!.Data!;
        Assert.Equal(12m, inv.Content[0].QuantityOnHand);
    }

    [Fact]
    public async Task AdminCanDynamicallyConfigureWorkflow_SkipDisabledStages_AndRouteStoreAvailability()
    {
        using var factory = new TestApiFactory();
        await factory.SeedAdminAndDeanAsync();
        using var client = factory.CreateClient();

        var adminToken = (await LoginAsync(client, "sysadmin", "DeanPassword123!")).AccessToken;
        var deanToken = (await LoginAsync(client, "dean_admin", "DeanPassword123!")).AccessToken;

        // 1. Default workflow starts with STREAM_SUBMISSION -> DEPT_HEAD_REVIEW -> DEAN_APPROVAL -> STORE_AVAILABILITY_CHECK (Yes/No)
        var getWfResp = await client.SendAsync(AuthorizedJson(HttpMethod.Get, "/api/admin/workflows/REQUISITION", adminToken));
        Assert.Equal(HttpStatusCode.OK, getWfResp.StatusCode);
        var defaultWf = (await getWfResp.Content.ReadFromJsonAsync<ApiResponse<WorkflowDefinitionResponse>>(JsonOptions))!.Data!;
        Assert.Equal(7, defaultWf.Steps.Count);
        Assert.Equal(
            new[] { "STREAM_SUBMISSION", "DEPT_HEAD_REVIEW", "DEAN_APPROVAL", "STORE_AVAILABILITY_CHECK", "FINANCE_VERIFICATION", "FINANCE_AUTHORIZATION", "STORE_ISSUANCE" },
            defaultWf.Steps.Select(s => s.StepKey).ToArray());
        Assert.True(defaultWf.Steps[3].HasAvailabilityBranch);
        Assert.Equal("FINANCE_VERIFICATION", defaultWf.Steps[3].YesNextStepKey);
        Assert.Equal("PURCHASE_REQUISITION", defaultWf.Steps[3].NoNextStepKey);

        // 2. Setup dept, stream, stream user, store user, and catalog item
        var dept = (await (await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/departments", adminToken,
            new DepartmentRequest("ENG", "Engineering", null, 8, true)))).Content.ReadFromJsonAsync<ApiResponse<DepartmentResponse>>(JsonOptions))!.Data!;
        var stream = (await (await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/streams", adminToken,
            new StreamRequest(dept.Id, "ENG-1", "Civil Stream", null, true)))).Content.ReadFromJsonAsync<ApiResponse<StreamResponse>>(JsonOptions))!.Data!;

        await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/users", adminToken,
            new CreateUserRequest("eng_stream", "eng_stream@dbptc.edu.et", "Pass12345!", "Eng Stream", Role.STREAM, dept.Id, stream.Id)));
        await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/users", adminToken,
            new CreateUserRequest("wf_store", "wf_store@dbptc.edu.et", "Pass12345!", "Store Officer", Role.STORE_OFFICER, null, null)));

        var streamToken = (await LoginAsync(client, "eng_stream", "Pass12345!")).AccessToken;
        var storeToken = (await LoginAsync(client, "wf_store", "Pass12345!")).AccessToken;

        var cat = (await (await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/items/categories", storeToken,
            new ItemCategoryRequest("CONS-WF", "Consumables", ItemType.CONSUMABLE, null)))).Content.ReadFromJsonAsync<ApiResponse<ItemCategoryResponse>>(JsonOptions))!.Data!;
        var marker = (await (await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/items", storeToken,
            new ItemRequest(cat.Id, "MRK-01", "Whiteboard Marker", null, "Box", ItemType.CONSUMABLE, 5m, 120m, null, null, true)))).Content.ReadFromJsonAsync<ApiResponse<ItemResponse>>(JsonOptions))!.Data!;

        // 3. Admin dynamically disables DEPT_HEAD_REVIEW and routes YES branch directly to FINANCE_AUTHORIZATION
        var editedSteps = defaultWf.Steps.Select(s => new WorkflowStepUpdateItem(
            s.StepKey,
            s.StepName,
            s.StepOrder,
            s.AssignedRole,
            s.StepKey == "DEPT_HEAD_REVIEW" ? false : s.Enabled,
            s.CanReject,
            s.RequiresComment,
            s.HasAvailabilityBranch,
            s.StepKey == "STORE_AVAILABILITY_CHECK" ? "FINANCE_AUTHORIZATION" : s.YesNextStepKey,
            s.NoNextStepKey)).ToList();

        var updateWfResp = await client.SendAsync(AuthorizedJson(HttpMethod.Put, "/api/admin/workflows/REQUISITION", adminToken,
            new UpdateWorkflowConfigRequest(editedSteps)));
        Assert.Equal(HttpStatusCode.OK, updateWfResp.StatusCode);

        // Non-admin receives the updated workflow via /api/approvals/workflow-config
        var pubWfResp = await client.SendAsync(AuthorizedJson(HttpMethod.Get, "/api/approvals/workflow-config", streamToken));
        Assert.Equal(HttpStatusCode.OK, pubWfResp.StatusCode);
        var pubWf = (await pubWfResp.Content.ReadFromJsonAsync<ApiResponse<WorkflowDefinitionResponse>>(JsonOptions))!.Data!;
        Assert.False(pubWf.Steps.Single(s => s.StepKey == "DEPT_HEAD_REVIEW").Enabled);

        // 4. Stream submits requisition -> automatically skips disabled DEPT_HEAD_REVIEW to DEPT_HEAD_REVIEWED -> Dean approves directly
        var req = (await (await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/requisitions", streamToken,
            new CreateRequisitionRequest(RequisitionType.MATERIAL, "Classroom markers", null, true,
                [new RequisitionItemRequest(marker.Id, 4m, null)])))).Content.ReadFromJsonAsync<ApiResponse<RequisitionResponse>>(JsonOptions))!.Data!;
        Assert.Equal(RequisitionStatus.DEPT_HEAD_REVIEWED, req.Status);

        var deanApproved = await client.SendAsync(AuthorizedJson(HttpMethod.Post, $"/api/approvals/requisitions/{req.Id}/dean-decision", deanToken,
            new DeanRequisitionDecisionRequest(DeanDecision.APPROVE, null, "Approved directly")));
        Assert.Equal(HttpStatusCode.OK, deanApproved.StatusCode);

        // 5. Store checks stock with zero stock -> records Availability=NO -> PURCHASE_REQUISITION in history
        var availResp = await client.SendAsync(AuthorizedJson(HttpMethod.Post, $"/api/approvals/requisitions/{req.Id}/availability-check", storeToken));
        Assert.Equal(HttpStatusCode.OK, availResp.StatusCode);

        var histResp = await client.SendAsync(AuthorizedJson(HttpMethod.Get, $"/api/approvals/requisitions/{req.Id}/history", storeToken));
        var hist = (await histResp.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<RequisitionApprovalResponse>>>(JsonOptions))!.Data!;
        Assert.Contains(hist, h => h.Stage == ApprovalStage.STORE_AVAILABILITY_CHECK && h.Comment != null && h.Comment.Contains("Availability=NO"));

        // 6. Reset restores default DBPTC sequence
        var resetResp = await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/admin/workflows/REQUISITION/reset", adminToken));
        Assert.Equal(HttpStatusCode.OK, resetResp.StatusCode);
        var resetWf = (await resetResp.Content.ReadFromJsonAsync<ApiResponse<WorkflowDefinitionResponse>>(JsonOptions))!.Data!;
        Assert.True(resetWf.Steps.Single(s => s.StepKey == "DEPT_HEAD_REVIEW").Enabled);
    }
}
