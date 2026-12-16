using DbptcSpms.Api.Common;
using DbptcSpms.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DbptcSpms.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<AcademicStream> Streams => Set<AcademicStream>();
    public DbSet<User> Users => Set<User>();
    public DbSet<DepartmentHeadChangeRequest> DepartmentHeadChangeRequests => Set<DepartmentHeadChangeRequest>();
    public DbSet<ItemCategory> ItemCategories => Set<ItemCategory>();
    public DbSet<Item> Items => Set<Item>();
    public DbSet<Shelf> Shelves => Set<Shelf>();
    public DbSet<ShelfApprovalHistory> ShelfApprovalHistories => Set<ShelfApprovalHistory>();
    public DbSet<InventoryStock> InventoryStocks => Set<InventoryStock>();
    public DbSet<BinCardEntry> BinCardEntries => Set<BinCardEntry>();
    public DbSet<StockRecordCardEntry> StockRecordCardEntries => Set<StockRecordCardEntry>();
    public DbSet<GoodsReceivingVoucher> GoodsReceivingVouchers => Set<GoodsReceivingVoucher>();
    public DbSet<GoodsReceivingItem> GoodsReceivingItems => Set<GoodsReceivingItem>();
    public DbSet<GoodsIssuingVoucher> GoodsIssuingVouchers => Set<GoodsIssuingVoucher>();
    public DbSet<GoodsIssuingItem> GoodsIssuingItems => Set<GoodsIssuingItem>();
    public DbSet<Requisition> Requisitions => Set<Requisition>();
    public DbSet<RequisitionItem> RequisitionItems => Set<RequisitionItem>();
    public DbSet<RequisitionApproval> RequisitionApprovals => Set<RequisitionApproval>();
    public DbSet<PurchaseRequisition> PurchaseRequisitions => Set<PurchaseRequisition>();
    public DbSet<PurchaseRequisitionItem> PurchaseRequisitionItems => Set<PurchaseRequisitionItem>();
    public DbSet<Asset> Assets => Set<Asset>();
    public DbSet<AssetAssignment> AssetAssignments => Set<AssetAssignment>();
    public DbSet<AssetTransfer> AssetTransfers => Set<AssetTransfer>();
    public DbSet<PropertyConditionReport> PropertyConditionReports => Set<PropertyConditionReport>();
    public DbSet<AssetReturn> AssetReturns => Set<AssetReturn>();
    public DbSet<AssetMaintenance> AssetMaintenanceRecords => Set<AssetMaintenance>();
    public DbSet<DepreciationRecord> DepreciationRecords => Set<DepreciationRecord>();
    public DbSet<CompensationRecord> CompensationRecords => Set<CompensationRecord>();
    public DbSet<StockTakingSession> StockTakingSessions => Set<StockTakingSession>();
    public DbSet<StockTakingItem> StockTakingItems => Set<StockTakingItem>();
    public DbSet<ConsumableAllocationStandard> ConsumableAllocationStandards => Set<ConsumableAllocationStandard>();
    public DbSet<MonthlyConsumablePlan> MonthlyConsumablePlans => Set<MonthlyConsumablePlan>();
    public DbSet<MonthlyConsumablePlanItem> MonthlyConsumablePlanItems => Set<MonthlyConsumablePlanItem>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<SecuritySettings> SecuritySettings => Set<SecuritySettings>();
    public DbSet<PasswordResetRequest> PasswordResetRequests => Set<PasswordResetRequest>();
    public DbSet<RevokedToken> RevokedTokens => Set<RevokedToken>();
    public DbSet<SystemLockRequest> SystemLockRequests => Set<SystemLockRequest>();
    public DbSet<SystemLock> SystemLocks => Set<SystemLock>();
    public DbSet<WorkshopTransaction> WorkshopTransactions => Set<WorkshopTransaction>();
    public DbSet<EmployeeClearance> EmployeeClearances => Set<EmployeeClearance>();
    public DbSet<AssetValuation> AssetValuations => Set<AssetValuation>();
    public DbSet<TechnicalInspection> TechnicalInspections => Set<TechnicalInspection>();
    public DbSet<DisposalRequest> DisposalRequests => Set<DisposalRequest>();
    public DbSet<WorkflowStepConfig> WorkflowStepConfigs => Set<WorkflowStepConfig>();

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;
                entry.Entity.UpdatedAt = now;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = now;
            }
        }
        return base.SaveChangesAsync(cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ConfigureOrg(modelBuilder);
        ConfigureStore(modelBuilder);
        ConfigureWorkflow(modelBuilder);
        ConfigureAssets(modelBuilder);
        ConfigurePlanningAndSystem(modelBuilder);
        ConfigureUseCaseExpansion(modelBuilder);
        ConfigureWorkflowConfig(modelBuilder);
    }

    private static void ConfigureOrg(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Department>(e =>
        {
            e.ToTable("departments", t => t.HasCheckConstraint("chk_departments_staff_count", "staff_count >= 0"));
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Code).HasColumnName("code").HasMaxLength(30).IsRequired();
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(150).IsRequired();
            e.Property(x => x.Description).HasColumnName("description").HasMaxLength(500);
            e.Property(x => x.StaffCount).HasColumnName("staff_count");
            e.Property(x => x.Active).HasColumnName("active");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasIndex(x => x.Code).IsUnique();
            e.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<AcademicStream>(e =>
        {
            e.ToTable("streams");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.DepartmentId).HasColumnName("department_id");
            e.Property(x => x.Code).HasColumnName("code").HasMaxLength(30).IsRequired();
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(150).IsRequired();
            e.Property(x => x.Description).HasColumnName("description").HasMaxLength(500);
            e.Property(x => x.Active).HasColumnName("active");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasIndex(x => new { x.DepartmentId, x.Code }).IsUnique();
            e.HasOne(x => x.Department).WithMany(d => d.Streams).HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<User>(e =>
        {
            e.ToTable("users");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Username).HasColumnName("username").HasMaxLength(60).IsRequired();
            e.Property(x => x.Email).HasColumnName("email").HasMaxLength(150).IsRequired();
            e.Property(x => x.PasswordHash).HasColumnName("password_hash").HasMaxLength(255).IsRequired();
            e.Property(x => x.FullName).HasColumnName("full_name").HasMaxLength(150).IsRequired();
            e.Property(x => x.FatherName).HasColumnName("father_name").HasMaxLength(150);
            e.Property(x => x.Role).HasColumnName("role").HasConversion<string>().HasMaxLength(30).IsRequired();
            e.Property(x => x.DepartmentId).HasColumnName("department_id");
            e.Property(x => x.StreamId).HasColumnName("stream_id");
            e.Property(x => x.Active).HasColumnName("active");
            e.Property(x => x.PasswordChangedAt).HasColumnName("password_changed_at");
            e.Property(x => x.FailedLoginAttempts).HasColumnName("failed_login_attempts");
            e.Property(x => x.IsLocked).HasColumnName("is_locked");
            e.Property(x => x.LockedAt).HasColumnName("locked_at");
            e.Property(x => x.MustChangePassword).HasColumnName("must_change_password");
            e.Property(x => x.TempPasswordExpiresAt).HasColumnName("temp_password_expires_at");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasIndex(x => x.Username).IsUnique();
            e.HasIndex(x => x.Email).IsUnique();
            e.HasOne(x => x.Department).WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Stream).WithMany().HasForeignKey(x => x.StreamId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<DepartmentHeadChangeRequest>(e =>
        {
            e.ToTable("department_head_change_requests");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.DepartmentId).HasColumnName("department_id");
            e.Property(x => x.RequestedById).HasColumnName("requested_by");
            e.Property(x => x.CurrentHeadUserId).HasColumnName("current_head_user_id");
            e.Property(x => x.ProposedUserId).HasColumnName("proposed_user_id");
            e.Property(x => x.ProposedUsername).HasColumnName("proposed_username").HasMaxLength(60);
            e.Property(x => x.ProposedEmail).HasColumnName("proposed_email").HasMaxLength(150);
            e.Property(x => x.ProposedFullName).HasColumnName("proposed_full_name").HasMaxLength(150);
            e.Property(x => x.ProposedFatherName).HasColumnName("proposed_father_name").HasMaxLength(150);
            e.Property(x => x.PreviousHeadAction).HasColumnName("previous_head_action").HasConversion<string>().HasMaxLength(30).IsRequired();
            e.Property(x => x.PreviousHeadNewStreamId).HasColumnName("previous_head_new_stream_id");
            e.Property(x => x.Reason).HasColumnName("reason").HasMaxLength(1000).IsRequired();
            e.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(30).IsRequired();
            e.Property(x => x.ReviewedById).HasColumnName("reviewed_by");
            e.Property(x => x.ReviewComment).HasColumnName("review_comment").HasMaxLength(500);
            e.Property(x => x.ReviewedAt).HasColumnName("reviewed_at");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasIndex(x => new { x.DepartmentId, x.Status });
            e.HasOne(x => x.Department).WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.RequestedBy).WithMany().HasForeignKey(x => x.RequestedById).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CurrentHeadUser).WithMany().HasForeignKey(x => x.CurrentHeadUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ProposedUser).WithMany().HasForeignKey(x => x.ProposedUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.PreviousHeadNewStream).WithMany().HasForeignKey(x => x.PreviousHeadNewStreamId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ReviewedBy).WithMany().HasForeignKey(x => x.ReviewedById).OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureStore(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ItemCategory>(e =>
        {
            e.ToTable("item_categories");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Code).HasColumnName("code").HasMaxLength(30).IsRequired();
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(150).IsRequired();
            e.Property(x => x.ItemType).HasColumnName("item_type").HasConversion<string>().HasMaxLength(20).IsRequired();
            e.Property(x => x.Description).HasColumnName("description").HasMaxLength(500);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasIndex(x => x.Code).IsUnique();
            e.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<Item>(e =>
        {
            e.ToTable("items");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.CategoryId).HasColumnName("category_id");
            e.Property(x => x.ItemCode).HasColumnName("item_code").HasMaxLength(50).IsRequired();
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(200).IsRequired();
            e.Property(x => x.Description).HasColumnName("description").HasMaxLength(1000);
            e.Property(x => x.UnitOfMeasure).HasColumnName("unit_of_measure").HasMaxLength(40).IsRequired();
            e.Property(x => x.ItemType).HasColumnName("item_type").HasConversion<string>().HasMaxLength(20).IsRequired();
            e.Property(x => x.ReorderLevel).HasColumnName("reorder_level").HasPrecision(14, 4);
            e.Property(x => x.StandardUnitCost).HasColumnName("standard_unit_cost").HasPrecision(14, 4);
            e.Property(x => x.DepreciationRate).HasColumnName("depreciation_rate").HasPrecision(7, 4);
            e.Property(x => x.UsefulLifeYears).HasColumnName("useful_life_years");
            e.Property(x => x.Active).HasColumnName("active");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasIndex(x => x.ItemCode).IsUnique();
            e.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Shelf>(e =>
        {
            e.ToTable("shelves", t =>
            {
                t.HasCheckConstraint("chk_shelves_approved_requires_reviewer",
                    "status NOT IN ('APPROVED', 'ACTIVE') OR (reviewed_by IS NOT NULL AND reviewed_at IS NOT NULL)");
                t.HasCheckConstraint("chk_shelves_active_requires_activation",
                    "status <> 'ACTIVE' OR activated_at IS NOT NULL");
            });
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.ShelfCode).HasColumnName("shelf_code").HasMaxLength(40).IsRequired();
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(150).IsRequired();
            e.Property(x => x.Location).HasColumnName("location").HasMaxLength(200).IsRequired();
            e.Property(x => x.Description).HasColumnName("description").HasMaxLength(500);
            e.Property(x => x.Capacity).HasColumnName("capacity");
            e.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(30).IsRequired();
            e.Property(x => x.CreatedById).HasColumnName("created_by");
            e.Property(x => x.ReviewedById).HasColumnName("reviewed_by");
            e.Property(x => x.ReviewComment).HasColumnName("review_comment").HasMaxLength(500);
            e.Property(x => x.SubmittedAt).HasColumnName("submitted_at");
            e.Property(x => x.ReviewedAt).HasColumnName("reviewed_at");
            e.Property(x => x.ActivatedAt).HasColumnName("activated_at");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasIndex(x => x.ShelfCode).IsUnique();
            e.HasOne(x => x.CreatedBy).WithMany().HasForeignKey(x => x.CreatedById).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ReviewedBy).WithMany().HasForeignKey(x => x.ReviewedById).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ShelfApprovalHistory>(e =>
        {
            e.ToTable("shelf_approval_history");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.ShelfId).HasColumnName("shelf_id");
            e.Property(x => x.FromStatus).HasColumnName("from_status").HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.ToStatus).HasColumnName("to_status").HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.Action).HasColumnName("action").HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.ActorId).HasColumnName("actor_id");
            e.Property(x => x.Comment).HasColumnName("comment").HasMaxLength(500);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.HasOne(x => x.Shelf).WithMany().HasForeignKey(x => x.ShelfId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Actor).WithMany().HasForeignKey(x => x.ActorId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<InventoryStock>(e =>
        {
            e.ToTable("inventory_stocks", t =>
            {
                t.HasCheckConstraint("chk_inventory_qty_non_negative", "quantity_on_hand >= 0 AND reserved_quantity >= 0");
                t.HasCheckConstraint("chk_inventory_reserved_lte_on_hand", "reserved_quantity <= quantity_on_hand");
            });
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.ItemId).HasColumnName("item_id");
            e.Property(x => x.ShelfId).HasColumnName("shelf_id");
            e.Property(x => x.QuantityOnHand).HasColumnName("quantity_on_hand").HasPrecision(14, 4);
            e.Property(x => x.ReservedQuantity).HasColumnName("reserved_quantity").HasPrecision(14, 4);
            e.Property(x => x.LastReceivedAt).HasColumnName("last_received_at");
            e.Property(x => x.LastIssuedAt).HasColumnName("last_issued_at");
            e.Property(x => x.Version).HasColumnName("version").IsConcurrencyToken();
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasIndex(x => new { x.ItemId, x.ShelfId }).IsUnique();
            e.HasOne(x => x.Item).WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Shelf).WithMany().HasForeignKey(x => x.ShelfId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<BinCardEntry>(e =>
        {
            e.ToTable("bin_card_entries");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.ItemId).HasColumnName("item_id");
            e.Property(x => x.ShelfId).HasColumnName("shelf_id");
            e.Property(x => x.TransactionDate).HasColumnName("transaction_date");
            e.Property(x => x.ReferenceType).HasColumnName("reference_type").HasConversion<string>().HasMaxLength(35);
            e.Property(x => x.ReferenceId).HasColumnName("reference_id");
            e.Property(x => x.VoucherNumber).HasColumnName("voucher_number").HasMaxLength(60).IsRequired();
            e.Property(x => x.QuantityIn).HasColumnName("quantity_in").HasPrecision(14, 4);
            e.Property(x => x.QuantityOut).HasColumnName("quantity_out").HasPrecision(14, 4);
            e.Property(x => x.BalanceAfter).HasColumnName("balance_after").HasPrecision(14, 4);
            e.Property(x => x.RecordedById).HasColumnName("recorded_by");
            e.Property(x => x.Remarks).HasColumnName("remarks").HasMaxLength(500);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.HasOne(x => x.Item).WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Shelf).WithMany().HasForeignKey(x => x.ShelfId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.RecordedBy).WithMany().HasForeignKey(x => x.RecordedById).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<StockRecordCardEntry>(e =>
        {
            e.ToTable("stock_record_card_entries");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.ItemId).HasColumnName("item_id");
            e.Property(x => x.TransactionDate).HasColumnName("transaction_date");
            e.Property(x => x.ReferenceType).HasColumnName("reference_type").HasConversion<string>().HasMaxLength(35);
            e.Property(x => x.ReferenceId).HasColumnName("reference_id");
            e.Property(x => x.VoucherNumber).HasColumnName("voucher_number").HasMaxLength(60).IsRequired();
            e.Property(x => x.QuantityIn).HasColumnName("quantity_in").HasPrecision(14, 4);
            e.Property(x => x.QuantityOut).HasColumnName("quantity_out").HasPrecision(14, 4);
            e.Property(x => x.UnitCost).HasColumnName("unit_cost").HasPrecision(14, 4);
            e.Property(x => x.TotalCost).HasColumnName("total_cost").HasPrecision(16, 4);
            e.Property(x => x.BalanceQuantity).HasColumnName("balance_quantity").HasPrecision(14, 4);
            e.Property(x => x.BalanceValue).HasColumnName("balance_value").HasPrecision(16, 4);
            e.Property(x => x.RecordedById).HasColumnName("recorded_by");
            e.Property(x => x.Remarks).HasColumnName("remarks").HasMaxLength(500);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.HasOne(x => x.Item).WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.RecordedBy).WithMany().HasForeignKey(x => x.RecordedById).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<GoodsReceivingVoucher>(e =>
        {
            e.ToTable("goods_receiving_vouchers");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.VoucherNumber).HasColumnName("voucher_number").HasMaxLength(60).IsRequired();
            e.Property(x => x.PurchaseRequisitionId).HasColumnName("purchase_requisition_id");
            e.Property(x => x.SupplierName).HasColumnName("supplier_name").HasMaxLength(200).IsRequired();
            e.Property(x => x.InvoiceNumber).HasColumnName("invoice_number").HasMaxLength(100);
            e.Property(x => x.DeliveryNoteNumber).HasColumnName("delivery_note_number").HasMaxLength(100);
            e.Property(x => x.ReceivedDate).HasColumnName("received_date");
            e.Property(x => x.ReceivedById).HasColumnName("received_by");
            e.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.TotalAmount).HasColumnName("total_amount").HasPrecision(16, 4);
            e.Property(x => x.Remarks).HasColumnName("remarks").HasMaxLength(500);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasIndex(x => x.VoucherNumber).IsUnique();
            e.HasOne(x => x.PurchaseRequisition).WithMany().HasForeignKey(x => x.PurchaseRequisitionId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ReceivedBy).WithMany().HasForeignKey(x => x.ReceivedById).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<GoodsReceivingItem>(e =>
        {
            e.ToTable("goods_receiving_items");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.VoucherId).HasColumnName("voucher_id");
            e.Property(x => x.ItemId).HasColumnName("item_id");
            e.Property(x => x.ShelfId).HasColumnName("shelf_id");
            e.Property(x => x.QuantityReceived).HasColumnName("quantity_received").HasPrecision(14, 4);
            e.Property(x => x.UnitCost).HasColumnName("unit_cost").HasPrecision(14, 4);
            e.Property(x => x.TotalCost).HasColumnName("total_cost").HasPrecision(16, 4);
            e.Property(x => x.BatchNumber).HasColumnName("batch_number").HasMaxLength(80);
            e.Property(x => x.ExpiryDate).HasColumnName("expiry_date");
            e.Property(x => x.Remarks).HasColumnName("remarks").HasMaxLength(500);
            e.HasOne(x => x.Voucher).WithMany(v => v.Items).HasForeignKey(x => x.VoucherId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Item).WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Shelf).WithMany().HasForeignKey(x => x.ShelfId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<GoodsIssuingVoucher>(e =>
        {
            e.ToTable("goods_issuing_vouchers");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.VoucherNumber).HasColumnName("voucher_number").HasMaxLength(60).IsRequired();
            e.Property(x => x.RequisitionId).HasColumnName("requisition_id");
            e.Property(x => x.IssuedToUserId).HasColumnName("issued_to_user_id");
            e.Property(x => x.DepartmentId).HasColumnName("department_id");
            e.Property(x => x.IssuedById).HasColumnName("issued_by");
            e.Property(x => x.AuthorizedById).HasColumnName("authorized_by");
            e.Property(x => x.IssueDate).HasColumnName("issue_date");
            e.Property(x => x.IsPartial).HasColumnName("is_partial");
            e.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Remarks).HasColumnName("remarks").HasMaxLength(500);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasIndex(x => x.VoucherNumber).IsUnique();
            e.HasOne(x => x.Requisition).WithMany().HasForeignKey(x => x.RequisitionId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.IssuedToUser).WithMany().HasForeignKey(x => x.IssuedToUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Department).WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.IssuedBy).WithMany().HasForeignKey(x => x.IssuedById).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AuthorizedBy).WithMany().HasForeignKey(x => x.AuthorizedById).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<GoodsIssuingItem>(e =>
        {
            e.ToTable("goods_issuing_items");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.VoucherId).HasColumnName("voucher_id");
            e.Property(x => x.RequisitionItemId).HasColumnName("requisition_item_id");
            e.Property(x => x.ItemId).HasColumnName("item_id");
            e.Property(x => x.ShelfId).HasColumnName("shelf_id");
            e.Property(x => x.QuantityIssued).HasColumnName("quantity_issued").HasPrecision(14, 4);
            e.Property(x => x.UnitCost).HasColumnName("unit_cost").HasPrecision(14, 4);
            e.Property(x => x.TotalCost).HasColumnName("total_cost").HasPrecision(16, 4);
            e.Property(x => x.Remarks).HasColumnName("remarks").HasMaxLength(500);
            e.HasOne(x => x.Voucher).WithMany(v => v.Items).HasForeignKey(x => x.VoucherId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.RequisitionItem).WithMany().HasForeignKey(x => x.RequisitionItemId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Item).WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Shelf).WithMany().HasForeignKey(x => x.ShelfId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureWorkflow(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Requisition>(e =>
        {
            e.ToTable("requisitions");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.RequisitionNumber).HasColumnName("requisition_number").HasMaxLength(60).IsRequired();
            e.Property(x => x.RequisitionType).HasColumnName("requisition_type").HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.DepartmentId).HasColumnName("department_id");
            e.Property(x => x.StreamId).HasColumnName("stream_id");
            e.Property(x => x.RequestedById).HasColumnName("requested_by");
            e.Property(x => x.ParentConsolidatedId).HasColumnName("parent_consolidated_id");
            e.Property(x => x.IsConsolidated).HasColumnName("is_consolidated");
            e.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.Purpose).HasColumnName("purpose").HasMaxLength(1000).IsRequired();
            e.Property(x => x.NeededByDate).HasColumnName("needed_by_date");
            e.Property(x => x.SubmittedAt).HasColumnName("submitted_at");
            e.Property(x => x.FinanceVerificationRequestedAt).HasColumnName("finance_verification_requested_at");
            e.Property(x => x.StoreVerificationRespondedAt).HasColumnName("store_verification_responded_at");
            e.Property(x => x.StoreVerificationNote).HasColumnName("store_verification_note").HasMaxLength(500);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasIndex(x => x.RequisitionNumber).IsUnique();
            e.HasOne(x => x.Department).WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Stream).WithMany().HasForeignKey(x => x.StreamId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.RequestedBy).WithMany().HasForeignKey(x => x.RequestedById).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ParentConsolidated).WithMany().HasForeignKey(x => x.ParentConsolidatedId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<RequisitionItem>(e =>
        {
            e.ToTable("requisition_items");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.RequisitionId).HasColumnName("requisition_id");
            e.Property(x => x.ItemId).HasColumnName("item_id");
            e.Property(x => x.RequestedQuantity).HasColumnName("requested_quantity").HasPrecision(14, 4);
            e.Property(x => x.ApprovedQuantity).HasColumnName("approved_quantity").HasPrecision(14, 4);
            e.Property(x => x.IssuedQuantity).HasColumnName("issued_quantity").HasPrecision(14, 4);
            e.Property(x => x.OutstandingQuantity).HasColumnName("outstanding_quantity").HasPrecision(14, 4);
            e.Property(x => x.AvailabilityStatus).HasColumnName("availability_status").HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.Remarks).HasColumnName("remarks").HasMaxLength(500);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasOne(x => x.Requisition).WithMany(r => r.Items).HasForeignKey(x => x.RequisitionId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Item).WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<RequisitionApproval>(e =>
        {
            e.ToTable("requisition_approvals");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.RequisitionId).HasColumnName("requisition_id");
            e.Property(x => x.Stage).HasColumnName("stage").HasConversion<string>().HasMaxLength(35);
            e.Property(x => x.Decision).HasColumnName("decision").HasConversion<string>().HasMaxLength(25);
            e.Property(x => x.ActorId).HasColumnName("actor_id");
            e.Property(x => x.ActorRole).HasColumnName("actor_role").HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.Comment).HasColumnName("comment").HasMaxLength(1000);
            e.Property(x => x.DecidedAt).HasColumnName("decided_at");
            e.HasOne(x => x.Requisition).WithMany().HasForeignKey(x => x.RequisitionId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Actor).WithMany().HasForeignKey(x => x.ActorId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PurchaseRequisition>(e =>
        {
            e.ToTable("purchase_requisitions");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.PurchaseNumber).HasColumnName("purchase_number").HasMaxLength(60).IsRequired();
            e.Property(x => x.SourceRequisitionId).HasColumnName("source_requisition_id");
            e.Property(x => x.PreparedById).HasColumnName("prepared_by");
            e.Property(x => x.ApprovedById).HasColumnName("approved_by");
            e.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.Justification).HasColumnName("justification").HasMaxLength(1000).IsRequired();
            e.Property(x => x.EstimatedTotal).HasColumnName("estimated_total").HasPrecision(16, 4);
            e.Property(x => x.DecisionComment).HasColumnName("decision_comment").HasMaxLength(500);
            e.Property(x => x.ProcurementDocReference).HasColumnName("procurement_doc_reference").HasMaxLength(200);
            e.Property(x => x.ProcurementNotes).HasColumnName("procurement_notes").HasMaxLength(1000);
            e.Property(x => x.BudgetSource).HasColumnName("budget_source").HasMaxLength(200);
            e.Property(x => x.BudgetAuthorizedById).HasColumnName("budget_authorized_by");
            e.Property(x => x.BudgetAuthorizedAt).HasColumnName("budget_authorized_at");
            e.Property(x => x.SubmittedAt).HasColumnName("submitted_at");
            e.Property(x => x.DecidedAt).HasColumnName("decided_at");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasIndex(x => x.PurchaseNumber).IsUnique();
            e.HasOne(x => x.SourceRequisition).WithMany().HasForeignKey(x => x.SourceRequisitionId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.PreparedBy).WithMany().HasForeignKey(x => x.PreparedById).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ApprovedBy).WithMany().HasForeignKey(x => x.ApprovedById).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.BudgetAuthorizedBy).WithMany().HasForeignKey(x => x.BudgetAuthorizedById).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PurchaseRequisitionItem>(e =>
        {
            e.ToTable("purchase_requisition_items");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.PurchaseRequisitionId).HasColumnName("purchase_requisition_id");
            e.Property(x => x.ItemId).HasColumnName("item_id");
            e.Property(x => x.RequestedQuantity).HasColumnName("requested_quantity").HasPrecision(14, 4);
            e.Property(x => x.ReceivedQuantity).HasColumnName("received_quantity").HasPrecision(14, 4);
            e.Property(x => x.EstimatedUnitCost).HasColumnName("estimated_unit_cost").HasPrecision(14, 4);
            e.Property(x => x.Specifications).HasColumnName("specifications").HasMaxLength(500);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasOne(x => x.PurchaseRequisition).WithMany(p => p.Items).HasForeignKey(x => x.PurchaseRequisitionId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Item).WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureAssets(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Asset>(e =>
        {
            e.ToTable("assets");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.AssetTag).HasColumnName("asset_tag").HasMaxLength(60).IsRequired();
            e.Property(x => x.SerialNumber).HasColumnName("serial_number").HasMaxLength(100);
            e.Property(x => x.ItemId).HasColumnName("item_id");
            e.Property(x => x.ReceivingItemId).HasColumnName("receiving_item_id");
            e.Property(x => x.ShelfId).HasColumnName("shelf_id");
            e.Property(x => x.CurrentHolderId).HasColumnName("current_holder_id");
            e.Property(x => x.CurrentDepartmentId).HasColumnName("current_department_id");
            e.Property(x => x.CurrentStreamId).HasColumnName("current_stream_id");
            e.Property(x => x.AcquisitionDate).HasColumnName("acquisition_date");
            e.Property(x => x.AcquisitionCost).HasColumnName("acquisition_cost").HasPrecision(16, 4);
            e.Property(x => x.SalvageValue).HasColumnName("salvage_value").HasPrecision(16, 4);
            e.Property(x => x.UsefulLifeYears).HasColumnName("useful_life_years");
            e.Property(x => x.Condition).HasColumnName("condition").HasConversion<string>().HasMaxLength(25);
            e.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(25);
            e.Property(x => x.Notes).HasColumnName("notes").HasMaxLength(500);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasIndex(x => x.AssetTag).IsUnique();
            e.HasIndex(x => x.SerialNumber).IsUnique();
            e.HasOne(x => x.Item).WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ReceivingItem).WithMany().HasForeignKey(x => x.ReceivingItemId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Shelf).WithMany().HasForeignKey(x => x.ShelfId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CurrentHolder).WithMany().HasForeignKey(x => x.CurrentHolderId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CurrentDepartment).WithMany().HasForeignKey(x => x.CurrentDepartmentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CurrentStream).WithMany().HasForeignKey(x => x.CurrentStreamId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AssetAssignment>(e =>
        {
            e.ToTable("asset_assignments");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.AssetId).HasColumnName("asset_id");
            e.Property(x => x.AssignedToUserId).HasColumnName("assigned_to_user_id");
            e.Property(x => x.DepartmentId).HasColumnName("department_id");
            e.Property(x => x.StreamId).HasColumnName("stream_id");
            e.Property(x => x.AssignedById).HasColumnName("assigned_by");
            e.Property(x => x.IssuingVoucherId).HasColumnName("issuing_voucher_id");
            e.Property(x => x.AssignedAt).HasColumnName("assigned_at");
            e.Property(x => x.ExpectedReturnDate).HasColumnName("expected_return_date");
            e.Property(x => x.ReleasedAt).HasColumnName("released_at");
            e.Property(x => x.Active).HasColumnName("active");
            e.Property(x => x.Notes).HasColumnName("notes").HasMaxLength(500);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasOne(x => x.Asset).WithMany().HasForeignKey(x => x.AssetId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AssignedToUser).WithMany().HasForeignKey(x => x.AssignedToUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Department).WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Stream).WithMany().HasForeignKey(x => x.StreamId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AssignedBy).WithMany().HasForeignKey(x => x.AssignedById).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.IssuingVoucher).WithMany().HasForeignKey(x => x.IssuingVoucherId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AssetTransfer>(e =>
        {
            e.ToTable("asset_transfers");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.AssetId).HasColumnName("asset_id");
            e.Property(x => x.FromUserId).HasColumnName("from_user_id");
            e.Property(x => x.FromDepartmentId).HasColumnName("from_department_id");
            e.Property(x => x.ToUserId).HasColumnName("to_user_id");
            e.Property(x => x.ToDepartmentId).HasColumnName("to_department_id");
            e.Property(x => x.ToStreamId).HasColumnName("to_stream_id");
            e.Property(x => x.TransferredById).HasColumnName("transferred_by");
            e.Property(x => x.TransferDate).HasColumnName("transfer_date");
            e.Property(x => x.ConditionAtTransfer).HasColumnName("condition_at_transfer").HasConversion<string>().HasMaxLength(25);
            e.Property(x => x.Reason).HasColumnName("reason").HasMaxLength(500).IsRequired();
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.HasOne(x => x.Asset).WithMany().HasForeignKey(x => x.AssetId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.FromUser).WithMany().HasForeignKey(x => x.FromUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.FromDepartment).WithMany().HasForeignKey(x => x.FromDepartmentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ToUser).WithMany().HasForeignKey(x => x.ToUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ToDepartment).WithMany().HasForeignKey(x => x.ToDepartmentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ToStream).WithMany().HasForeignKey(x => x.ToStreamId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.TransferredBy).WithMany().HasForeignKey(x => x.TransferredById).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PropertyConditionReport>(e =>
        {
            e.ToTable("property_condition_reports");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.AssetId).HasColumnName("asset_id");
            e.Property(x => x.ReportedById).HasColumnName("reported_by");
            e.Property(x => x.ReportedCondition).HasColumnName("reported_condition").HasConversion<string>().HasMaxLength(25);
            e.Property(x => x.Description).HasColumnName("description").HasMaxLength(1000).IsRequired();
            e.Property(x => x.EvidenceReference).HasColumnName("evidence_reference").HasMaxLength(500);
            e.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(25);
            e.Property(x => x.ReviewedById).HasColumnName("reviewed_by");
            e.Property(x => x.ReportedAt).HasColumnName("reported_at");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasOne(x => x.Asset).WithMany().HasForeignKey(x => x.AssetId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ReportedBy).WithMany().HasForeignKey(x => x.ReportedById).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ReviewedBy).WithMany().HasForeignKey(x => x.ReviewedById).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AssetReturn>(e =>
        {
            e.ToTable("asset_returns");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.AssetId).HasColumnName("asset_id");
            e.Property(x => x.ReturnedById).HasColumnName("returned_by");
            e.Property(x => x.ReceivedById).HasColumnName("received_by");
            e.Property(x => x.ReturnDate).HasColumnName("return_date");
            e.Property(x => x.ReturnReason).HasColumnName("return_reason").HasMaxLength(500);
            e.Property(x => x.InspectionStatus).HasColumnName("inspection_status").HasConversion<string>().HasMaxLength(25);
            e.Property(x => x.InspectedById).HasColumnName("inspected_by");
            e.Property(x => x.InspectedAt).HasColumnName("inspected_at");
            e.Property(x => x.InspectedCondition).HasColumnName("inspected_condition").HasConversion<string>().HasMaxLength(25);
            e.Property(x => x.InspectionRemarks).HasColumnName("inspection_remarks").HasMaxLength(500);
            e.Property(x => x.CompensationRequired).HasColumnName("compensation_required");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasOne(x => x.Asset).WithMany().HasForeignKey(x => x.AssetId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ReturnedBy).WithMany().HasForeignKey(x => x.ReturnedById).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ReceivedBy).WithMany().HasForeignKey(x => x.ReceivedById).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.InspectedBy).WithMany().HasForeignKey(x => x.InspectedById).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AssetMaintenance>(e =>
        {
            e.ToTable("asset_maintenance_records");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.AssetId).HasColumnName("asset_id");
            e.Property(x => x.ConditionReportId).HasColumnName("condition_report_id");
            e.Property(x => x.MaintenanceType).HasColumnName("maintenance_type").HasConversion<string>().HasMaxLength(25);
            e.Property(x => x.Description).HasColumnName("description").HasMaxLength(1000).IsRequired();
            e.Property(x => x.VendorOrTechnician).HasColumnName("vendor_or_technician").HasMaxLength(200);
            e.Property(x => x.Cost).HasColumnName("cost").HasPrecision(16, 4);
            e.Property(x => x.ScheduledDate).HasColumnName("scheduled_date");
            e.Property(x => x.CompletedDate).HasColumnName("completed_date");
            e.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(25);
            e.Property(x => x.RecordedById).HasColumnName("recorded_by");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasOne(x => x.Asset).WithMany().HasForeignKey(x => x.AssetId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ConditionReport).WithMany().HasForeignKey(x => x.ConditionReportId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.RecordedBy).WithMany().HasForeignKey(x => x.RecordedById).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<DepreciationRecord>(e =>
        {
            e.ToTable("depreciation_records");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.AssetId).HasColumnName("asset_id");
            e.Property(x => x.FiscalYear).HasColumnName("fiscal_year");
            e.Property(x => x.PeriodStart).HasColumnName("period_start");
            e.Property(x => x.PeriodEnd).HasColumnName("period_end");
            e.Property(x => x.Method).HasColumnName("method").HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.OpeningValue).HasColumnName("opening_value").HasPrecision(16, 4);
            e.Property(x => x.DepreciationAmount).HasColumnName("depreciation_amount").HasPrecision(16, 4);
            e.Property(x => x.AccumulatedDepreciation).HasColumnName("accumulated_depreciation").HasPrecision(16, 4);
            e.Property(x => x.ClosingBookValue).HasColumnName("closing_book_value").HasPrecision(16, 4);
            e.Property(x => x.RecordedById).HasColumnName("recorded_by");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.HasIndex(x => new { x.AssetId, x.FiscalYear, x.PeriodStart, x.PeriodEnd }).IsUnique();
            e.HasOne(x => x.Asset).WithMany().HasForeignKey(x => x.AssetId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.RecordedBy).WithMany().HasForeignKey(x => x.RecordedById).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CompensationRecord>(e =>
        {
            e.ToTable("compensation_records");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.AssetId).HasColumnName("asset_id");
            e.Property(x => x.AssetReturnId).HasColumnName("asset_return_id");
            e.Property(x => x.ResponsibleUserId).HasColumnName("responsible_user_id");
            e.Property(x => x.Reason).HasColumnName("reason").HasConversion<string>().HasMaxLength(25);
            e.Property(x => x.AssessedAmount).HasColumnName("assessed_amount").HasPrecision(16, 4);
            e.Property(x => x.PaidAmount).HasColumnName("paid_amount").HasPrecision(16, 4);
            e.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(25);
            e.Property(x => x.RecordedById).HasColumnName("recorded_by");
            e.Property(x => x.Notes).HasColumnName("notes").HasMaxLength(500);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasOne(x => x.Asset).WithMany().HasForeignKey(x => x.AssetId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AssetReturn).WithMany().HasForeignKey(x => x.AssetReturnId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ResponsibleUser).WithMany().HasForeignKey(x => x.ResponsibleUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.RecordedBy).WithMany().HasForeignKey(x => x.RecordedById).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<StockTakingSession>(e =>
        {
            e.ToTable("stock_taking_sessions");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.SessionCode).HasColumnName("session_code").HasMaxLength(60).IsRequired();
            e.Property(x => x.FiscalYear).HasColumnName("fiscal_year");
            e.Property(x => x.ScheduledDate).HasColumnName("scheduled_date");
            e.Property(x => x.CompletedDate).HasColumnName("completed_date");
            e.Property(x => x.ConductedById).HasColumnName("conducted_by");
            e.Property(x => x.VerifiedById).HasColumnName("verified_by");
            e.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(25);
            e.Property(x => x.Remarks).HasColumnName("remarks").HasMaxLength(500);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasIndex(x => x.SessionCode).IsUnique();
            e.HasOne(x => x.ConductedBy).WithMany().HasForeignKey(x => x.ConductedById).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.VerifiedBy).WithMany().HasForeignKey(x => x.VerifiedById).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<StockTakingItem>(e =>
        {
            e.ToTable("stock_taking_items");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.SessionId).HasColumnName("session_id");
            e.Property(x => x.ItemId).HasColumnName("item_id");
            e.Property(x => x.ShelfId).HasColumnName("shelf_id");
            e.Property(x => x.SystemQuantity).HasColumnName("system_quantity").HasPrecision(14, 4);
            e.Property(x => x.CountedQuantity).HasColumnName("counted_quantity").HasPrecision(14, 4);
            e.Property(x => x.Variance).HasColumnName("variance").HasPrecision(14, 4);
            e.Property(x => x.Remarks).HasColumnName("remarks").HasMaxLength(500);
            e.HasIndex(x => new { x.SessionId, x.ItemId, x.ShelfId }).IsUnique();
            e.HasOne(x => x.Session).WithMany(s => s.Items).HasForeignKey(x => x.SessionId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Item).WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Shelf).WithMany().HasForeignKey(x => x.ShelfId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigurePlanningAndSystem(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ConsumableAllocationStandard>(e =>
        {
            e.ToTable("consumable_allocation_standards");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.ItemId).HasColumnName("item_id");
            e.Property(x => x.QuantityPerStaff).HasColumnName("quantity_per_staff").HasPrecision(14, 4);
            e.Property(x => x.EffectiveFrom).HasColumnName("effective_from");
            e.Property(x => x.EffectiveTo).HasColumnName("effective_to");
            e.Property(x => x.Active).HasColumnName("active");
            e.Property(x => x.ConfiguredById).HasColumnName("configured_by");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasOne(x => x.Item).WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ConfiguredBy).WithMany().HasForeignKey(x => x.ConfiguredById).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<MonthlyConsumablePlan>(e =>
        {
            e.ToTable("monthly_consumable_plans");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.PlanCode).HasColumnName("plan_code").HasMaxLength(60).IsRequired();
            e.Property(x => x.PlanYear).HasColumnName("plan_year");
            e.Property(x => x.PlanMonth).HasColumnName("plan_month");
            e.Property(x => x.DepartmentId).HasColumnName("department_id");
            e.Property(x => x.StaffCountSnapshot).HasColumnName("staff_count_snapshot");
            e.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.GeneratedById).HasColumnName("generated_by");
            e.Property(x => x.AuthorizedById).HasColumnName("authorized_by");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasIndex(x => x.PlanCode).IsUnique();
            e.HasIndex(x => new { x.PlanYear, x.PlanMonth, x.DepartmentId }).IsUnique();
            e.HasOne(x => x.Department).WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.GeneratedBy).WithMany().HasForeignKey(x => x.GeneratedById).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AuthorizedBy).WithMany().HasForeignKey(x => x.AuthorizedById).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<MonthlyConsumablePlanItem>(e =>
        {
            e.ToTable("monthly_consumable_plan_items");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.PlanId).HasColumnName("plan_id");
            e.Property(x => x.ItemId).HasColumnName("item_id");
            e.Property(x => x.AllocationPerPerson).HasColumnName("allocation_per_person").HasPrecision(14, 4);
            e.Property(x => x.CalculatedQuantity).HasColumnName("calculated_quantity").HasPrecision(14, 4);
            e.Property(x => x.ApprovedQuantity).HasColumnName("approved_quantity").HasPrecision(14, 4);
            e.Property(x => x.IssuedQuantity).HasColumnName("issued_quantity").HasPrecision(14, 4);
            e.Property(x => x.LinkedRequisitionId).HasColumnName("linked_requisition_id");
            e.HasOne(x => x.Plan).WithMany(p => p.Items).HasForeignKey(x => x.PlanId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Item).WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.LinkedRequisition).WithMany().HasForeignKey(x => x.LinkedRequisitionId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Notification>(e =>
        {
            e.ToTable("notifications");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.RecipientId).HasColumnName("recipient_id");
            e.Property(x => x.Title).HasColumnName("title").HasMaxLength(200).IsRequired();
            e.Property(x => x.Message).HasColumnName("message").HasMaxLength(1000).IsRequired();
            e.Property(x => x.NotificationType).HasColumnName("notification_type").HasConversion<string>().HasMaxLength(40);
            e.Property(x => x.ReferenceType).HasColumnName("reference_type").HasMaxLength(60);
            e.Property(x => x.ReferenceId).HasColumnName("reference_id");
            e.Property(x => x.IsRead).HasColumnName("is_read");
            e.Property(x => x.ReadAt).HasColumnName("read_at");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.HasOne(x => x.Recipient).WithMany().HasForeignKey(x => x.RecipientId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AuditLog>(e =>
        {
            e.ToTable("audit_logs");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.ActorId).HasColumnName("actor_id");
            e.Property(x => x.ActorUsername).HasColumnName("actor_username").HasMaxLength(60);
            e.Property(x => x.ActorRole).HasColumnName("actor_role").HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.Action).HasColumnName("action").HasMaxLength(80).IsRequired();
            e.Property(x => x.EntityType).HasColumnName("entity_type").HasMaxLength(80).IsRequired();
            e.Property(x => x.EntityId).HasColumnName("entity_id");
            e.Property(x => x.DetailsJson).HasColumnName("details_json").HasColumnType("text");
            e.Property(x => x.IpAddress).HasColumnName("ip_address").HasMaxLength(64);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.HasOne(x => x.Actor).WithMany().HasForeignKey(x => x.ActorId).OnDelete(DeleteBehavior.SetNull);
        });
    }

    private static void ConfigureUseCaseExpansion(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SecuritySettings>(e =>
        {
            e.ToTable("security_settings", t =>
            {
                t.HasCheckConstraint("chk_security_settings_positive",
                    "password_expiry_days > 0 AND max_login_attempts > 0 AND min_rejection_word_count >= 1 AND temp_password_validity_hours > 0");
            });
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.PasswordExpiryDays).HasColumnName("password_expiry_days");
            e.Property(x => x.MaxLoginAttempts).HasColumnName("max_login_attempts");
            e.Property(x => x.MinRejectionWordCount).HasColumnName("min_rejection_word_count");
            e.Property(x => x.TempPasswordValidityHours).HasColumnName("temp_password_validity_hours");
            e.Property(x => x.UpdatedById).HasColumnName("updated_by");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasOne(x => x.UpdatedBy).WithMany().HasForeignKey(x => x.UpdatedById).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<PasswordResetRequest>(e =>
        {
            e.ToTable("password_reset_requests");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.RequestedUsername).HasColumnName("requested_username").HasMaxLength(60).IsRequired();
            e.Property(x => x.RequestedRole).HasColumnName("requested_role").HasConversion<string>().HasMaxLength(30).IsRequired();
            e.Property(x => x.FatherName).HasColumnName("father_name").HasMaxLength(150).IsRequired();
            e.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(25).IsRequired();
            e.Property(x => x.ReviewedById).HasColumnName("reviewed_by");
            e.Property(x => x.ReviewComment).HasColumnName("review_comment").HasMaxLength(500);
            e.Property(x => x.TempPasswordExpiresAt).HasColumnName("temp_password_expires_at");
            e.Property(x => x.ReviewedAt).HasColumnName("reviewed_at");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.ReviewedBy).WithMany().HasForeignKey(x => x.ReviewedById).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<RevokedToken>(e =>
        {
            e.ToTable("revoked_tokens");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.TokenJti).HasColumnName("token_jti").HasMaxLength(100).IsRequired();
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.ExpiresAt).HasColumnName("expires_at");
            e.Property(x => x.RevokedAt).HasColumnName("revoked_at");
            e.HasIndex(x => x.TokenJti).IsUnique();
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SystemLockRequest>(e =>
        {
            e.ToTable("system_lock_requests");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.RequestType).HasColumnName("request_type").HasConversion<string>().HasMaxLength(20).IsRequired();
            e.Property(x => x.ScopeType).HasColumnName("scope_type").HasConversion<string>().HasMaxLength(30).IsRequired();
            e.Property(x => x.TargetModule).HasColumnName("target_module").HasMaxLength(50);
            e.Property(x => x.TargetDepartmentId).HasColumnName("target_department_id");
            e.Property(x => x.TargetUserId).HasColumnName("target_user_id");
            e.Property(x => x.LetterReference).HasColumnName("letter_reference").HasMaxLength(120).IsRequired();
            e.Property(x => x.LetterSummary).HasColumnName("letter_summary").HasMaxLength(1500).IsRequired();
            e.Property(x => x.LetterFileName).HasColumnName("letter_file_name").HasMaxLength(255);
            e.Property(x => x.LetterFilePath).HasColumnName("letter_file_path").HasMaxLength(500);
            e.Property(x => x.RequestedById).HasColumnName("requested_by");
            e.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(25).IsRequired();
            e.Property(x => x.ReviewedById).HasColumnName("reviewed_by");
            e.Property(x => x.ReviewComment).HasColumnName("review_comment").HasMaxLength(500);
            e.Property(x => x.ReviewedAt).HasColumnName("reviewed_at");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasIndex(x => new { x.Status, x.ScopeType });
            e.HasOne(x => x.TargetDepartment).WithMany().HasForeignKey(x => x.TargetDepartmentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.TargetUser).WithMany().HasForeignKey(x => x.TargetUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.RequestedBy).WithMany().HasForeignKey(x => x.RequestedById).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ReviewedBy).WithMany().HasForeignKey(x => x.ReviewedById).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<SystemLock>(e =>
        {
            e.ToTable("system_locks");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.SourceRequestId).HasColumnName("source_request_id");
            e.Property(x => x.ScopeType).HasColumnName("scope_type").HasConversion<string>().HasMaxLength(30).IsRequired();
            e.Property(x => x.TargetModule).HasColumnName("target_module").HasMaxLength(50);
            e.Property(x => x.TargetDepartmentId).HasColumnName("target_department_id");
            e.Property(x => x.TargetUserId).HasColumnName("target_user_id");
            e.Property(x => x.LetterReference).HasColumnName("letter_reference").HasMaxLength(120).IsRequired();
            e.Property(x => x.Reason).HasColumnName("reason").HasMaxLength(1500).IsRequired();
            e.Property(x => x.IsActive).HasColumnName("is_active");
            e.Property(x => x.LockedById).HasColumnName("locked_by");
            e.Property(x => x.LockedAt).HasColumnName("locked_at");
            e.Property(x => x.UnlockedById).HasColumnName("unlocked_by");
            e.Property(x => x.UnlockReason).HasColumnName("unlock_reason").HasMaxLength(500);
            e.Property(x => x.UnlockedAt).HasColumnName("unlocked_at");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasIndex(x => new { x.IsActive, x.ScopeType });
            e.HasOne(x => x.SourceRequest).WithMany().HasForeignKey(x => x.SourceRequestId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.TargetDepartment).WithMany().HasForeignKey(x => x.TargetDepartmentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.TargetUser).WithMany().HasForeignKey(x => x.TargetUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.LockedBy).WithMany().HasForeignKey(x => x.LockedById).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.UnlockedBy).WithMany().HasForeignKey(x => x.UnlockedById).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<WorkshopTransaction>(e =>
        {
            e.ToTable("workshop_transactions", t =>
            {
                t.HasCheckConstraint("chk_workshop_qtys",
                    "quantity_requested > 0 AND quantity_issued >= 0 AND quantity_returned >= 0 AND quantity_returned <= quantity_issued");
            });
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.TransactionNumber).HasColumnName("transaction_number").HasMaxLength(60).IsRequired();
            e.Property(x => x.DepartmentId).HasColumnName("department_id");
            e.Property(x => x.StreamId).HasColumnName("stream_id");
            e.Property(x => x.ShopAssistantId).HasColumnName("shop_assistant_id");
            e.Property(x => x.BorrowerType).HasColumnName("borrower_type").HasConversion<string>().HasMaxLength(25).IsRequired();
            e.Property(x => x.BorrowerName).HasColumnName("borrower_name").HasMaxLength(150).IsRequired();
            e.Property(x => x.BorrowerIdNumber).HasColumnName("borrower_id_number").HasMaxLength(60);
            e.Property(x => x.ItemId).HasColumnName("item_id");
            e.Property(x => x.AssetId).HasColumnName("asset_id");
            e.Property(x => x.QuantityRequested).HasColumnName("quantity_requested").HasPrecision(14, 4);
            e.Property(x => x.QuantityIssued).HasColumnName("quantity_issued").HasPrecision(14, 4);
            e.Property(x => x.QuantityReturned).HasColumnName("quantity_returned").HasPrecision(14, 4);
            e.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(30).IsRequired();
            e.Property(x => x.IssuedAt).HasColumnName("issued_at");
            e.Property(x => x.ExpectedReturnDate).HasColumnName("expected_return_date");
            e.Property(x => x.ReturnedAt).HasColumnName("returned_at");
            e.Property(x => x.DamageOrLossReported).HasColumnName("damage_or_loss_reported");
            e.Property(x => x.DamageOrLossNotes).HasColumnName("damage_or_loss_notes").HasMaxLength(1000);
            e.Property(x => x.Remarks).HasColumnName("remarks").HasMaxLength(500);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasIndex(x => x.TransactionNumber).IsUnique();
            e.HasOne(x => x.Department).WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Stream).WithMany().HasForeignKey(x => x.StreamId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ShopAssistant).WithMany().HasForeignKey(x => x.ShopAssistantId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Item).WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Asset).WithMany().HasForeignKey(x => x.AssetId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<EmployeeClearance>(e =>
        {
            e.ToTable("employee_clearances");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.ClearanceNumber).HasColumnName("clearance_number").HasMaxLength(60).IsRequired();
            e.Property(x => x.EmployeeId).HasColumnName("employee_id");
            e.Property(x => x.DepartmentId).HasColumnName("department_id");
            e.Property(x => x.VerifiedById).HasColumnName("verified_by");
            e.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(25).IsRequired();
            e.Property(x => x.UnreturnedAssetsCount).HasColumnName("unreturned_assets_count");
            e.Property(x => x.UnsettledCompensationAmount).HasColumnName("unsettled_compensation_amount").HasPrecision(16, 4);
            e.Property(x => x.Remarks).HasColumnName("remarks").HasMaxLength(500);
            e.Property(x => x.ClearedAt).HasColumnName("cleared_at");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasIndex(x => x.ClearanceNumber).IsUnique();
            e.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Department).WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.VerifiedBy).WithMany().HasForeignKey(x => x.VerifiedById).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AssetValuation>(e =>
        {
            e.ToTable("asset_valuations");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.AssetId).HasColumnName("asset_id");
            e.Property(x => x.ValuationDate).HasColumnName("valuation_date");
            e.Property(x => x.ValuationMethod).HasColumnName("valuation_method").HasMaxLength(50).IsRequired();
            e.Property(x => x.PreviousValue).HasColumnName("previous_value").HasPrecision(16, 4);
            e.Property(x => x.AssessedValue).HasColumnName("assessed_value").HasPrecision(16, 4);
            e.Property(x => x.ValuedById).HasColumnName("valued_by");
            e.Property(x => x.Notes).HasColumnName("notes").HasMaxLength(500);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.HasOne(x => x.Asset).WithMany().HasForeignKey(x => x.AssetId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ValuedBy).WithMany().HasForeignKey(x => x.ValuedById).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TechnicalInspection>(e =>
        {
            e.ToTable("technical_inspections");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.InspectionNumber).HasColumnName("inspection_number").HasMaxLength(60).IsRequired();
            e.Property(x => x.InspectionType).HasColumnName("inspection_type").HasConversion<string>().HasMaxLength(30).IsRequired();
            e.Property(x => x.PurchaseRequisitionId).HasColumnName("purchase_requisition_id");
            e.Property(x => x.GoodsReceivingVoucherId).HasColumnName("goods_receiving_voucher_id");
            e.Property(x => x.ItemId).HasColumnName("item_id");
            e.Property(x => x.AssetId).HasColumnName("asset_id");
            e.Property(x => x.InspectedById).HasColumnName("inspected_by");
            e.Property(x => x.InspectionDate).HasColumnName("inspection_date");
            e.Property(x => x.SpecificationVerified).HasColumnName("specification_verified");
            e.Property(x => x.QualityPassed).HasColumnName("quality_passed");
            e.Property(x => x.Repairable).HasColumnName("repairable");
            e.Property(x => x.Outcome).HasColumnName("outcome").HasConversion<string>().HasMaxLength(35).IsRequired();
            e.Property(x => x.TechnicalReport).HasColumnName("technical_report").HasMaxLength(2000).IsRequired();
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasIndex(x => x.InspectionNumber).IsUnique();
            e.HasOne(x => x.PurchaseRequisition).WithMany().HasForeignKey(x => x.PurchaseRequisitionId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.GoodsReceivingVoucher).WithMany().HasForeignKey(x => x.GoodsReceivingVoucherId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Item).WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Asset).WithMany().HasForeignKey(x => x.AssetId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.InspectedBy).WithMany().HasForeignKey(x => x.InspectedById).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<DisposalRequest>(e =>
        {
            e.ToTable("disposal_requests");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.DisposalNumber).HasColumnName("disposal_number").HasMaxLength(60).IsRequired();
            e.Property(x => x.AssetId).HasColumnName("asset_id");
            e.Property(x => x.TechnicalInspectionId).HasColumnName("technical_inspection_id");
            e.Property(x => x.RequestedById).HasColumnName("requested_by");
            e.Property(x => x.RecommendedById).HasColumnName("recommended_by");
            e.Property(x => x.RecommendedAction).HasColumnName("recommended_action").HasConversion<string>().HasMaxLength(30).IsRequired();
            e.Property(x => x.TechnicalReportSummary).HasColumnName("technical_report_summary").HasMaxLength(2000);
            e.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(30).IsRequired();
            e.Property(x => x.DecidedById).HasColumnName("decided_by");
            e.Property(x => x.DecisionComment).HasColumnName("decision_comment").HasMaxLength(1000);
            e.Property(x => x.DecidedAt).HasColumnName("decided_at");
            e.Property(x => x.ExecutedAt).HasColumnName("executed_at");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasIndex(x => x.DisposalNumber).IsUnique();
            e.HasOne(x => x.Asset).WithMany().HasForeignKey(x => x.AssetId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.TechnicalInspection).WithMany().HasForeignKey(x => x.TechnicalInspectionId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.RequestedBy).WithMany().HasForeignKey(x => x.RequestedById).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.RecommendedBy).WithMany().HasForeignKey(x => x.RecommendedById).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.DecidedBy).WithMany().HasForeignKey(x => x.DecidedById).OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureWorkflowConfig(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<WorkflowStepConfig>(e =>
        {
            e.ToTable("workflow_step_configs");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.WorkflowType).HasColumnName("workflow_type").HasMaxLength(40).IsRequired();
            e.Property(x => x.StepKey).HasColumnName("step_key").HasMaxLength(60).IsRequired();
            e.Property(x => x.StepName).HasColumnName("step_name").HasMaxLength(150).IsRequired();
            e.Property(x => x.StepOrder).HasColumnName("step_order");
            e.Property(x => x.AssignedRole).HasColumnName("assigned_role").HasConversion<string>().HasMaxLength(30).IsRequired();
            e.Property(x => x.Enabled).HasColumnName("enabled");
            e.Property(x => x.CanReject).HasColumnName("can_reject");
            e.Property(x => x.RequiresComment).HasColumnName("requires_comment");
            e.Property(x => x.HasAvailabilityBranch).HasColumnName("has_availability_branch");
            e.Property(x => x.YesNextStepKey).HasColumnName("yes_next_step_key").HasMaxLength(60);
            e.Property(x => x.NoNextStepKey).HasColumnName("no_next_step_key").HasMaxLength(60);
            e.Property(x => x.UpdatedById).HasColumnName("updated_by");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasIndex(x => new { x.WorkflowType, x.StepKey }).IsUnique();
            e.HasIndex(x => new { x.WorkflowType, x.StepOrder });
            e.HasOne(x => x.UpdatedBy).WithMany().HasForeignKey(x => x.UpdatedById).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
