using System.Security.Claims;
using DbptcSpms.Api.Configuration;
using DbptcSpms.Api.Data;
using DbptcSpms.Api.Domain.Entities;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Exceptions;
using DbptcSpms.Api.Security;
using DbptcSpms.Api.Services.Admin;
using DbptcSpms.Api.Services.Store;
using DbptcSpms.Api.Services.System;
using DbptcSpms.Api.Services.Workflow;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Xunit;

namespace DbptcSpms.Tests;

public class RequisitionAndPurchaseWorkflowTests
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
    public async Task EndToEndConsolidatedRequisitionThroughModel22Fulfillment()
    {
        await using var db = CreateDbContext();

        var dept = new Department { Code = "ICT", Name = "ICT Department", StaffCount = 20, Active = true };
        db.Departments.Add(dept);
        await db.SaveChangesAsync();

        var streamA = new AcademicStream { DepartmentId = dept.Id, Code = "HW", Name = "Hardware", Active = true };
        var streamB = new AcademicStream { DepartmentId = dept.Id, Code = "SW", Name = "Software", Active = true };
        db.Streams.AddRange(streamA, streamB);
        await db.SaveChangesAsync();

        var trainerA = new User
        {
            Username = "stream_a", Email = "a@dbptc.edu.et", PasswordHash = "h",
            FullName = "Trainer A", Role = Role.STREAM, DepartmentId = dept.Id, StreamId = streamA.Id, Active = true
        };
        var trainerB = new User
        {
            Username = "stream_b", Email = "b@dbptc.edu.et", PasswordHash = "h",
            FullName = "Trainer B", Role = Role.STREAM, DepartmentId = dept.Id, StreamId = streamB.Id, Active = true
        };
        var deptHead = new User
        {
            Username = "head_ict", Email = "head@dbptc.edu.et", PasswordHash = "h",
            FullName = "ICT Head", Role = Role.DEPARTMENT_HEAD, DepartmentId = dept.Id, Active = true
        };
        var dean = new User
        {
            Username = "dean", Email = "dean@dbptc.edu.et", PasswordHash = "h",
            FullName = "College Dean", Role = Role.DEAN, Active = true
        };
        var finance = new User
        {
            Username = "finance", Email = "finance@dbptc.edu.et", PasswordHash = "h",
            FullName = "Finance Officer", Role = Role.FINANCE_OFFICER, Active = true
        };
        var store = new User
        {
            Username = "store", Email = "store@dbptc.edu.et", PasswordHash = "h",
            FullName = "Store Officer", Role = Role.STORE_OFFICER, Active = true
        };
        db.Users.AddRange(trainerA, trainerB, deptHead, dean, finance, store);
        await db.SaveChangesAsync();

        var shelf = new Shelf
        {
            ShelfCode = "SH-MAIN",
            Name = "Main Shelf",
            Location = "Store 1",
            Status = ShelfStatus.ACTIVE,
            CreatedById = store.Id,
            ReviewedById = dean.Id,
            ReviewedAt = DateTimeOffset.UtcNow,
            ActivatedAt = DateTimeOffset.UtcNow
        };
        var cat = new ItemCategory { Code = "STAT", Name = "Stationery", ItemType = ItemType.CONSUMABLE };
        db.Shelves.Add(shelf);
        db.ItemCategories.Add(cat);
        await db.SaveChangesAsync();

        var paper = new Item
        {
            CategoryId = cat.Id,
            ItemCode = "PPR-A4",
            Name = "A4 Paper",
            UnitOfMeasure = "REAM",
            ItemType = ItemType.CONSUMABLE,
            ReorderLevel = 5m,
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
        var requisitionService = new RequisitionService(db, currentUser, audit, notifications);
        var approvalService = new ApprovalWorkflowService(
            db, requisitionService, currentUser, audit, notifications, securityPolicy, policy);
        var inventoryService = new InventoryService(db);

        await receivingService.PostModel19Async(new CreateGoodsReceivingRequest(
            "M19-500", null, "Stationery Supplier", null, null, null, null,
            [new GoodsReceivingItemRequest(paper.Id, shelf.Id, 15m, 250m, null, null, null)]));

        accessor.CurrentUser = trainerA;
        var reqA = await requisitionService.CreateAsync(new CreateRequisitionRequest(
            RequisitionType.MATERIAL, "Hardware exams", null, true,
            [new RequisitionItemRequest(paper.Id, 5m, null)]));

        accessor.CurrentUser = trainerB;
        var reqB = await requisitionService.CreateAsync(new CreateRequisitionRequest(
            RequisitionType.MATERIAL, "Software lab manuals", null, true,
            [new RequisitionItemRequest(paper.Id, 7m, null)]));

        accessor.CurrentUser = deptHead;
        var consolidated = await requisitionService.ConsolidateAsync(new ConsolidateRequisitionsRequest(
            [reqA.Id, reqB.Id],
            "ICT Department Consolidated Stationery Request",
            null,
            [new RequisitionItemQuantityAdjustment(paper.Id, 10m, "Adjusted to 10 reams")],
            "Consolidated for Q1"));

        Assert.True(consolidated.IsConsolidated);
        Assert.Equal(RequisitionStatus.DEPT_HEAD_REVIEWED, consolidated.Status);
        Assert.Equal(10m, consolidated.Items[0].ApprovedQuantity);

        accessor.CurrentUser = finance;
        await Assert.ThrowsAsync<UnauthorizedActionException>(() =>
            approvalService.DeanDecisionAsync(consolidated.Id, new DeanRequisitionDecisionRequest(DeanDecision.APPROVE, null, null)));

        accessor.CurrentUser = dean;
        var deanApproved = await approvalService.DeanDecisionAsync(
            consolidated.Id,
            new DeanRequisitionDecisionRequest(DeanDecision.APPROVE, null, "Approved for ICT"));
        Assert.Equal(RequisitionStatus.DEAN_APPROVED, deanApproved.Status);

        accessor.CurrentUser = store;
        var checkedReq = await approvalService.CheckAvailabilityAsync(consolidated.Id, null);
        Assert.Equal(AvailabilityStatus.AVAILABLE, checkedReq.Items[0].AvailabilityStatus);

        accessor.CurrentUser = finance;
        var verified = await approvalService.FinanceVerifyAsync(consolidated.Id, null);
        Assert.Equal(RequisitionStatus.FINANCE_VERIFIED, verified.Status);

        var authorized = await approvalService.FinanceAuthorizeIssuanceAsync(consolidated.Id, null);
        Assert.Equal(RequisitionStatus.ISSUANCE_AUTHORIZED, authorized.Status);

        accessor.CurrentUser = store;
        var m22 = await issuingService.PostModel22Async(new CreateGoodsIssuingRequest(
            "M22-500",
            consolidated.Id,
            deptHead.Id,
            DateOnly.FromDateTime(DateTime.UtcNow),
            "Full consolidated issuance",
            [new GoodsIssuingItemRequest(authorized.Items[0].Id, shelf.Id, 10m, null)]));

        Assert.False(m22.IsPartial);
        Assert.Equal(5m, await inventoryService.GetTotalAvailableQuantityAsync(paper.Id));

        var history = await approvalService.GetApprovalHistoryAsync(consolidated.Id);
        Assert.Equal(5, history.Count);
    }

    [Fact]
    public async Task UnavailableStockTriggersPurchaseRequisitionAndReceivingCompletesIt()
    {
        await using var db = CreateDbContext();

        var dept = new Department { Code = "ELC", Name = "Electrical", StaffCount = 10, Active = true };
        db.Departments.Add(dept);
        await db.SaveChangesAsync();

        var stream = new AcademicStream { DepartmentId = dept.Id, Code = "ELC-1", Name = "Power", Active = true };
        db.Streams.Add(stream);
        await db.SaveChangesAsync();

        var trainer = new User
        {
            Username = "elc_trainer", Email = "elc@dbptc.edu.et", PasswordHash = "h",
            FullName = "ELC Trainer", Role = Role.STREAM, DepartmentId = dept.Id, StreamId = stream.Id, Active = true
        };
        var deptHead = new User
        {
            Username = "elc_head", Email = "elchead@dbptc.edu.et", PasswordHash = "h",
            FullName = "ELC Head", Role = Role.DEPARTMENT_HEAD, DepartmentId = dept.Id, Active = true
        };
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
        db.Users.AddRange(trainer, deptHead, dean, finance, store);
        await db.SaveChangesAsync();

        var shelf = new Shelf
        {
            ShelfCode = "SH-EQ",
            Name = "Equipment Shelf",
            Location = "Store B",
            Status = ShelfStatus.ACTIVE,
            CreatedById = store.Id,
            ReviewedById = dean.Id,
            ReviewedAt = DateTimeOffset.UtcNow,
            ActivatedAt = DateTimeOffset.UtcNow
        };
        var eqCat = new ItemCategory { Code = "IT-EQ", Name = "IT Equipment", ItemType = ItemType.FIXED_ASSET };
        db.Shelves.Add(shelf);
        db.ItemCategories.Add(eqCat);
        await db.SaveChangesAsync();

        var laptop = new Item
        {
            CategoryId = eqCat.Id,
            ItemCode = "LPT-01",
            Name = "Training Laptop",
            UnitOfMeasure = "UNIT",
            ItemType = ItemType.FIXED_ASSET,
            ReorderLevel = 2m,
            Active = true
        };
        db.Items.Add(laptop);
        await db.SaveChangesAsync();

        var accessor = new MutableUserAccessor(trainer);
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
        var requisitionService = new RequisitionService(db, currentUser, audit, notifications);
        var approvalService = new ApprovalWorkflowService(
            db, requisitionService, currentUser, audit, notifications, securityPolicy, policy);
        var purchaseService = new PurchaseRequisitionService(
            db, currentUser, audit, notifications, securityPolicy, policy);

        var req = await requisitionService.CreateAsync(new CreateRequisitionRequest(
            RequisitionType.EQUIPMENT, "Lab upgrade", null, true,
            [new RequisitionItemRequest(laptop.Id, 3m, null)]));

        accessor.CurrentUser = deptHead;
        await approvalService.DepartmentReviewAsync(
            req.Id, new DepartmentReviewRequest(DepartmentReviewAction.FORWARD, null, "Needed for lab"));

        accessor.CurrentUser = dean;
        await approvalService.DeanDecisionAsync(
            req.Id, new DeanRequisitionDecisionRequest(DeanDecision.APPROVE, null, "Approved"));

        accessor.CurrentUser = store;
        var checkedReq = await approvalService.CheckAvailabilityAsync(req.Id, null);
        Assert.Equal(AvailabilityStatus.UNAVAILABLE, checkedReq.Items[0].AvailabilityStatus);

        accessor.CurrentUser = finance;
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            approvalService.FinanceAuthorizeIssuanceAsync(req.Id, null));

        var pr = await purchaseService.CreateAsync(new CreatePurchaseRequisitionRequest(
            req.Id,
            "Out of stock for lab laptops",
            true,
            [new PurchaseRequisitionItemRequest(laptop.Id, 3m, 45000m, "Core i7, 16GB RAM")]));
        Assert.Equal(PurchaseRequisitionStatus.SUBMITTED, pr.Status);
        Assert.Equal(135000m, pr.EstimatedTotal);

        accessor.CurrentUser = dean;
        var prApproved = await purchaseService.DecideAsync(
            pr.Id, new PurchaseRequisitionDecisionRequest(DeanDecision.APPROVE, "Proceed to procurement"));
        Assert.Equal(PurchaseRequisitionStatus.DEAN_APPROVED, prApproved.Status);

        accessor.CurrentUser = finance;
        var prOrdered = await purchaseService.MarkOrderedAsync(pr.Id);
        Assert.Equal(PurchaseRequisitionStatus.ORDERED, prOrdered.Status);

        accessor.CurrentUser = store;
        await receivingService.PostModel19Async(new CreateGoodsReceivingRequest(
            "M19-LPT", pr.Id, "Tech Vendor PLC", "INV-900", null, null, null,
            [new GoodsReceivingItemRequest(laptop.Id, shelf.Id, 3m, 45000m, null, null, null)]));

        var completedPr = await purchaseService.GetByIdAsync(pr.Id);
        Assert.Equal(PurchaseRequisitionStatus.COMPLETED, completedPr.Status);
        Assert.Equal(3m, completedPr.Items[0].ReceivedQuantity);
    }
}
