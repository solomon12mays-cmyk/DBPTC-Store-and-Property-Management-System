using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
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

public class FinalUseCaseApiTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private sealed class FullApiFactory : WebApplicationFactory<Program>
    {
        private readonly string _dbName = $"spms_final_uc_{Guid.NewGuid()}";

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureServices(services =>
            {
                services.AddDbContext<AppDbContext>(options =>
                    options.UseInMemoryDatabase(_dbName));
            });
        }

        public async Task SeedSystemAdminAsync()
        {
            using var scope = Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Users.Add(new User
            {
                Username = "sysadmin",
                Email = "sysadmin@dbptc.edu.et",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("AdminPass123!"),
                FullName = "System Admin",
                FatherName = "Abebe",
                Role = Role.SYSTEM_ADMIN,
                Active = true,
                PasswordChangedAt = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync();
        }
    }

    private static async Task<AuthResponse> LoginAsync(HttpClient client, string username, string password)
    {
        var resp = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(username, password), JsonOptions);
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>(JsonOptions))!.Data!;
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
    public async Task EndToEnd_Workshop_Clearance_Verification_Valuation_TechnicalInspection_Disposal_And_PdfReports()
    {
        using var factory = new FullApiFactory();
        await factory.SeedSystemAdminAsync();
        using var client = factory.CreateClient();

        var adminToken = (await LoginAsync(client, "sysadmin", "AdminPass123!")).AccessToken;

        // 1. Setup Org & all 7 institutional actors
        var dept = (await (await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/departments", adminToken,
            new DepartmentRequest("MECH", "Mechanical Engineering", null, 12, true))))
            .Content.ReadFromJsonAsync<ApiResponse<DepartmentResponse>>(JsonOptions))!.Data!;

        var stream = (await (await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/streams", adminToken,
            new StreamRequest(dept.Id, "MECH-W", "Welding Workshop", null, true))))
            .Content.ReadFromJsonAsync<ApiResponse<StreamResponse>>(JsonOptions))!.Data!;

        var shopUser = (await (await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/users", adminToken,
            new CreateUserRequest("shop1", "shop1@dbptc.edu.et", "Pass12345!", "Shop Custodian", Role.SHOP_ASSISTANT, dept.Id, stream.Id, "Bekele"))))
            .Content.ReadFromJsonAsync<ApiResponse<UserResponse>>(JsonOptions))!.Data!;
        await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/users", adminToken,
            new CreateUserRequest("head1", "head1@dbptc.edu.et", "Pass12345!", "Dept Head", Role.DEPARTMENT_HEAD, dept.Id, null, "Dawit")));
        await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/users", adminToken,
            new CreateUserRequest("dean1", "dean1@dbptc.edu.et", "Pass12345!", "Dean", Role.DEAN, null, null, "Tadesse")));
        await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/users", adminToken,
            new CreateUserRequest("fin1", "fin1@dbptc.edu.et", "Pass12345!", "Finance Officer", Role.FINANCE_OFFICER, null, null, "Girma")));
        await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/users", adminToken,
            new CreateUserRequest("store1", "store1@dbptc.edu.et", "Pass12345!", "Store Officer", Role.STORE_OFFICER, null, null, "Hailu")));
        await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/users", adminToken,
            new CreateUserRequest("tech1", "tech1@dbptc.edu.et", "Pass12345!", "Technical Committee", Role.TECHNICAL_COMMITTEE, null, null, "Mulugeta")));

        var shopToken = (await LoginAsync(client, "shop1", "Pass12345!")).AccessToken;
        var headToken = (await LoginAsync(client, "head1", "Pass12345!")).AccessToken;
        var deanToken = (await LoginAsync(client, "dean1", "Pass12345!")).AccessToken;
        var finToken = (await LoginAsync(client, "fin1", "Pass12345!")).AccessToken;
        var storeToken = (await LoginAsync(client, "store1", "Pass12345!")).AccessToken;
        var techToken = (await LoginAsync(client, "tech1", "Pass12345!")).AccessToken;

        // 2. Store Officer creates Fixed Asset item, approves/activates shelf, registers & assigns asset to shop1
        var catEq = (await (await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/items/categories", storeToken,
            new ItemCategoryRequest("WLD", "Welding Equipment", ItemType.FIXED_ASSET, null))))
            .Content.ReadFromJsonAsync<ApiResponse<ItemCategoryResponse>>(JsonOptions))!.Data!;

        var welderItem = (await (await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/items", storeToken,
            new ItemRequest(catEq.Id, "WLD-200", "Arc Welder", null, "UNIT", ItemType.FIXED_ASSET, 1m, 30000m, null, 5, true))))
            .Content.ReadFromJsonAsync<ApiResponse<ItemResponse>>(JsonOptions))!.Data!;

        var shelf = (await (await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/shelves", storeToken,
            new ShelfRequest("SH-MECH", "Mechanical Shelf", "Main Store B", null, 50))))
            .Content.ReadFromJsonAsync<ApiResponse<ShelfResponse>>(JsonOptions))!.Data!;
        await client.SendAsync(AuthorizedJson(HttpMethod.Post, $"/api/shelves/{shelf.Id}/submit", storeToken));
        await client.SendAsync(AuthorizedJson(HttpMethod.Post, $"/api/shelves/{shelf.Id}/review", deanToken,
            new ShelfReviewRequest(ShelfReviewDecision.APPROVE, "Approved")));
        await client.SendAsync(AuthorizedJson(HttpMethod.Post, $"/api/shelves/{shelf.Id}/activate", storeToken));

        await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/receiving", storeToken,
            new CreateGoodsReceivingRequest("M19-WLD", null, "Industrial Supply", null, null, null, null,
                [new GoodsReceivingItemRequest(welderItem.Id, shelf.Id, 2m, 30000m, null, null, null)])));

        var asset = (await (await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/assets", storeToken,
            new RegisterAssetRequest("DBPTC-WLD-01", "SN-WLD-101", welderItem.Id, null, shelf.Id,
                new DateOnly(2026, 1, 1), 30000m, 1500m, 5, AssetCondition.NEW, null))))
            .Content.ReadFromJsonAsync<ApiResponse<AssetResponse>>(JsonOptions))!.Data!;

        await client.SendAsync(AuthorizedJson(HttpMethod.Post, $"/api/assets/{asset.Id}/assign", storeToken,
            new AssignAssetRequest(shopUser.Id, dept.Id, stream.Id, null, null, "Assigned to welding workshop")));

        // 3. Shop Assistant daily workshop issue/return & damage report + Shop User Card + Shop Report
        var wsReq = (await (await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/workshop/requests", shopToken,
            new CreateWorkshopRequest(WorkshopBorrowerType.STUDENT, "Kebede Ayele", "STU-44", welderItem.Id, asset.Id, 1m, null, false, "Welding practical"))))
            .Content.ReadFromJsonAsync<ApiResponse<WorkshopTransactionResponse>>(JsonOptions))!.Data!;
        Assert.Equal(WorkshopTransactionStatus.REQUESTED, wsReq.Status);

        var wsIssued = (await (await client.SendAsync(AuthorizedJson(HttpMethod.Post, $"/api/workshop/{wsReq.Id}/issue", shopToken,
            new WorkshopIssueRequest(1m, null, "Issued for morning session"))))
            .Content.ReadFromJsonAsync<ApiResponse<WorkshopTransactionResponse>>(JsonOptions))!.Data!;
        Assert.Equal(WorkshopTransactionStatus.ISSUED, wsIssued.Status);

        var wsCard = (await (await client.SendAsync(AuthorizedJson(HttpMethod.Get, "/api/workshop/user-card", shopToken)))
            .Content.ReadFromJsonAsync<ApiResponse<ShopUserCardResponse>>(JsonOptions))!.Data!;
        Assert.Single(wsCard.AssignedAssets);
        Assert.Single(wsCard.ActiveLoans);

        var wsDamaged = (await (await client.SendAsync(AuthorizedJson(HttpMethod.Post, $"/api/workshop/{wsReq.Id}/return", shopToken,
            new WorkshopReturnRequest(1m, true, "Power cord damaged during lab", null))))
            .Content.ReadFromJsonAsync<ApiResponse<WorkshopTransactionResponse>>(JsonOptions))!.Data!;
        Assert.Equal(WorkshopTransactionStatus.DAMAGED_OR_LOST, wsDamaged.Status);

        var wsReport = (await (await client.SendAsync(AuthorizedJson(HttpMethod.Get, "/api/workshop/report", shopToken)))
            .Content.ReadFromJsonAsync<ApiResponse<ShopReportResponse>>(JsonOptions))!.Data!;
        Assert.Equal(1, wsReport.DamagedOrLostCount);

        // 4. Finance Valuation & Procurement Docs + Dean Budget Authorization
        var valResp = await client.SendAsync(AuthorizedJson(HttpMethod.Post, $"/api/assets/{asset.Id}/valuations", finToken,
            new CreateAssetValuationRequest(new DateOnly(2026, 12, 14), "DEPRECIATED_REPLACEMENT", 24000m, "Annual valuation")));
        Assert.Equal(HttpStatusCode.Created, valResp.StatusCode);

        var pr = (await (await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/purchases", finToken,
            new CreatePurchaseRequisitionRequest(null, "Replacement welder procurement", true,
                [new PurchaseRequisitionItemRequest(welderItem.Id, 1m, 32000m, "220V Arc Welder")]))))
            .Content.ReadFromJsonAsync<ApiResponse<PurchaseRequisitionResponse>>(JsonOptions))!.Data!;

        var prDocs = (await (await client.SendAsync(AuthorizedJson(HttpMethod.Put, $"/api/purchases/{pr.Id}/procurement-docs", finToken,
            new UpdateProcurementDocsRequest("RFQ-2026-088", "3 proforma invoices attached"))))
            .Content.ReadFromJsonAsync<ApiResponse<PurchaseRequisitionResponse>>(JsonOptions))!.Data!;
        Assert.Equal("RFQ-2026-088", prDocs.ProcurementDocReference);

        var prBudget = (await (await client.SendAsync(AuthorizedJson(HttpMethod.Post, $"/api/purchases/{pr.Id}/authorize-budget", deanToken,
            new AuthorizeBudgetRequest("CAPITAL_BUDGET_2026", "Approved from capital equipment budget"))))
            .Content.ReadFromJsonAsync<ApiResponse<PurchaseRequisitionResponse>>(JsonOptions))!.Data!;
        Assert.Equal("CAPITAL_BUDGET_2026", prBudget.BudgetSource);

        // 5. Technical Inspection & Disposal Workflow + 50-word rejection check
        var newPurchaseInsp = await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/technical-inspections/new-purchase", techToken,
            new NewPurchaseInspectionRequest(pr.Id, null, welderItem.Id, null, true, true, TechnicalInspectionOutcome.ACCEPTED, "Meets all specs")));
        Assert.Equal(HttpStatusCode.Created, newPurchaseInsp.StatusCode);

        var dmgEval = (await (await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/technical-inspections/damaged-asset", techToken,
            new DamagedAssetEvaluationRequest(asset.Id, null, false, TechnicalInspectionOutcome.RECOMMEND_DISPOSAL, "Main winding burned beyond economical repair"))))
            .Content.ReadFromJsonAsync<ApiResponse<TechnicalInspectionResponse>>(JsonOptions))!.Data!;

        var disposal = (await (await client.SendAsync(AuthorizedJson(HttpMethod.Post, "/api/disposals", headToken,
            new CreateDisposalRequest(asset.Id, dmgEval.Id, DisposalAction.DISPOSAL, "Requested disposal due to failure"))))
            .Content.ReadFromJsonAsync<ApiResponse<DisposalRequestResponse>>(JsonOptions))!.Data!;
        Assert.Equal(DisposalStatus.REQUESTED, disposal.Status);

        var evaluatedDisposal = (await (await client.SendAsync(AuthorizedJson(HttpMethod.Post, $"/api/disposals/{disposal.Id}/evaluate", techToken,
            new EvaluateDisposalRequest(dmgEval.Id, DisposalAction.DISPOSAL, "Committee recommends disposal after coil failure"))))
            .Content.ReadFromJsonAsync<ApiResponse<DisposalRequestResponse>>(JsonOptions))!.Data!;
        Assert.Equal(DisposalStatus.EVALUATED, evaluatedDisposal.Status);

        // Short rejection (< 50 words) must fail with 422
        var shortReject = await client.SendAsync(AuthorizedJson(HttpMethod.Post, $"/api/disposals/{disposal.Id}/decision", deanToken,
            new DisposalDecisionRequest(false, "Too short")));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, shortReject.StatusCode);

        var approvedDisposal = (await (await client.SendAsync(AuthorizedJson(HttpMethod.Post, $"/api/disposals/{disposal.Id}/decision", deanToken,
            new DisposalDecisionRequest(true, "Approved for disposal"))))
            .Content.ReadFromJsonAsync<ApiResponse<DisposalRequestResponse>>(JsonOptions))!.Data!;
        Assert.Equal(DisposalStatus.DEAN_APPROVED, approvedDisposal.Status);

        // 6. Employee Clearance blocked while shop1 holds asset -> executed disposal clears custody -> reverify CLEARED!
        var blockedClr = (await (await client.SendAsync(AuthorizedJson(HttpMethod.Post, $"/api/clearances/employees/{shopUser.Id}", storeToken,
            new CreateEmployeeClearanceRequest("End of year clearance"))))
            .Content.ReadFromJsonAsync<ApiResponse<EmployeeClearanceResponse>>(JsonOptions))!.Data!;
        Assert.Equal(ClearanceStatus.BLOCKED, blockedClr.Status);
        Assert.Equal(1, blockedClr.UnreturnedAssetsCount);

        var executedDisposal = (await (await client.SendAsync(AuthorizedJson(HttpMethod.Post, $"/api/disposals/{disposal.Id}/execute", storeToken)))
            .Content.ReadFromJsonAsync<ApiResponse<DisposalRequestResponse>>(JsonOptions))!.Data!;
        Assert.Equal(DisposalStatus.EXECUTED, executedDisposal.Status);

        var clearedClr = (await (await client.SendAsync(AuthorizedJson(HttpMethod.Post, $"/api/clearances/{blockedClr.Id}/reverify", storeToken)))
            .Content.ReadFromJsonAsync<ApiResponse<EmployeeClearanceResponse>>(JsonOptions))!.Data!;
        Assert.Equal(ClearanceStatus.CLEARED, clearedClr.Status);
        Assert.Equal(0, clearedClr.UnreturnedAssetsCount);

        // 7. PDF Reports + Automatic Audit Logging + Disposal & Monthly Consumption Reports + Swagger coverage
        var dispReportResp = await client.SendAsync(AuthorizedJson(HttpMethod.Get, "/api/reports/disposals", deanToken));
        Assert.Equal(HttpStatusCode.OK, dispReportResp.StatusCode);

        var monthlyResp = await client.SendAsync(AuthorizedJson(HttpMethod.Get, "/api/reports/monthly-consumption?year=2026&month=12", deanToken));
        Assert.Equal(HttpStatusCode.OK, monthlyResp.StatusCode);

        var pdfInvResp = await client.SendAsync(AuthorizedJson(HttpMethod.Get, "/api/reports/pdf/store-inventory", storeToken));
        Assert.Equal(HttpStatusCode.OK, pdfInvResp.StatusCode);
        Assert.Equal("application/pdf", pdfInvResp.Content.Headers.ContentType?.MediaType);
        var pdfBytes = await pdfInvResp.Content.ReadAsByteArrayAsync();
        Assert.StartsWith("%PDF-", Encoding.ASCII.GetString(pdfBytes, 0, Math.Min(pdfBytes.Length, 8)));

        var pdfDispResp = await client.SendAsync(AuthorizedJson(HttpMethod.Get, "/api/reports/pdf/disposals", deanToken));
        Assert.Equal(HttpStatusCode.OK, pdfDispResp.StatusCode);

        // Verify PDF generation recorded audit log entries
        var auditResp = (await (await client.SendAsync(AuthorizedJson(HttpMethod.Get, "/api/admin/audit-logs?action=PDF_REPORT_GENERATED", adminToken)))
            .Content.ReadFromJsonAsync<ApiResponse<PageResponse<AuditLogResponse>>>(JsonOptions))!.Data!;
        Assert.True(auditResp.TotalElements >= 2);

        // Verify Swagger exposes the new routes
        var swaggerJson = await (await client.GetAsync("/swagger/v1/swagger.json")).Content.ReadAsStringAsync();
        Assert.Contains("/api/workshop/requests", swaggerJson);
        Assert.Contains("/api/clearances/employees/{employeeId}", swaggerJson);
        Assert.Contains("/api/technical-inspections/new-purchase", swaggerJson);
        Assert.Contains("/api/disposals", swaggerJson);
        Assert.Contains("/api/reports/pdf/disposals", swaggerJson);
    }
}
