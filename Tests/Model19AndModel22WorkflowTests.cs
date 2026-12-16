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
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Xunit;

namespace DbptcSpms.Tests;

public class Model19AndModel22WorkflowTests
{
    private sealed class FixedUserAccessor(User user) : IHttpContextAccessor
    {
        public HttpContext? HttpContext
        {
            get => new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                    [
                        new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                        new Claim(ClaimTypes.Name, user.Username),
                        new Claim(ClaimTypes.Role, user.Role.ToString())
                    ],
                    "Test"))
            };
            set { }
        }
    }

    private static AppDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    [Fact]
    public async Task Model19ReceivingAndPartialThenFullModel22IssuingUpdateStockAndCards()
    {
        await using var db = CreateDbContext();

        var dept = new Department { Code = "AUTO", Name = "Automotive", StaffCount = 12, Active = true };
        db.Departments.Add(dept);
        await db.SaveChangesAsync();

        var stream = new AcademicStream { DepartmentId = dept.Id, Code = "AUTO-1", Name = "Engine", Active = true };
        db.Streams.Add(stream);
        await db.SaveChangesAsync();

        var storeOfficer = new User
        {
            Username = "store", Email = "store@dbptc.edu.et", PasswordHash = "h",
            FullName = "Store Officer", Role = Role.STORE_OFFICER, Active = true
        };
        var dean = new User
        {
            Username = "dean", Email = "dean@dbptc.edu.et", PasswordHash = "h",
            FullName = "Dean", Role = Role.DEAN, Active = true
        };
        var finance = new User
        {
            Username = "finance", Email = "finance@dbptc.edu.et", PasswordHash = "h",
            FullName = "Finance Officer", Role = Role.FINANCE_OFFICER, Active = true
        };
        var requester = new User
        {
            Username = "trainer", Email = "trainer@dbptc.edu.et", PasswordHash = "h",
            FullName = "Stream Trainer", Role = Role.STREAM, DepartmentId = dept.Id, StreamId = stream.Id, Active = true
        };
        db.Users.AddRange(storeOfficer, dean, finance, requester);
        await db.SaveChangesAsync();

        var activeShelf = new Shelf
        {
            ShelfCode = "SH-01",
            Name = "Active Shelf",
            Location = "Main Store",
            Status = ShelfStatus.ACTIVE,
            CreatedById = storeOfficer.Id,
            ReviewedById = dean.Id,
            ReviewedAt = DateTimeOffset.UtcNow,
            ActivatedAt = DateTimeOffset.UtcNow
        };
        var draftShelf = new Shelf
        {
            ShelfCode = "SH-DRAFT",
            Name = "Draft Shelf",
            Location = "Annex",
            Status = ShelfStatus.DRAFT,
            CreatedById = storeOfficer.Id
        };
        db.Shelves.AddRange(activeShelf, draftShelf);

        var category = new ItemCategory { Code = "CONS", Name = "Consumables", ItemType = ItemType.CONSUMABLE };
        db.ItemCategories.Add(category);
        await db.SaveChangesAsync();

        var item = new Item
        {
            CategoryId = category.Id,
            ItemCode = "PAPER-A4",
            Name = "A4 Paper",
            UnitOfMeasure = "REAM",
            ItemType = ItemType.CONSUMABLE,
            ReorderLevel = 5m,
            Active = true
        };
        db.Items.Add(item);
        await db.SaveChangesAsync();

        var accessor = new FixedUserAccessor(storeOfficer);
        var currentUser = new CurrentUserService(accessor, db);
        var audit = new AuditLogService(db, accessor);
        var notifications = new NotificationService(db, currentUser);
        var securityPolicy = new SecurityPolicyService(db, currentUser, audit);
        var catalogService = new ItemCatalogService(db, currentUser, audit);
        var shelfService = new ShelfService(db, currentUser, audit, notifications, securityPolicy, Options.Create(new PolicyOptions()));
        var ledgerService = new StockLedgerService(db);
        var receivingService = new GoodsReceivingService(
            db, catalogService, shelfService, ledgerService, currentUser, audit, notifications);
        var issuingService = new GoodsIssuingService(
            db, shelfService, ledgerService, currentUser, audit, notifications);
        var inventoryService = new InventoryService(db);

        await Assert.ThrowsAsync<BusinessRuleException>(() => receivingService.PostModel19Async(
            new CreateGoodsReceivingRequest(
                "M19-FAIL", null, "Ethio Stationery", "INV-1", null, null, null,
                [new GoodsReceivingItemRequest(item.Id, draftShelf.Id, 10m, 300m, null, null, null)])));

        var m19First = await receivingService.PostModel19Async(
            new CreateGoodsReceivingRequest(
                "M19-001", null, "Ethio Stationery", "INV-100", "DN-1", DateOnly.FromDateTime(DateTime.UtcNow), null,
                [new GoodsReceivingItemRequest(item.Id, activeShelf.Id, 10m, 300m, "B1", null, null)]));
        Assert.Equal(3000m, m19First.TotalAmount);

        var m19Second = await receivingService.PostModel19Async(
            new CreateGoodsReceivingRequest(
                "M19-002", null, "Ethio Stationery", "INV-101", "DN-2", DateOnly.FromDateTime(DateTime.UtcNow), null,
                [new GoodsReceivingItemRequest(item.Id, activeShelf.Id, 10m, 360m, "B2", null, null)]));
        Assert.Equal(3600m, m19Second.TotalAmount);

        await Assert.ThrowsAsync<ConflictException>(() => receivingService.PostModel19Async(
            new CreateGoodsReceivingRequest(
                "M19-001", null, "Ethio Stationery", null, null, null, null,
                [new GoodsReceivingItemRequest(item.Id, activeShelf.Id, 1m, 300m, null, null, null)])));

        Assert.Equal(20m, await inventoryService.GetTotalAvailableQuantityAsync(item.Id));

        var req = new Requisition
        {
            RequisitionNumber = "REQ-2026-001",
            RequisitionType = RequisitionType.MATERIAL,
            DepartmentId = dept.Id,
            StreamId = stream.Id,
            RequestedById = requester.Id,
            Status = RequisitionStatus.DEAN_APPROVED,
            Purpose = "Monthly printing"
        };
        var reqItem = new RequisitionItem
        {
            Requisition = req,
            ItemId = item.Id,
            RequestedQuantity = 8m,
            ApprovedQuantity = 8m,
            IssuedQuantity = 0m,
            OutstandingQuantity = 8m,
            AvailabilityStatus = AvailabilityStatus.AVAILABLE
        };
        req.Items.Add(reqItem);
        db.Requisitions.Add(req);
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<BusinessRuleException>(() => issuingService.PostModel22Async(
            new CreateGoodsIssuingRequest(
                "M22-001", req.Id, requester.Id, null, null,
                [new GoodsIssuingItemRequest(reqItem.Id, activeShelf.Id, 5m, null)])));

        req.Status = RequisitionStatus.ISSUANCE_AUTHORIZED;
        db.RequisitionApprovals.Add(new RequisitionApproval
        {
            RequisitionId = req.Id,
            Stage = ApprovalStage.FINANCE_AUTHORIZATION,
            Decision = ApprovalDecision.AUTHORIZED,
            ActorId = finance.Id,
            ActorRole = Role.FINANCE_OFFICER,
            Comment = "Authorized"
        });
        await db.SaveChangesAsync();

        var partialM22 = await issuingService.PostModel22Async(
            new CreateGoodsIssuingRequest(
                "M22-001", req.Id, requester.Id, DateOnly.FromDateTime(DateTime.UtcNow), "First batch",
                [new GoodsIssuingItemRequest(reqItem.Id, activeShelf.Id, 5m, null)]));
        Assert.True(partialM22.IsPartial);
        Assert.Equal(330m, partialM22.Items[0].UnitCost);
        Assert.Equal(RequisitionStatus.PARTIALLY_ISSUED, req.Status);
        Assert.Equal(3m, reqItem.OutstandingQuantity);
        Assert.Equal(15m, await inventoryService.GetTotalAvailableQuantityAsync(item.Id));

        await Assert.ThrowsAsync<BusinessRuleException>(() => issuingService.PostModel22Async(
            new CreateGoodsIssuingRequest(
                "M22-OVER", req.Id, requester.Id, null, null,
                [new GoodsIssuingItemRequest(reqItem.Id, activeShelf.Id, 4m, null)])));

        var finalM22 = await issuingService.PostModel22Async(
            new CreateGoodsIssuingRequest(
                "M22-002", req.Id, requester.Id, DateOnly.FromDateTime(DateTime.UtcNow), "Final batch",
                [new GoodsIssuingItemRequest(reqItem.Id, activeShelf.Id, 3m, null)]));
        Assert.False(finalM22.IsPartial);
        Assert.Equal(RequisitionStatus.FULFILLED, req.Status);
        Assert.Equal(0m, reqItem.OutstandingQuantity);
        Assert.Equal(12m, await inventoryService.GetTotalAvailableQuantityAsync(item.Id));

        var binCards = await inventoryService.GetBinCardsAsync(item.Id, activeShelf.Id, 0, 20);
        Assert.Equal(4, binCards.TotalElements);
        var stockCards = await inventoryService.GetStockRecordCardsAsync(item.Id, 0, 20);
        Assert.Equal(4, stockCards.TotalElements);
        Assert.Equal(12m, stockCards.Content[0].BalanceQuantity);
    }
}
