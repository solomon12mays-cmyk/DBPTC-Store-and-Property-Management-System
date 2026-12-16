using System.Security.Claims;
using DbptcSpms.Api.Configuration;
using DbptcSpms.Api.Data;
using DbptcSpms.Api.Domain.Entities;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.DTOs;
using DbptcSpms.Api.Exceptions;
using DbptcSpms.Api.Security;
using DbptcSpms.Api.Services.Admin;
using DbptcSpms.Api.Services.AssetMgmt;
using DbptcSpms.Api.Services.Store;
using DbptcSpms.Api.Services.System;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Xunit;

namespace DbptcSpms.Tests;

public class AssetLifecycleAndStockTakingTests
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
    public async Task AssetLifecycle_Assign_Transfer_Report_Maintain_Return_Inspect_Compensate_Depreciate()
    {
        await using var db = CreateDbContext();

        var deptIct = new Department { Code = "ICT", Name = "ICT", StaffCount = 10, Active = true };
        var deptAuto = new Department { Code = "AUTO", Name = "Automotive", StaffCount = 8, Active = true };
        db.Departments.AddRange(deptIct, deptAuto);
        await db.SaveChangesAsync();

        var streamIct = new AcademicStream { DepartmentId = deptIct.Id, Code = "ICT-S1", Name = "Networking", Active = true };
        db.Streams.Add(streamIct);
        await db.SaveChangesAsync();

        var store = new User
        {
            Username = "store", Email = "st@dbptc.edu.et", PasswordHash = "h",
            FullName = "Store Officer", Role = Role.STORE_OFFICER, Active = true
        };
        var dean = new User
        {
            Username = "dean", Email = "dn@dbptc.edu.et", PasswordHash = "h",
            FullName = "Dean", Role = Role.DEAN, Active = true
        };
        var finance = new User
        {
            Username = "finance", Email = "fin@dbptc.edu.et", PasswordHash = "h",
            FullName = "Finance", Role = Role.FINANCE_OFFICER, Active = true
        };
        var trainer1 = new User
        {
            Username = "tr1", Email = "tr1@dbptc.edu.et", PasswordHash = "h",
            FullName = "Trainer 1", Role = Role.STREAM, DepartmentId = deptIct.Id, StreamId = streamIct.Id, Active = true
        };
        var headAuto = new User
        {
            Username = "hd_auto", Email = "hd@dbptc.edu.et", PasswordHash = "h",
            FullName = "Auto Head", Role = Role.DEPARTMENT_HEAD, DepartmentId = deptAuto.Id, Active = true
        };
        db.Users.AddRange(store, dean, finance, trainer1, headAuto);

        var shelf = new Shelf
        {
            ShelfCode = "SH-FA",
            Name = "Fixed Asset Shelf",
            Location = "Store B",
            Status = ShelfStatus.ACTIVE,
            CreatedById = store.Id,
            ReviewedById = dean.Id,
            ReviewedAt = DateTimeOffset.UtcNow,
            ActivatedAt = DateTimeOffset.UtcNow
        };
        var catEq = new ItemCategory { Code = "EQ", Name = "Equipment", ItemType = ItemType.FIXED_ASSET };
        db.Shelves.Add(shelf);
        db.ItemCategories.Add(catEq);
        await db.SaveChangesAsync();

        var projector = new Item
        {
            CategoryId = catEq.Id,
            ItemCode = "PRJ-01",
            Name = "LCD Projector",
            UnitOfMeasure = "UNIT",
            ItemType = ItemType.FIXED_ASSET,
            UsefulLifeYears = 5,
            Active = true
        };
        db.Items.Add(projector);
        await db.SaveChangesAsync();

        var accessor = new MutableUserAccessor(store);
        var currentUser = new CurrentUserService(accessor, db);
        var audit = new AuditLogService(db, accessor);
        var notifications = new NotificationService(db, currentUser);
        var policy = Options.Create(new PolicyOptions());
        var assetService = new AssetService(db, currentUser, audit, notifications, policy);
        var maintenanceService = new MaintenanceService(db, assetService, currentUser, audit);
        var assetFinanceService = new AssetFinanceService(db, assetService, currentUser, audit, notifications, policy);

        var asset = await assetService.RegisterAsync(new RegisterAssetRequest(
            "DBPTC-PRJ-001", "SN-999", projector.Id, null, shelf.Id,
            new DateOnly(2026, 1, 1), 50000m, 5000m, 5, AssetCondition.NEW, null));
        Assert.Equal(AssetStatus.IN_STORE, asset.Status);

        var assigned = await assetService.AssignAsync(asset.Id, new AssignAssetRequest(
            trainer1.Id, deptIct.Id, streamIct.Id, null, null, "Lab 1 use"));
        Assert.Equal(AssetStatus.ASSIGNED, assigned.Status);

        accessor.CurrentUser = trainer1;
        var report = await assetService.ReportConditionAsync(asset.Id, new ReportConditionRequest(
            AssetCondition.DAMAGED, "Lamp flickering", "evidence/lamp.jpg"));
        Assert.Equal(ConditionReportStatus.OPEN, report.Status);

        accessor.CurrentUser = store;
        var maint = await maintenanceService.CreateAsync(new CreateMaintenanceRequest(
            asset.Id, report.Id, MaintenanceType.CORRECTIVE, "Replace projector lamp", "Tech Fix", 2500m, null, true));
        Assert.Equal(MaintenanceStatus.IN_PROGRESS, maint.Status);

        var completedMaint = await maintenanceService.CompleteAsync(
            maint.Id, new CompleteMaintenanceRequest(2400m, null, AssetCondition.GOOD));
        Assert.Equal(MaintenanceStatus.COMPLETED, completedMaint.Status);

        var transfer = await assetService.TransferAsync(asset.Id, new TransferAssetRequest(
            headAuto.Id, deptAuto.Id, null, null, AssetCondition.GOOD, "Reassigned to Automotive"));
        Assert.Equal(headAuto.Username, transfer.ToUsername);

        var ret = await assetService.ReturnAssetAsync(asset.Id, new ReturnAssetRequest(null, shelf.Id, "End of semester"));
        Assert.Equal(InspectionStatus.PENDING_INSPECTION, ret.InspectionStatus);

        var inspected = await assetService.InspectReturnAsync(
            ret.Id, new InspectAssetReturnRequest(AssetCondition.DAMAGED, "Cracked casing", true, shelf.Id));
        Assert.Equal(InspectionStatus.INSPECTED, inspected.InspectionStatus);
        Assert.True(inspected.CompensationRequired);

        var comp = await assetFinanceService.AssessCompensationAsync(new AssessCompensationRequest(
            asset.Id, ret.Id, headAuto.Id, CompensationReason.DAMAGE, 4000m, "Casing replacement"));
        accessor.CurrentUser = finance;
        var partialPay = await assetFinanceService.RecordPaymentAsync(comp.Id, new CompensationPaymentRequest(1500m, "Installment 1"));
        Assert.Equal(CompensationStatus.PARTIALLY_PAID, partialPay.Status);
        var settled = await assetFinanceService.RecordPaymentAsync(comp.Id, new CompensationPaymentRequest(2500m, "Final installment"));
        Assert.Equal(CompensationStatus.SETTLED, settled.Status);

        var dep = await assetFinanceService.CalculateDepreciationAsync(new CalculateDepreciationRequest(
            asset.Id, 2026, new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31), DepreciationMethod.STRAIGHT_LINE));
        Assert.Equal(9000m, dep.DepreciationAmount);
        Assert.Equal(41000m, dep.ClosingBookValue);

        await Assert.ThrowsAsync<ConflictException>(() =>
            assetFinanceService.CalculateDepreciationAsync(new CalculateDepreciationRequest(
                asset.Id, 2026, new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31), DepreciationMethod.STRAIGHT_LINE)));
    }

    [Fact]
    public async Task StockTaking_DetectsVarianceAndDeanApprovalAdjustsStockAndLedgers()
    {
        await using var db = CreateDbContext();

        var store = new User
        {
            Username = "store", Email = "st@dbptc.edu.et", PasswordHash = "h",
            FullName = "Store Officer", Role = Role.STORE_OFFICER, Active = true
        };
        var dean = new User
        {
            Username = "dean", Email = "dn@dbptc.edu.et", PasswordHash = "h",
            FullName = "Dean", Role = Role.DEAN, Active = true
        };
        db.Users.AddRange(store, dean);

        var shelf = new Shelf
        {
            ShelfCode = "SH-ST1",
            Name = "Stock Shelf",
            Location = "Main Store",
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

        var marker = new Item
        {
            CategoryId = cat.Id,
            ItemCode = "MRK-01",
            Name = "Whiteboard Marker",
            UnitOfMeasure = "BOX",
            ItemType = ItemType.CONSUMABLE,
            StandardUnitCost = 120m,
            Active = true
        };
        db.Items.Add(marker);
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
        var stockTakingService = new StockTakingService(db, ledgerService, currentUser, audit, notifications);
        var inventoryService = new InventoryService(db);

        await receivingService.PostModel19Async(new CreateGoodsReceivingRequest(
            "M19-ST1", null, "Supplier", null, null, null, null,
            [new GoodsReceivingItemRequest(marker.Id, shelf.Id, 10m, 120m, null, null, null)]));

        var session = await stockTakingService.CreateSessionAsync(
            new CreateStockTakingSessionRequest(2026, null, "Annual stock count"));
        var counted = await stockTakingService.RecordCountsAsync(session.Id, new RecordStockTakingCountsRequest(
            [new StockTakingCountLineRequest(marker.Id, shelf.Id, 8m, "2 damaged boxes removed")]));
        Assert.Equal(-2m, counted.Items[0].Variance);

        await stockTakingService.CompleteSessionAsync(session.Id);

        accessor.CurrentUser = dean;
        var approved = await stockTakingService.ApproveSessionAsync(
            session.Id, new ApproveStockTakingRequest(true, "Approved adjustment"));
        Assert.Equal(StockTakingStatus.APPROVED, approved.Status);
        Assert.Equal(8m, await inventoryService.GetTotalAvailableQuantityAsync(marker.Id));

        var binCards = await inventoryService.GetBinCardsAsync(marker.Id, shelf.Id, 0, 10);
        Assert.Equal(2, binCards.TotalElements);
        Assert.Equal(LedgerReferenceType.STOCK_TAKING_ADJUSTMENT, binCards.Content[0].ReferenceType);
    }
}
