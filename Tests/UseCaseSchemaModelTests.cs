using DbptcSpms.Api.Data;
using DbptcSpms.Api.Domain.Entities;
using DbptcSpms.Api.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace DbptcSpms.Tests;

public class UseCaseSchemaModelTests
{
    private static AppDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    [Fact]
    public async Task ExpandedUseCaseEntitiesPersistCleanlyInAppDbContext()
    {
        await using var db = CreateDbContext();

        var dept = new Department { Code = "MECH", Name = "Mechanical", StaffCount = 12, Active = true };
        db.Departments.Add(dept);
        await db.SaveChangesAsync();

        var stream = new AcademicStream { DepartmentId = dept.Id, Code = "MECH-1", Name = "Welding", Active = true };
        db.Streams.Add(stream);
        await db.SaveChangesAsync();

        var admin = new User
        {
            Username = "sysadmin",
            Email = "admin@dbptc.edu.et",
            PasswordHash = "hash",
            FullName = "System Admin",
            FatherName = "Kebede",
            Role = Role.SYSTEM_ADMIN,
            Active = true
        };
        var shop = new User
        {
            Username = "shop1",
            Email = "shop1@dbptc.edu.et",
            PasswordHash = "hash",
            FullName = "Workshop Custodian",
            FatherName = "Tadesse",
            Role = Role.SHOP_ASSISTANT,
            DepartmentId = dept.Id,
            StreamId = stream.Id,
            Active = true
        };
        var committee = new User
        {
            Username = "tech1",
            Email = "tech1@dbptc.edu.et",
            PasswordHash = "hash",
            FullName = "Committee Lead",
            Role = Role.TECHNICAL_COMMITTEE,
            Active = true
        };
        db.Users.AddRange(admin, shop, committee);

        var cat = new ItemCategory { Code = "TOOLS", Name = "Workshop Tools", ItemType = ItemType.FIXED_ASSET };
        db.ItemCategories.Add(cat);
        await db.SaveChangesAsync();

        var item = new Item
        {
            CategoryId = cat.Id,
            ItemCode = "WLD-01",
            Name = "Arc Welder",
            UnitOfMeasure = "UNIT",
            ItemType = ItemType.FIXED_ASSET,
            Active = true
        };
        db.Items.Add(item);
        await db.SaveChangesAsync();

        var asset = new Asset
        {
            AssetTag = "DBPTC-WLD-001",
            SerialNumber = "SN-WLD-01",
            ItemId = item.Id,
            AcquisitionDate = new DateOnly(2026, 1, 1),
            AcquisitionCost = 25000m,
            SalvageValue = 1250m,
            UsefulLifeYears = 5
        };
        db.Assets.Add(asset);
        await db.SaveChangesAsync();

        db.SecuritySettings.Add(new SecuritySettings { UpdatedById = admin.Id });
        db.PasswordResetRequests.Add(new PasswordResetRequest
        {
            UserId = shop.Id,
            RequestedUsername = shop.Username,
            RequestedRole = Role.SHOP_ASSISTANT,
            FatherName = "Tadesse"
        });
        db.RevokedTokens.Add(new RevokedToken
        {
            TokenJti = Guid.NewGuid().ToString(),
            UserId = shop.Id,
            ExpiresAt = DateTimeOffset.UtcNow.AddHours(1)
        });
        db.WorkshopTransactions.Add(new WorkshopTransaction
        {
            TransactionNumber = "WS-2026-001",
            DepartmentId = dept.Id,
            StreamId = stream.Id,
            ShopAssistantId = shop.Id,
            BorrowerType = WorkshopBorrowerType.STUDENT,
            BorrowerName = "Abebe Bikila",
            BorrowerIdNumber = "STD-001",
            ItemId = item.Id,
            AssetId = asset.Id,
            QuantityRequested = 1m,
            QuantityIssued = 1m,
            Status = WorkshopTransactionStatus.ISSUED,
            IssuedAt = DateTimeOffset.UtcNow
        });
        db.EmployeeClearances.Add(new EmployeeClearance
        {
            ClearanceNumber = "CLR-2026-001",
            EmployeeId = shop.Id,
            DepartmentId = dept.Id,
            VerifiedById = admin.Id,
            Status = ClearanceStatus.CLEARED,
            ClearedAt = DateTimeOffset.UtcNow
        });
        db.AssetValuations.Add(new AssetValuation
        {
            AssetId = asset.Id,
            ValuationDate = new DateOnly(2026, 12, 14),
            ValuationMethod = "MARKET_APPRAISAL",
            PreviousValue = 25000m,
            AssessedValue = 21000m,
            ValuedById = admin.Id
        });

        var inspection = new TechnicalInspection
        {
            InspectionNumber = "TI-2026-001",
            InspectionType = TechnicalInspectionType.DAMAGED_ASSET_EVALUATION,
            AssetId = asset.Id,
            InspectedById = committee.Id,
            InspectionDate = new DateOnly(2026, 12, 14),
            Repairable = false,
            Outcome = TechnicalInspectionOutcome.RECOMMEND_DISPOSAL,
            TechnicalReport = "Transformer coil burned beyond economical repair."
        };
        db.TechnicalInspections.Add(inspection);
        await db.SaveChangesAsync();

        db.DisposalRequests.Add(new DisposalRequest
        {
            DisposalNumber = "DSP-2026-001",
            AssetId = asset.Id,
            TechnicalInspectionId = inspection.Id,
            RequestedById = committee.Id,
            RecommendedById = committee.Id,
            RecommendedAction = DisposalAction.DISPOSAL,
            TechnicalReportSummary = inspection.TechnicalReport,
            Status = DisposalStatus.EVALUATED
        });

        await db.SaveChangesAsync();

        Assert.Equal(1, await db.SecuritySettings.CountAsync());
        Assert.Equal(1, await db.PasswordResetRequests.CountAsync());
        Assert.Equal(1, await db.WorkshopTransactions.CountAsync());
        Assert.Equal(1, await db.EmployeeClearances.CountAsync());
        Assert.Equal(1, await db.AssetValuations.CountAsync());
        Assert.Equal(1, await db.TechnicalInspections.CountAsync());
        Assert.Equal(1, await db.DisposalRequests.CountAsync());
    }
}
