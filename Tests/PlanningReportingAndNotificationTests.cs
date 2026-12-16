using System.Security.Claims;
using DbptcSpms.Api.Configuration;
using DbptcSpms.Api.Data;
using DbptcSpms.Api.Domain.Entities;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Exceptions;
using DbptcSpms.Api.Security;
using DbptcSpms.Api.Services.Admin;
using DbptcSpms.Api.Services.Planning;
using DbptcSpms.Api.Services.Reporting;
using DbptcSpms.Api.Services.Store;
using DbptcSpms.Api.Services.System;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Xunit;

namespace DbptcSpms.Tests;

public class PlanningReportingAndNotificationTests
{
    private sealed class MutableUserAccessor(User initialUser) : IHttpContextAccessor
    {
        public User CurrentUser { get; set; } = initialUser;

        public HttpContext? HttpContext
        {
            get
            {
                var claims = new List<Claim>
                {
                    new(ClaimTypes.NameIdentifier, CurrentUser.Id.ToString()),
                    new(ClaimTypes.Name, CurrentUser.Username),
                    new(ClaimTypes.Role, CurrentUser.Role.ToString())
                };
                if (CurrentUser.DepartmentId.HasValue)
                {
                    claims.Add(new Claim("department_id", CurrentUser.DepartmentId.Value.ToString()));
                }
                return new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"))
                };
            }
            set { }
        }
    }

    private static AppDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    [Fact]
    public async Task MonthlyConsumablePlanning_Notifications_AuditLogs_And_ReportsWorkEndToEnd()
    {
        await using var db = CreateDbContext();

        var dept = new Department { Code = "CS", Name = "Computer Science", StaffCount = 15, Active = true };
        db.Departments.Add(dept);
        await db.SaveChangesAsync();

        var dean = new User
        {
            Username = "dean", Email = "dean@dbptc.edu.et", PasswordHash = "h",
            FullName = "Dean", Role = Role.DEAN, Active = true
        };
        var finance = new User
        {
            Username = "finance", Email = "fin@dbptc.edu.et", PasswordHash = "h",
            FullName = "Finance", Role = Role.FINANCE_OFFICER, Active = true
        };
        var store = new User
        {
            Username = "store", Email = "st@dbptc.edu.et", PasswordHash = "h",
            FullName = "Store", Role = Role.STORE_OFFICER, Active = true
        };
        var head = new User
        {
            Username = "head_cs", Email = "hd@dbptc.edu.et", PasswordHash = "h",
            FullName = "CS Head", Role = Role.DEPARTMENT_HEAD, DepartmentId = dept.Id, Active = true
        };
        db.Users.AddRange(dean, finance, store, head);

        var shelf = new Shelf
        {
            ShelfCode = "SH-C1",
            Name = "Consumable Shelf",
            Location = "Store A",
            Status = ShelfStatus.ACTIVE,
            CreatedById = store.Id,
            ReviewedById = dean.Id,
            ReviewedAt = DateTimeOffset.UtcNow,
            ActivatedAt = DateTimeOffset.UtcNow
        };
        var cat = new ItemCategory { Code = "OFF", Name = "Office Supplies", ItemType = ItemType.CONSUMABLE };
        db.Shelves.Add(shelf);
        db.ItemCategories.Add(cat);
        await db.SaveChangesAsync();

        var paper = new Item
        {
            CategoryId = cat.Id,
            ItemCode = "PPR-01",
            Name = "A4 Paper",
            UnitOfMeasure = "REAM",
            ItemType = ItemType.CONSUMABLE,
            ReorderLevel = 10m,
            Active = true
        };
        db.Items.Add(paper);
        await db.SaveChangesAsync();

        var accessor = new MutableUserAccessor(store);
        var currentUser = new CurrentUserService(accessor, db);
        var audit = new AuditLogService(db, accessor);
        var notifications = new NotificationService(db, currentUser);
        var securityPolicy = new SecurityPolicyService(db, currentUser, audit);
        var policy = Options.Create(new PolicyOptions());
        var catalogService = new ItemCatalogService(db, currentUser, audit);
        var shelfService = new ShelfService(db, currentUser, audit, notifications, securityPolicy, policy);
        var ledgerService = new StockLedgerService(db);
        var receivingService = new GoodsReceivingService(
            db, catalogService, shelfService, ledgerService, currentUser, audit, notifications);
        var issuingService = new GoodsIssuingService(
            db, shelfService, ledgerService, currentUser, audit, notifications);
        var planningService = new ConsumablePlanningService(db, currentUser, audit, notifications);
        var reportService = new ReportService(db, currentUser);

        await receivingService.PostModel19Async(new CreateGoodsReceivingRequest(
            "M19-PLN", null, "Paper Co", null, null, null, null,
            [new GoodsReceivingItemRequest(paper.Id, shelf.Id, 50m, 200m, null, null, null)]));

        accessor.CurrentUser = dean;
        var std = await planningService.ConfigureStandardAsync(new AllocationStandardRequest(
            paper.Id, 2m, new DateOnly(2026, 1, 1), null, true));
        Assert.Equal(2m, std.QuantityPerStaff);

        var plan = await planningService.CalculatePlanAsync(new CalculateMonthlyPlanRequest(2026, 12, dept.Id));
        Assert.Equal(15, plan.StaffCountSnapshot);
        Assert.Equal(30m, plan.Items[0].CalculatedQuantity);

        accessor.CurrentUser = finance;
        var authorized = await planningService.AuthorizePlanAsync(plan.Id, null);
        Assert.Equal(MonthlyPlanStatus.FINANCE_AUTHORIZED, authorized.Status);

        var ordered = await planningService.GenerateDistributionOrderAsync(plan.Id);
        Assert.Equal(MonthlyPlanStatus.DISTRIBUTION_ORDERED, ordered.Status);
        var linkedReqId = ordered.Items[0].LinkedRequisitionId!.Value;
        var reqItem = await db.RequisitionItems.FirstAsync(ri => ri.RequisitionId == linkedReqId);

        accessor.CurrentUser = store;
        await issuingService.PostModel22Async(new CreateGoodsIssuingRequest(
            "M22-PLN", linkedReqId, head.Id, DateOnly.FromDateTime(DateTime.UtcNow), "Monthly distribution",
            [new GoodsIssuingItemRequest(reqItem.Id, shelf.Id, 30m, null)]));

        var fulfilled = await planningService.SyncFulfillmentAsync(plan.Id);
        Assert.Equal(MonthlyPlanStatus.FULFILLED, fulfilled.Status);
        Assert.Equal(30m, fulfilled.Items[0].IssuedQuantity);

        var unreadBefore = await notifications.GetUnreadCountAsync();
        Assert.True(unreadBefore.UnreadCount >= 2);
        var myNotifs = await notifications.GetMyNotificationsAsync(true, 0, 10);
        await notifications.MarkReadAsync(myNotifs.Content[0].Id);

        accessor.CurrentUser = head;
        await Assert.ThrowsAsync<UnauthorizedActionException>(() =>
            notifications.MarkReadAsync(myNotifs.Content[0].Id));

        var deptReport = await reportService.GetDepartmentPropertyReportAsync(null);
        Assert.Equal(dept.Id, deptReport.DepartmentId);
        Assert.Equal(1, deptReport.FulfilledRequisitions);

        accessor.CurrentUser = dean;
        var invReport = await reportService.GetStoreInventoryReportAsync(false);
        Assert.Equal(1, invReport.TotalDistinctItems);
        Assert.Equal(4000m, invReport.TotalInventoryValuation);

        var finReport = await reportService.GetFinancialReportAsync(null, null, 2026);
        Assert.Equal(10000m, finReport.TotalReceivedValue);

        var dashboard = await reportService.GetDashboardAsync();
        Assert.Equal(1, dashboard.ActiveShelvesCount);

        var auditLogs = await audit.SearchAsync(null, "MONTHLY_PLAN", null, null, null, null, 0, 20);
        Assert.Equal(3, auditLogs.TotalElements);
    }
}
