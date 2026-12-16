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

public class ShelfWorkflowTests
{
    private sealed class MutableUserAccessor(User initialUser) : IHttpContextAccessor
    {
        public User CurrentUser { get; set; } = initialUser;

        public HttpContext? HttpContext
        {
            get => new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                    [
                        new Claim(ClaimTypes.NameIdentifier, CurrentUser.Id.ToString()),
                        new Claim(ClaimTypes.Name, CurrentUser.Username),
                        new Claim(ClaimTypes.Role, CurrentUser.Role.ToString())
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
    public async Task ShelfRequiresDeanApprovalAndSupportsReturnForCorrectionBeforeActivation()
    {
        await using var db = CreateDbContext();
        var storeOfficer = new User
        {
            Username = "store1",
            Email = "store1@dbptc.edu.et",
            PasswordHash = "hash",
            FullName = "Store Officer",
            Role = Role.STORE_OFFICER,
            Active = true
        };
        var dean = new User
        {
            Username = "dean1",
            Email = "dean1@dbptc.edu.et",
            PasswordHash = "hash",
            FullName = "College Dean",
            Role = Role.DEAN,
            Active = true
        };
        db.Users.AddRange(storeOfficer, dean);
        await db.SaveChangesAsync();

        var accessor = new MutableUserAccessor(storeOfficer);
        var currentUser = new CurrentUserService(accessor, db);
        var audit = new AuditLogService(db, accessor);
        var notifications = new NotificationService(db, currentUser);
        var securityPolicy = new SecurityPolicyService(db, currentUser, audit);
        var shelfService = new ShelfService(
            db, currentUser, audit, notifications, securityPolicy, Options.Create(new PolicyOptions()));

        var created = await shelfService.CreateAsync(new ShelfRequest("SH-A1", "Main Rack A1", "Store Room A", null, 50));
        Assert.Equal(ShelfStatus.DRAFT, created.Status);

        await Assert.ThrowsAsync<BusinessRuleException>(() => shelfService.ActivateAsync(created.Id));

        var submitted = await shelfService.SubmitForApprovalAsync(created.Id);
        Assert.Equal(ShelfStatus.PENDING_APPROVAL, submitted.Status);

        await Assert.ThrowsAsync<UnauthorizedActionException>(() =>
            shelfService.ReviewAsync(created.Id, new ShelfReviewRequest(ShelfReviewDecision.APPROVE, "Self approve")));

        accessor.CurrentUser = dean;
        var returned = await shelfService.ReviewAsync(
            created.Id,
            new ShelfReviewRequest(ShelfReviewDecision.RETURN_FOR_CORRECTION, "Fix location label"));
        Assert.Equal(ShelfStatus.RETURNED_FOR_CORRECTION, returned.Status);

        accessor.CurrentUser = storeOfficer;
        var updated = await shelfService.UpdateAsync(
            created.Id,
            new ShelfRequest("SH-A1", "Main Rack A1", "Store Room A - Row 1", "Corrected", 50));
        Assert.Equal("Store Room A - Row 1", updated.Location);

        var resubmitted = await shelfService.SubmitForApprovalAsync(created.Id);
        Assert.Equal(ShelfStatus.PENDING_APPROVAL, resubmitted.Status);

        accessor.CurrentUser = dean;
        var approved = await shelfService.ReviewAsync(
            created.Id,
            new ShelfReviewRequest(ShelfReviewDecision.APPROVE, "Approved"));
        Assert.Equal(ShelfStatus.APPROVED, approved.Status);

        accessor.CurrentUser = storeOfficer;
        var active = await shelfService.ActivateAsync(created.Id);
        Assert.Equal(ShelfStatus.ACTIVE, active.Status);
        Assert.NotNull(active.ActivatedAt);

        var history = await shelfService.GetHistoryAsync(created.Id);
        Assert.Equal(5, history.Count);
    }

    [Fact]
    public async Task RejectedShelfCannotBeActivated()
    {
        await using var db = CreateDbContext();
        var storeOfficer = new User
        {
            Username = "store2",
            Email = "store2@dbptc.edu.et",
            PasswordHash = "hash",
            FullName = "Store Officer",
            Role = Role.STORE_OFFICER,
            Active = true
        };
        var dean = new User
        {
            Username = "dean2",
            Email = "dean2@dbptc.edu.et",
            PasswordHash = "hash",
            FullName = "College Dean",
            Role = Role.DEAN,
            Active = true
        };
        db.Users.AddRange(storeOfficer, dean);
        await db.SaveChangesAsync();

        var accessor = new MutableUserAccessor(storeOfficer);
        var currentUser = new CurrentUserService(accessor, db);
        var audit = new AuditLogService(db, accessor);
        var shelfService = new ShelfService(
            db,
            currentUser,
            audit,
            new NotificationService(db, currentUser),
            new SecurityPolicyService(db, currentUser, audit),
            Options.Create(new PolicyOptions()));

        var shelf = await shelfService.CreateAsync(new ShelfRequest("SH-R1", "Temp Rack", "Hallway", null, 10));
        await shelfService.SubmitForApprovalAsync(shelf.Id);

        accessor.CurrentUser = dean;
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            shelfService.ReviewAsync(shelf.Id, new ShelfReviewRequest(ShelfReviewDecision.REJECT, "Unsafe location")));

        string fiftyPlusWordReason = string.Join(" ", Enumerable.Repeat("unsafe", 52));
        var rejected = await shelfService.ReviewAsync(
            shelf.Id,
            new ShelfReviewRequest(ShelfReviewDecision.REJECT, fiftyPlusWordReason));
        Assert.Equal(ShelfStatus.REJECTED, rejected.Status);

        accessor.CurrentUser = storeOfficer;
        await Assert.ThrowsAsync<BusinessRuleException>(() => shelfService.ActivateAsync(shelf.Id));
    }
}
