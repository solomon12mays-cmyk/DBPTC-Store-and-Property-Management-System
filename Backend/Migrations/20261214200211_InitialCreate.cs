using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace DbptcSpms.Api.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "departments",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    staff_count = table.Column<int>(type: "integer", nullable: false),
                    active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_departments", x => x.id);
                    table.CheckConstraint("chk_departments_staff_count", "staff_count >= 0");
                });

            migrationBuilder.CreateTable(
                name: "item_categories",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    item_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_item_categories", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "streams",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    department_id = table.Column<long>(type: "bigint", nullable: false),
                    code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_streams", x => x.id);
                    table.ForeignKey(
                        name: "FK_streams_departments_department_id",
                        column: x => x.department_id,
                        principalTable: "departments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "items",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    category_id = table.Column<long>(type: "bigint", nullable: false),
                    item_code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    unit_of_measure = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    item_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    reorder_level = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: false),
                    standard_unit_cost = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: true),
                    depreciation_rate = table.Column<decimal>(type: "numeric(7,4)", precision: 7, scale: 4, nullable: true),
                    useful_life_years = table.Column<int>(type: "integer", nullable: true),
                    active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_items", x => x.id);
                    table.ForeignKey(
                        name: "FK_items_item_categories_category_id",
                        column: x => x.category_id,
                        principalTable: "item_categories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    username = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    email = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    password_hash = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    full_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    father_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    role = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    department_id = table.Column<long>(type: "bigint", nullable: true),
                    stream_id = table.Column<long>(type: "bigint", nullable: true),
                    active = table.Column<bool>(type: "boolean", nullable: false),
                    password_changed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    failed_login_attempts = table.Column<int>(type: "integer", nullable: false),
                    is_locked = table.Column<bool>(type: "boolean", nullable: false),
                    locked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    must_change_password = table.Column<bool>(type: "boolean", nullable: false),
                    temp_password_expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_users", x => x.id);
                    table.ForeignKey(
                        name: "FK_users_departments_department_id",
                        column: x => x.department_id,
                        principalTable: "departments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_users_streams_stream_id",
                        column: x => x.stream_id,
                        principalTable: "streams",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "audit_logs",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    actor_id = table.Column<long>(type: "bigint", nullable: true),
                    actor_username = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    actor_role = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    action = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    entity_type = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    entity_id = table.Column<long>(type: "bigint", nullable: true),
                    details_json = table.Column<string>(type: "text", nullable: true),
                    ip_address = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_audit_logs", x => x.id);
                    table.ForeignKey(
                        name: "FK_audit_logs_users_actor_id",
                        column: x => x.actor_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "consumable_allocation_standards",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    item_id = table.Column<long>(type: "bigint", nullable: false),
                    quantity_per_staff = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: false),
                    effective_from = table.Column<DateOnly>(type: "date", nullable: false),
                    effective_to = table.Column<DateOnly>(type: "date", nullable: true),
                    active = table.Column<bool>(type: "boolean", nullable: false),
                    configured_by = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_consumable_allocation_standards", x => x.id);
                    table.ForeignKey(
                        name: "FK_consumable_allocation_standards_items_item_id",
                        column: x => x.item_id,
                        principalTable: "items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_consumable_allocation_standards_users_configured_by",
                        column: x => x.configured_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "employee_clearances",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    clearance_number = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    employee_id = table.Column<long>(type: "bigint", nullable: false),
                    department_id = table.Column<long>(type: "bigint", nullable: true),
                    verified_by = table.Column<long>(type: "bigint", nullable: false),
                    status = table.Column<string>(type: "character varying(25)", maxLength: 25, nullable: false),
                    unreturned_assets_count = table.Column<int>(type: "integer", nullable: false),
                    unsettled_compensation_amount = table.Column<decimal>(type: "numeric(16,4)", precision: 16, scale: 4, nullable: false),
                    remarks = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    cleared_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_employee_clearances", x => x.id);
                    table.ForeignKey(
                        name: "FK_employee_clearances_departments_department_id",
                        column: x => x.department_id,
                        principalTable: "departments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_employee_clearances_users_employee_id",
                        column: x => x.employee_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_employee_clearances_users_verified_by",
                        column: x => x.verified_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "monthly_consumable_plans",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    plan_code = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    plan_year = table.Column<int>(type: "integer", nullable: false),
                    plan_month = table.Column<int>(type: "integer", nullable: false),
                    department_id = table.Column<long>(type: "bigint", nullable: false),
                    staff_count_snapshot = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    generated_by = table.Column<long>(type: "bigint", nullable: false),
                    authorized_by = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_monthly_consumable_plans", x => x.id);
                    table.ForeignKey(
                        name: "FK_monthly_consumable_plans_departments_department_id",
                        column: x => x.department_id,
                        principalTable: "departments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_monthly_consumable_plans_users_authorized_by",
                        column: x => x.authorized_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_monthly_consumable_plans_users_generated_by",
                        column: x => x.generated_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "notifications",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    recipient_id = table.Column<long>(type: "bigint", nullable: false),
                    title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    message = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    notification_type = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    reference_type = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    reference_id = table.Column<long>(type: "bigint", nullable: true),
                    is_read = table.Column<bool>(type: "boolean", nullable: false),
                    read_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_notifications", x => x.id);
                    table.ForeignKey(
                        name: "FK_notifications_users_recipient_id",
                        column: x => x.recipient_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "password_reset_requests",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<long>(type: "bigint", nullable: true),
                    requested_username = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    requested_role = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    father_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    status = table.Column<string>(type: "character varying(25)", maxLength: 25, nullable: false),
                    reviewed_by = table.Column<long>(type: "bigint", nullable: true),
                    review_comment = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    temp_password_expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    reviewed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_password_reset_requests", x => x.id);
                    table.ForeignKey(
                        name: "FK_password_reset_requests_users_reviewed_by",
                        column: x => x.reviewed_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_password_reset_requests_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "requisitions",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    requisition_number = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    requisition_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    department_id = table.Column<long>(type: "bigint", nullable: false),
                    stream_id = table.Column<long>(type: "bigint", nullable: true),
                    requested_by = table.Column<long>(type: "bigint", nullable: false),
                    parent_consolidated_id = table.Column<long>(type: "bigint", nullable: true),
                    is_consolidated = table.Column<bool>(type: "boolean", nullable: false),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    purpose = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    needed_by_date = table.Column<DateOnly>(type: "date", nullable: true),
                    submitted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    finance_verification_requested_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    store_verification_responded_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    store_verification_note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_requisitions", x => x.id);
                    table.ForeignKey(
                        name: "FK_requisitions_departments_department_id",
                        column: x => x.department_id,
                        principalTable: "departments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_requisitions_requisitions_parent_consolidated_id",
                        column: x => x.parent_consolidated_id,
                        principalTable: "requisitions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_requisitions_streams_stream_id",
                        column: x => x.stream_id,
                        principalTable: "streams",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_requisitions_users_requested_by",
                        column: x => x.requested_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "revoked_tokens",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    token_jti = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    revoked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_revoked_tokens", x => x.id);
                    table.ForeignKey(
                        name: "FK_revoked_tokens_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "security_settings",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    password_expiry_days = table.Column<int>(type: "integer", nullable: false),
                    max_login_attempts = table.Column<int>(type: "integer", nullable: false),
                    min_rejection_word_count = table.Column<int>(type: "integer", nullable: false),
                    temp_password_validity_hours = table.Column<int>(type: "integer", nullable: false),
                    updated_by = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_security_settings", x => x.id);
                    table.CheckConstraint("chk_security_settings_positive", "password_expiry_days > 0 AND max_login_attempts > 0 AND min_rejection_word_count >= 1 AND temp_password_validity_hours > 0");
                    table.ForeignKey(
                        name: "FK_security_settings_users_updated_by",
                        column: x => x.updated_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "shelves",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    shelf_code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    location = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    capacity = table.Column<int>(type: "integer", nullable: true),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    created_by = table.Column<long>(type: "bigint", nullable: false),
                    reviewed_by = table.Column<long>(type: "bigint", nullable: true),
                    review_comment = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    submitted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    reviewed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    activated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_shelves", x => x.id);
                    table.CheckConstraint("chk_shelves_active_requires_activation", "status <> 'ACTIVE' OR activated_at IS NOT NULL");
                    table.CheckConstraint("chk_shelves_approved_requires_reviewer", "status NOT IN ('APPROVED', 'ACTIVE') OR (reviewed_by IS NOT NULL AND reviewed_at IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_shelves_users_created_by",
                        column: x => x.created_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_shelves_users_reviewed_by",
                        column: x => x.reviewed_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "stock_record_card_entries",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    item_id = table.Column<long>(type: "bigint", nullable: false),
                    transaction_date = table.Column<DateOnly>(type: "date", nullable: false),
                    reference_type = table.Column<string>(type: "character varying(35)", maxLength: 35, nullable: false),
                    reference_id = table.Column<long>(type: "bigint", nullable: false),
                    voucher_number = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    quantity_in = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: false),
                    quantity_out = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: false),
                    unit_cost = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: false),
                    total_cost = table.Column<decimal>(type: "numeric(16,4)", precision: 16, scale: 4, nullable: false),
                    balance_quantity = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: false),
                    balance_value = table.Column<decimal>(type: "numeric(16,4)", precision: 16, scale: 4, nullable: false),
                    recorded_by = table.Column<long>(type: "bigint", nullable: false),
                    remarks = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_stock_record_card_entries", x => x.id);
                    table.ForeignKey(
                        name: "FK_stock_record_card_entries_items_item_id",
                        column: x => x.item_id,
                        principalTable: "items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_stock_record_card_entries_users_recorded_by",
                        column: x => x.recorded_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "stock_taking_sessions",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    session_code = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    fiscal_year = table.Column<int>(type: "integer", nullable: false),
                    scheduled_date = table.Column<DateOnly>(type: "date", nullable: false),
                    completed_date = table.Column<DateOnly>(type: "date", nullable: true),
                    conducted_by = table.Column<long>(type: "bigint", nullable: false),
                    verified_by = table.Column<long>(type: "bigint", nullable: true),
                    status = table.Column<string>(type: "character varying(25)", maxLength: 25, nullable: false),
                    remarks = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_stock_taking_sessions", x => x.id);
                    table.ForeignKey(
                        name: "FK_stock_taking_sessions_users_conducted_by",
                        column: x => x.conducted_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_stock_taking_sessions_users_verified_by",
                        column: x => x.verified_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "goods_issuing_vouchers",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    voucher_number = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    requisition_id = table.Column<long>(type: "bigint", nullable: false),
                    issued_to_user_id = table.Column<long>(type: "bigint", nullable: false),
                    department_id = table.Column<long>(type: "bigint", nullable: false),
                    issued_by = table.Column<long>(type: "bigint", nullable: false),
                    authorized_by = table.Column<long>(type: "bigint", nullable: false),
                    issue_date = table.Column<DateOnly>(type: "date", nullable: false),
                    is_partial = table.Column<bool>(type: "boolean", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    remarks = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_goods_issuing_vouchers", x => x.id);
                    table.ForeignKey(
                        name: "FK_goods_issuing_vouchers_departments_department_id",
                        column: x => x.department_id,
                        principalTable: "departments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_goods_issuing_vouchers_requisitions_requisition_id",
                        column: x => x.requisition_id,
                        principalTable: "requisitions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_goods_issuing_vouchers_users_authorized_by",
                        column: x => x.authorized_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_goods_issuing_vouchers_users_issued_by",
                        column: x => x.issued_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_goods_issuing_vouchers_users_issued_to_user_id",
                        column: x => x.issued_to_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "monthly_consumable_plan_items",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    plan_id = table.Column<long>(type: "bigint", nullable: false),
                    item_id = table.Column<long>(type: "bigint", nullable: false),
                    allocation_per_person = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: false),
                    calculated_quantity = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: false),
                    approved_quantity = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: true),
                    issued_quantity = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: false),
                    linked_requisition_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_monthly_consumable_plan_items", x => x.id);
                    table.ForeignKey(
                        name: "FK_monthly_consumable_plan_items_items_item_id",
                        column: x => x.item_id,
                        principalTable: "items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_monthly_consumable_plan_items_monthly_consumable_plans_plan~",
                        column: x => x.plan_id,
                        principalTable: "monthly_consumable_plans",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_monthly_consumable_plan_items_requisitions_linked_requisiti~",
                        column: x => x.linked_requisition_id,
                        principalTable: "requisitions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "purchase_requisitions",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    purchase_number = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    source_requisition_id = table.Column<long>(type: "bigint", nullable: true),
                    prepared_by = table.Column<long>(type: "bigint", nullable: false),
                    approved_by = table.Column<long>(type: "bigint", nullable: true),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    justification = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    estimated_total = table.Column<decimal>(type: "numeric(16,4)", precision: 16, scale: 4, nullable: false),
                    decision_comment = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    procurement_doc_reference = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    procurement_notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    budget_source = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    budget_authorized_by = table.Column<long>(type: "bigint", nullable: true),
                    budget_authorized_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    submitted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    decided_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_purchase_requisitions", x => x.id);
                    table.ForeignKey(
                        name: "FK_purchase_requisitions_requisitions_source_requisition_id",
                        column: x => x.source_requisition_id,
                        principalTable: "requisitions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_purchase_requisitions_users_approved_by",
                        column: x => x.approved_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_purchase_requisitions_users_budget_authorized_by",
                        column: x => x.budget_authorized_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_purchase_requisitions_users_prepared_by",
                        column: x => x.prepared_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "requisition_approvals",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    requisition_id = table.Column<long>(type: "bigint", nullable: false),
                    stage = table.Column<string>(type: "character varying(35)", maxLength: 35, nullable: false),
                    decision = table.Column<string>(type: "character varying(25)", maxLength: 25, nullable: false),
                    actor_id = table.Column<long>(type: "bigint", nullable: false),
                    actor_role = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    comment = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    decided_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_requisition_approvals", x => x.id);
                    table.ForeignKey(
                        name: "FK_requisition_approvals_requisitions_requisition_id",
                        column: x => x.requisition_id,
                        principalTable: "requisitions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_requisition_approvals_users_actor_id",
                        column: x => x.actor_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "requisition_items",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    requisition_id = table.Column<long>(type: "bigint", nullable: false),
                    item_id = table.Column<long>(type: "bigint", nullable: false),
                    requested_quantity = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: false),
                    approved_quantity = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: true),
                    issued_quantity = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: false),
                    outstanding_quantity = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: false),
                    availability_status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    remarks = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_requisition_items", x => x.id);
                    table.ForeignKey(
                        name: "FK_requisition_items_items_item_id",
                        column: x => x.item_id,
                        principalTable: "items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_requisition_items_requisitions_requisition_id",
                        column: x => x.requisition_id,
                        principalTable: "requisitions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "bin_card_entries",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    item_id = table.Column<long>(type: "bigint", nullable: false),
                    shelf_id = table.Column<long>(type: "bigint", nullable: false),
                    transaction_date = table.Column<DateOnly>(type: "date", nullable: false),
                    reference_type = table.Column<string>(type: "character varying(35)", maxLength: 35, nullable: false),
                    reference_id = table.Column<long>(type: "bigint", nullable: false),
                    voucher_number = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    quantity_in = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: false),
                    quantity_out = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: false),
                    balance_after = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: false),
                    recorded_by = table.Column<long>(type: "bigint", nullable: false),
                    remarks = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bin_card_entries", x => x.id);
                    table.ForeignKey(
                        name: "FK_bin_card_entries_items_item_id",
                        column: x => x.item_id,
                        principalTable: "items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_bin_card_entries_shelves_shelf_id",
                        column: x => x.shelf_id,
                        principalTable: "shelves",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_bin_card_entries_users_recorded_by",
                        column: x => x.recorded_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "inventory_stocks",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    item_id = table.Column<long>(type: "bigint", nullable: false),
                    shelf_id = table.Column<long>(type: "bigint", nullable: false),
                    quantity_on_hand = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: false),
                    reserved_quantity = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: false),
                    last_received_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    last_issued_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    version = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_inventory_stocks", x => x.id);
                    table.CheckConstraint("chk_inventory_qty_non_negative", "quantity_on_hand >= 0 AND reserved_quantity >= 0");
                    table.CheckConstraint("chk_inventory_reserved_lte_on_hand", "reserved_quantity <= quantity_on_hand");
                    table.ForeignKey(
                        name: "FK_inventory_stocks_items_item_id",
                        column: x => x.item_id,
                        principalTable: "items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_inventory_stocks_shelves_shelf_id",
                        column: x => x.shelf_id,
                        principalTable: "shelves",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "shelf_approval_history",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    shelf_id = table.Column<long>(type: "bigint", nullable: false),
                    from_status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    to_status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    action = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    actor_id = table.Column<long>(type: "bigint", nullable: false),
                    comment = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_shelf_approval_history", x => x.id);
                    table.ForeignKey(
                        name: "FK_shelf_approval_history_shelves_shelf_id",
                        column: x => x.shelf_id,
                        principalTable: "shelves",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_shelf_approval_history_users_actor_id",
                        column: x => x.actor_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "stock_taking_items",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    session_id = table.Column<long>(type: "bigint", nullable: false),
                    item_id = table.Column<long>(type: "bigint", nullable: false),
                    shelf_id = table.Column<long>(type: "bigint", nullable: false),
                    system_quantity = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: false),
                    counted_quantity = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: false),
                    variance = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: false),
                    remarks = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_stock_taking_items", x => x.id);
                    table.ForeignKey(
                        name: "FK_stock_taking_items_items_item_id",
                        column: x => x.item_id,
                        principalTable: "items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_stock_taking_items_shelves_shelf_id",
                        column: x => x.shelf_id,
                        principalTable: "shelves",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_stock_taking_items_stock_taking_sessions_session_id",
                        column: x => x.session_id,
                        principalTable: "stock_taking_sessions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "goods_receiving_vouchers",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    voucher_number = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    purchase_requisition_id = table.Column<long>(type: "bigint", nullable: true),
                    supplier_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    invoice_number = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    delivery_note_number = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    received_date = table.Column<DateOnly>(type: "date", nullable: false),
                    received_by = table.Column<long>(type: "bigint", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    total_amount = table.Column<decimal>(type: "numeric(16,4)", precision: 16, scale: 4, nullable: false),
                    remarks = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_goods_receiving_vouchers", x => x.id);
                    table.ForeignKey(
                        name: "FK_goods_receiving_vouchers_purchase_requisitions_purchase_req~",
                        column: x => x.purchase_requisition_id,
                        principalTable: "purchase_requisitions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_goods_receiving_vouchers_users_received_by",
                        column: x => x.received_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "purchase_requisition_items",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    purchase_requisition_id = table.Column<long>(type: "bigint", nullable: false),
                    item_id = table.Column<long>(type: "bigint", nullable: false),
                    requested_quantity = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: false),
                    received_quantity = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: false),
                    estimated_unit_cost = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: false),
                    specifications = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_purchase_requisition_items", x => x.id);
                    table.ForeignKey(
                        name: "FK_purchase_requisition_items_items_item_id",
                        column: x => x.item_id,
                        principalTable: "items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_purchase_requisition_items_purchase_requisitions_purchase_r~",
                        column: x => x.purchase_requisition_id,
                        principalTable: "purchase_requisitions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "goods_issuing_items",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    voucher_id = table.Column<long>(type: "bigint", nullable: false),
                    requisition_item_id = table.Column<long>(type: "bigint", nullable: false),
                    item_id = table.Column<long>(type: "bigint", nullable: false),
                    shelf_id = table.Column<long>(type: "bigint", nullable: false),
                    quantity_issued = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: false),
                    unit_cost = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: false),
                    total_cost = table.Column<decimal>(type: "numeric(16,4)", precision: 16, scale: 4, nullable: false),
                    remarks = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_goods_issuing_items", x => x.id);
                    table.ForeignKey(
                        name: "FK_goods_issuing_items_goods_issuing_vouchers_voucher_id",
                        column: x => x.voucher_id,
                        principalTable: "goods_issuing_vouchers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_goods_issuing_items_items_item_id",
                        column: x => x.item_id,
                        principalTable: "items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_goods_issuing_items_requisition_items_requisition_item_id",
                        column: x => x.requisition_item_id,
                        principalTable: "requisition_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_goods_issuing_items_shelves_shelf_id",
                        column: x => x.shelf_id,
                        principalTable: "shelves",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "goods_receiving_items",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    voucher_id = table.Column<long>(type: "bigint", nullable: false),
                    item_id = table.Column<long>(type: "bigint", nullable: false),
                    shelf_id = table.Column<long>(type: "bigint", nullable: false),
                    quantity_received = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: false),
                    unit_cost = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: false),
                    total_cost = table.Column<decimal>(type: "numeric(16,4)", precision: 16, scale: 4, nullable: false),
                    batch_number = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    expiry_date = table.Column<DateOnly>(type: "date", nullable: true),
                    remarks = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_goods_receiving_items", x => x.id);
                    table.ForeignKey(
                        name: "FK_goods_receiving_items_goods_receiving_vouchers_voucher_id",
                        column: x => x.voucher_id,
                        principalTable: "goods_receiving_vouchers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_goods_receiving_items_items_item_id",
                        column: x => x.item_id,
                        principalTable: "items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_goods_receiving_items_shelves_shelf_id",
                        column: x => x.shelf_id,
                        principalTable: "shelves",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assets",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    asset_tag = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    serial_number = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    item_id = table.Column<long>(type: "bigint", nullable: false),
                    receiving_item_id = table.Column<long>(type: "bigint", nullable: true),
                    shelf_id = table.Column<long>(type: "bigint", nullable: true),
                    current_holder_id = table.Column<long>(type: "bigint", nullable: true),
                    current_department_id = table.Column<long>(type: "bigint", nullable: true),
                    current_stream_id = table.Column<long>(type: "bigint", nullable: true),
                    acquisition_date = table.Column<DateOnly>(type: "date", nullable: false),
                    acquisition_cost = table.Column<decimal>(type: "numeric(16,4)", precision: 16, scale: 4, nullable: false),
                    salvage_value = table.Column<decimal>(type: "numeric(16,4)", precision: 16, scale: 4, nullable: false),
                    useful_life_years = table.Column<int>(type: "integer", nullable: true),
                    condition = table.Column<string>(type: "character varying(25)", maxLength: 25, nullable: false),
                    status = table.Column<string>(type: "character varying(25)", maxLength: 25, nullable: false),
                    notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assets", x => x.id);
                    table.ForeignKey(
                        name: "FK_assets_departments_current_department_id",
                        column: x => x.current_department_id,
                        principalTable: "departments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assets_goods_receiving_items_receiving_item_id",
                        column: x => x.receiving_item_id,
                        principalTable: "goods_receiving_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assets_items_item_id",
                        column: x => x.item_id,
                        principalTable: "items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assets_shelves_shelf_id",
                        column: x => x.shelf_id,
                        principalTable: "shelves",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assets_streams_current_stream_id",
                        column: x => x.current_stream_id,
                        principalTable: "streams",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assets_users_current_holder_id",
                        column: x => x.current_holder_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "asset_assignments",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    asset_id = table.Column<long>(type: "bigint", nullable: false),
                    assigned_to_user_id = table.Column<long>(type: "bigint", nullable: false),
                    department_id = table.Column<long>(type: "bigint", nullable: false),
                    stream_id = table.Column<long>(type: "bigint", nullable: true),
                    assigned_by = table.Column<long>(type: "bigint", nullable: false),
                    issuing_voucher_id = table.Column<long>(type: "bigint", nullable: true),
                    assigned_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expected_return_date = table.Column<DateOnly>(type: "date", nullable: true),
                    released_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    active = table.Column<bool>(type: "boolean", nullable: false),
                    notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_asset_assignments", x => x.id);
                    table.ForeignKey(
                        name: "FK_asset_assignments_assets_asset_id",
                        column: x => x.asset_id,
                        principalTable: "assets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_asset_assignments_departments_department_id",
                        column: x => x.department_id,
                        principalTable: "departments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_asset_assignments_goods_issuing_vouchers_issuing_voucher_id",
                        column: x => x.issuing_voucher_id,
                        principalTable: "goods_issuing_vouchers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_asset_assignments_streams_stream_id",
                        column: x => x.stream_id,
                        principalTable: "streams",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_asset_assignments_users_assigned_by",
                        column: x => x.assigned_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_asset_assignments_users_assigned_to_user_id",
                        column: x => x.assigned_to_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "asset_returns",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    asset_id = table.Column<long>(type: "bigint", nullable: false),
                    returned_by = table.Column<long>(type: "bigint", nullable: false),
                    received_by = table.Column<long>(type: "bigint", nullable: false),
                    return_date = table.Column<DateOnly>(type: "date", nullable: false),
                    return_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    inspection_status = table.Column<string>(type: "character varying(25)", maxLength: 25, nullable: false),
                    inspected_by = table.Column<long>(type: "bigint", nullable: true),
                    inspected_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    inspected_condition = table.Column<string>(type: "character varying(25)", maxLength: 25, nullable: true),
                    inspection_remarks = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    compensation_required = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_asset_returns", x => x.id);
                    table.ForeignKey(
                        name: "FK_asset_returns_assets_asset_id",
                        column: x => x.asset_id,
                        principalTable: "assets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_asset_returns_users_inspected_by",
                        column: x => x.inspected_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_asset_returns_users_received_by",
                        column: x => x.received_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_asset_returns_users_returned_by",
                        column: x => x.returned_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "asset_transfers",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    asset_id = table.Column<long>(type: "bigint", nullable: false),
                    from_user_id = table.Column<long>(type: "bigint", nullable: true),
                    from_department_id = table.Column<long>(type: "bigint", nullable: true),
                    to_user_id = table.Column<long>(type: "bigint", nullable: false),
                    to_department_id = table.Column<long>(type: "bigint", nullable: false),
                    to_stream_id = table.Column<long>(type: "bigint", nullable: true),
                    transferred_by = table.Column<long>(type: "bigint", nullable: false),
                    transfer_date = table.Column<DateOnly>(type: "date", nullable: false),
                    condition_at_transfer = table.Column<string>(type: "character varying(25)", maxLength: 25, nullable: false),
                    reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_asset_transfers", x => x.id);
                    table.ForeignKey(
                        name: "FK_asset_transfers_assets_asset_id",
                        column: x => x.asset_id,
                        principalTable: "assets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_asset_transfers_departments_from_department_id",
                        column: x => x.from_department_id,
                        principalTable: "departments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_asset_transfers_departments_to_department_id",
                        column: x => x.to_department_id,
                        principalTable: "departments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_asset_transfers_streams_to_stream_id",
                        column: x => x.to_stream_id,
                        principalTable: "streams",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_asset_transfers_users_from_user_id",
                        column: x => x.from_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_asset_transfers_users_to_user_id",
                        column: x => x.to_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_asset_transfers_users_transferred_by",
                        column: x => x.transferred_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "asset_valuations",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    asset_id = table.Column<long>(type: "bigint", nullable: false),
                    valuation_date = table.Column<DateOnly>(type: "date", nullable: false),
                    valuation_method = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    previous_value = table.Column<decimal>(type: "numeric(16,4)", precision: 16, scale: 4, nullable: false),
                    assessed_value = table.Column<decimal>(type: "numeric(16,4)", precision: 16, scale: 4, nullable: false),
                    valued_by = table.Column<long>(type: "bigint", nullable: false),
                    notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_asset_valuations", x => x.id);
                    table.ForeignKey(
                        name: "FK_asset_valuations_assets_asset_id",
                        column: x => x.asset_id,
                        principalTable: "assets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_asset_valuations_users_valued_by",
                        column: x => x.valued_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "depreciation_records",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    asset_id = table.Column<long>(type: "bigint", nullable: false),
                    fiscal_year = table.Column<int>(type: "integer", nullable: false),
                    period_start = table.Column<DateOnly>(type: "date", nullable: false),
                    period_end = table.Column<DateOnly>(type: "date", nullable: false),
                    method = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    opening_value = table.Column<decimal>(type: "numeric(16,4)", precision: 16, scale: 4, nullable: false),
                    depreciation_amount = table.Column<decimal>(type: "numeric(16,4)", precision: 16, scale: 4, nullable: false),
                    accumulated_depreciation = table.Column<decimal>(type: "numeric(16,4)", precision: 16, scale: 4, nullable: false),
                    closing_book_value = table.Column<decimal>(type: "numeric(16,4)", precision: 16, scale: 4, nullable: false),
                    recorded_by = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_depreciation_records", x => x.id);
                    table.ForeignKey(
                        name: "FK_depreciation_records_assets_asset_id",
                        column: x => x.asset_id,
                        principalTable: "assets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_depreciation_records_users_recorded_by",
                        column: x => x.recorded_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "property_condition_reports",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    asset_id = table.Column<long>(type: "bigint", nullable: false),
                    reported_by = table.Column<long>(type: "bigint", nullable: false),
                    reported_condition = table.Column<string>(type: "character varying(25)", maxLength: 25, nullable: false),
                    description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    evidence_reference = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    status = table.Column<string>(type: "character varying(25)", maxLength: 25, nullable: false),
                    reviewed_by = table.Column<long>(type: "bigint", nullable: true),
                    reported_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_property_condition_reports", x => x.id);
                    table.ForeignKey(
                        name: "FK_property_condition_reports_assets_asset_id",
                        column: x => x.asset_id,
                        principalTable: "assets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_property_condition_reports_users_reported_by",
                        column: x => x.reported_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_property_condition_reports_users_reviewed_by",
                        column: x => x.reviewed_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "technical_inspections",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    inspection_number = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    inspection_type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    purchase_requisition_id = table.Column<long>(type: "bigint", nullable: true),
                    goods_receiving_voucher_id = table.Column<long>(type: "bigint", nullable: true),
                    item_id = table.Column<long>(type: "bigint", nullable: true),
                    asset_id = table.Column<long>(type: "bigint", nullable: true),
                    inspected_by = table.Column<long>(type: "bigint", nullable: false),
                    inspection_date = table.Column<DateOnly>(type: "date", nullable: false),
                    specification_verified = table.Column<bool>(type: "boolean", nullable: true),
                    quality_passed = table.Column<bool>(type: "boolean", nullable: true),
                    repairable = table.Column<bool>(type: "boolean", nullable: true),
                    outcome = table.Column<string>(type: "character varying(35)", maxLength: 35, nullable: false),
                    technical_report = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_technical_inspections", x => x.id);
                    table.ForeignKey(
                        name: "FK_technical_inspections_assets_asset_id",
                        column: x => x.asset_id,
                        principalTable: "assets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_technical_inspections_goods_receiving_vouchers_goods_receiv~",
                        column: x => x.goods_receiving_voucher_id,
                        principalTable: "goods_receiving_vouchers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_technical_inspections_items_item_id",
                        column: x => x.item_id,
                        principalTable: "items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_technical_inspections_purchase_requisitions_purchase_requis~",
                        column: x => x.purchase_requisition_id,
                        principalTable: "purchase_requisitions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_technical_inspections_users_inspected_by",
                        column: x => x.inspected_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "workshop_transactions",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    transaction_number = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    department_id = table.Column<long>(type: "bigint", nullable: false),
                    stream_id = table.Column<long>(type: "bigint", nullable: true),
                    shop_assistant_id = table.Column<long>(type: "bigint", nullable: false),
                    borrower_type = table.Column<string>(type: "character varying(25)", maxLength: 25, nullable: false),
                    borrower_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    borrower_id_number = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    item_id = table.Column<long>(type: "bigint", nullable: false),
                    asset_id = table.Column<long>(type: "bigint", nullable: true),
                    quantity_requested = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: false),
                    quantity_issued = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: false),
                    quantity_returned = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: false),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    issued_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    expected_return_date = table.Column<DateOnly>(type: "date", nullable: true),
                    returned_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    damage_or_loss_reported = table.Column<bool>(type: "boolean", nullable: false),
                    damage_or_loss_notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    remarks = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_workshop_transactions", x => x.id);
                    table.CheckConstraint("chk_workshop_qtys", "quantity_requested > 0 AND quantity_issued >= 0 AND quantity_returned >= 0 AND quantity_returned <= quantity_issued");
                    table.ForeignKey(
                        name: "FK_workshop_transactions_assets_asset_id",
                        column: x => x.asset_id,
                        principalTable: "assets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_workshop_transactions_departments_department_id",
                        column: x => x.department_id,
                        principalTable: "departments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_workshop_transactions_items_item_id",
                        column: x => x.item_id,
                        principalTable: "items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_workshop_transactions_streams_stream_id",
                        column: x => x.stream_id,
                        principalTable: "streams",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_workshop_transactions_users_shop_assistant_id",
                        column: x => x.shop_assistant_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "compensation_records",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    asset_id = table.Column<long>(type: "bigint", nullable: false),
                    asset_return_id = table.Column<long>(type: "bigint", nullable: true),
                    responsible_user_id = table.Column<long>(type: "bigint", nullable: false),
                    reason = table.Column<string>(type: "character varying(25)", maxLength: 25, nullable: false),
                    assessed_amount = table.Column<decimal>(type: "numeric(16,4)", precision: 16, scale: 4, nullable: false),
                    paid_amount = table.Column<decimal>(type: "numeric(16,4)", precision: 16, scale: 4, nullable: false),
                    status = table.Column<string>(type: "character varying(25)", maxLength: 25, nullable: false),
                    recorded_by = table.Column<long>(type: "bigint", nullable: false),
                    notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compensation_records", x => x.id);
                    table.ForeignKey(
                        name: "FK_compensation_records_asset_returns_asset_return_id",
                        column: x => x.asset_return_id,
                        principalTable: "asset_returns",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_compensation_records_assets_asset_id",
                        column: x => x.asset_id,
                        principalTable: "assets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_compensation_records_users_recorded_by",
                        column: x => x.recorded_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_compensation_records_users_responsible_user_id",
                        column: x => x.responsible_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "asset_maintenance_records",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    asset_id = table.Column<long>(type: "bigint", nullable: false),
                    condition_report_id = table.Column<long>(type: "bigint", nullable: true),
                    maintenance_type = table.Column<string>(type: "character varying(25)", maxLength: 25, nullable: false),
                    description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    vendor_or_technician = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    cost = table.Column<decimal>(type: "numeric(16,4)", precision: 16, scale: 4, nullable: false),
                    scheduled_date = table.Column<DateOnly>(type: "date", nullable: true),
                    completed_date = table.Column<DateOnly>(type: "date", nullable: true),
                    status = table.Column<string>(type: "character varying(25)", maxLength: 25, nullable: false),
                    recorded_by = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_asset_maintenance_records", x => x.id);
                    table.ForeignKey(
                        name: "FK_asset_maintenance_records_assets_asset_id",
                        column: x => x.asset_id,
                        principalTable: "assets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_asset_maintenance_records_property_condition_reports_condit~",
                        column: x => x.condition_report_id,
                        principalTable: "property_condition_reports",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_asset_maintenance_records_users_recorded_by",
                        column: x => x.recorded_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "disposal_requests",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    disposal_number = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    asset_id = table.Column<long>(type: "bigint", nullable: false),
                    technical_inspection_id = table.Column<long>(type: "bigint", nullable: true),
                    requested_by = table.Column<long>(type: "bigint", nullable: false),
                    recommended_by = table.Column<long>(type: "bigint", nullable: true),
                    recommended_action = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    technical_report_summary = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    decided_by = table.Column<long>(type: "bigint", nullable: true),
                    decision_comment = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    decided_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    executed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_disposal_requests", x => x.id);
                    table.ForeignKey(
                        name: "FK_disposal_requests_assets_asset_id",
                        column: x => x.asset_id,
                        principalTable: "assets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_disposal_requests_technical_inspections_technical_inspectio~",
                        column: x => x.technical_inspection_id,
                        principalTable: "technical_inspections",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_disposal_requests_users_decided_by",
                        column: x => x.decided_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_disposal_requests_users_recommended_by",
                        column: x => x.recommended_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_disposal_requests_users_requested_by",
                        column: x => x.requested_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_asset_assignments_asset_id",
                table: "asset_assignments",
                column: "asset_id");

            migrationBuilder.CreateIndex(
                name: "IX_asset_assignments_assigned_by",
                table: "asset_assignments",
                column: "assigned_by");

            migrationBuilder.CreateIndex(
                name: "IX_asset_assignments_assigned_to_user_id",
                table: "asset_assignments",
                column: "assigned_to_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_asset_assignments_department_id",
                table: "asset_assignments",
                column: "department_id");

            migrationBuilder.CreateIndex(
                name: "IX_asset_assignments_issuing_voucher_id",
                table: "asset_assignments",
                column: "issuing_voucher_id");

            migrationBuilder.CreateIndex(
                name: "IX_asset_assignments_stream_id",
                table: "asset_assignments",
                column: "stream_id");

            migrationBuilder.CreateIndex(
                name: "IX_asset_maintenance_records_asset_id",
                table: "asset_maintenance_records",
                column: "asset_id");

            migrationBuilder.CreateIndex(
                name: "IX_asset_maintenance_records_condition_report_id",
                table: "asset_maintenance_records",
                column: "condition_report_id");

            migrationBuilder.CreateIndex(
                name: "IX_asset_maintenance_records_recorded_by",
                table: "asset_maintenance_records",
                column: "recorded_by");

            migrationBuilder.CreateIndex(
                name: "IX_asset_returns_asset_id",
                table: "asset_returns",
                column: "asset_id");

            migrationBuilder.CreateIndex(
                name: "IX_asset_returns_inspected_by",
                table: "asset_returns",
                column: "inspected_by");

            migrationBuilder.CreateIndex(
                name: "IX_asset_returns_received_by",
                table: "asset_returns",
                column: "received_by");

            migrationBuilder.CreateIndex(
                name: "IX_asset_returns_returned_by",
                table: "asset_returns",
                column: "returned_by");

            migrationBuilder.CreateIndex(
                name: "IX_asset_transfers_asset_id",
                table: "asset_transfers",
                column: "asset_id");

            migrationBuilder.CreateIndex(
                name: "IX_asset_transfers_from_department_id",
                table: "asset_transfers",
                column: "from_department_id");

            migrationBuilder.CreateIndex(
                name: "IX_asset_transfers_from_user_id",
                table: "asset_transfers",
                column: "from_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_asset_transfers_to_department_id",
                table: "asset_transfers",
                column: "to_department_id");

            migrationBuilder.CreateIndex(
                name: "IX_asset_transfers_to_stream_id",
                table: "asset_transfers",
                column: "to_stream_id");

            migrationBuilder.CreateIndex(
                name: "IX_asset_transfers_to_user_id",
                table: "asset_transfers",
                column: "to_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_asset_transfers_transferred_by",
                table: "asset_transfers",
                column: "transferred_by");

            migrationBuilder.CreateIndex(
                name: "IX_asset_valuations_asset_id",
                table: "asset_valuations",
                column: "asset_id");

            migrationBuilder.CreateIndex(
                name: "IX_asset_valuations_valued_by",
                table: "asset_valuations",
                column: "valued_by");

            migrationBuilder.CreateIndex(
                name: "IX_assets_asset_tag",
                table: "assets",
                column: "asset_tag",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_assets_current_department_id",
                table: "assets",
                column: "current_department_id");

            migrationBuilder.CreateIndex(
                name: "IX_assets_current_holder_id",
                table: "assets",
                column: "current_holder_id");

            migrationBuilder.CreateIndex(
                name: "IX_assets_current_stream_id",
                table: "assets",
                column: "current_stream_id");

            migrationBuilder.CreateIndex(
                name: "IX_assets_item_id",
                table: "assets",
                column: "item_id");

            migrationBuilder.CreateIndex(
                name: "IX_assets_receiving_item_id",
                table: "assets",
                column: "receiving_item_id");

            migrationBuilder.CreateIndex(
                name: "IX_assets_serial_number",
                table: "assets",
                column: "serial_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_assets_shelf_id",
                table: "assets",
                column: "shelf_id");

            migrationBuilder.CreateIndex(
                name: "IX_audit_logs_actor_id",
                table: "audit_logs",
                column: "actor_id");

            migrationBuilder.CreateIndex(
                name: "IX_bin_card_entries_item_id",
                table: "bin_card_entries",
                column: "item_id");

            migrationBuilder.CreateIndex(
                name: "IX_bin_card_entries_recorded_by",
                table: "bin_card_entries",
                column: "recorded_by");

            migrationBuilder.CreateIndex(
                name: "IX_bin_card_entries_shelf_id",
                table: "bin_card_entries",
                column: "shelf_id");

            migrationBuilder.CreateIndex(
                name: "IX_compensation_records_asset_id",
                table: "compensation_records",
                column: "asset_id");

            migrationBuilder.CreateIndex(
                name: "IX_compensation_records_asset_return_id",
                table: "compensation_records",
                column: "asset_return_id");

            migrationBuilder.CreateIndex(
                name: "IX_compensation_records_recorded_by",
                table: "compensation_records",
                column: "recorded_by");

            migrationBuilder.CreateIndex(
                name: "IX_compensation_records_responsible_user_id",
                table: "compensation_records",
                column: "responsible_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_consumable_allocation_standards_configured_by",
                table: "consumable_allocation_standards",
                column: "configured_by");

            migrationBuilder.CreateIndex(
                name: "IX_consumable_allocation_standards_item_id",
                table: "consumable_allocation_standards",
                column: "item_id");

            migrationBuilder.CreateIndex(
                name: "IX_departments_code",
                table: "departments",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_departments_name",
                table: "departments",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_depreciation_records_asset_id_fiscal_year_period_start_peri~",
                table: "depreciation_records",
                columns: new[] { "asset_id", "fiscal_year", "period_start", "period_end" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_depreciation_records_recorded_by",
                table: "depreciation_records",
                column: "recorded_by");

            migrationBuilder.CreateIndex(
                name: "IX_disposal_requests_asset_id",
                table: "disposal_requests",
                column: "asset_id");

            migrationBuilder.CreateIndex(
                name: "IX_disposal_requests_decided_by",
                table: "disposal_requests",
                column: "decided_by");

            migrationBuilder.CreateIndex(
                name: "IX_disposal_requests_disposal_number",
                table: "disposal_requests",
                column: "disposal_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_disposal_requests_recommended_by",
                table: "disposal_requests",
                column: "recommended_by");

            migrationBuilder.CreateIndex(
                name: "IX_disposal_requests_requested_by",
                table: "disposal_requests",
                column: "requested_by");

            migrationBuilder.CreateIndex(
                name: "IX_disposal_requests_technical_inspection_id",
                table: "disposal_requests",
                column: "technical_inspection_id");

            migrationBuilder.CreateIndex(
                name: "IX_employee_clearances_clearance_number",
                table: "employee_clearances",
                column: "clearance_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_employee_clearances_department_id",
                table: "employee_clearances",
                column: "department_id");

            migrationBuilder.CreateIndex(
                name: "IX_employee_clearances_employee_id",
                table: "employee_clearances",
                column: "employee_id");

            migrationBuilder.CreateIndex(
                name: "IX_employee_clearances_verified_by",
                table: "employee_clearances",
                column: "verified_by");

            migrationBuilder.CreateIndex(
                name: "IX_goods_issuing_items_item_id",
                table: "goods_issuing_items",
                column: "item_id");

            migrationBuilder.CreateIndex(
                name: "IX_goods_issuing_items_requisition_item_id",
                table: "goods_issuing_items",
                column: "requisition_item_id");

            migrationBuilder.CreateIndex(
                name: "IX_goods_issuing_items_shelf_id",
                table: "goods_issuing_items",
                column: "shelf_id");

            migrationBuilder.CreateIndex(
                name: "IX_goods_issuing_items_voucher_id",
                table: "goods_issuing_items",
                column: "voucher_id");

            migrationBuilder.CreateIndex(
                name: "IX_goods_issuing_vouchers_authorized_by",
                table: "goods_issuing_vouchers",
                column: "authorized_by");

            migrationBuilder.CreateIndex(
                name: "IX_goods_issuing_vouchers_department_id",
                table: "goods_issuing_vouchers",
                column: "department_id");

            migrationBuilder.CreateIndex(
                name: "IX_goods_issuing_vouchers_issued_by",
                table: "goods_issuing_vouchers",
                column: "issued_by");

            migrationBuilder.CreateIndex(
                name: "IX_goods_issuing_vouchers_issued_to_user_id",
                table: "goods_issuing_vouchers",
                column: "issued_to_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_goods_issuing_vouchers_requisition_id",
                table: "goods_issuing_vouchers",
                column: "requisition_id");

            migrationBuilder.CreateIndex(
                name: "IX_goods_issuing_vouchers_voucher_number",
                table: "goods_issuing_vouchers",
                column: "voucher_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_goods_receiving_items_item_id",
                table: "goods_receiving_items",
                column: "item_id");

            migrationBuilder.CreateIndex(
                name: "IX_goods_receiving_items_shelf_id",
                table: "goods_receiving_items",
                column: "shelf_id");

            migrationBuilder.CreateIndex(
                name: "IX_goods_receiving_items_voucher_id",
                table: "goods_receiving_items",
                column: "voucher_id");

            migrationBuilder.CreateIndex(
                name: "IX_goods_receiving_vouchers_purchase_requisition_id",
                table: "goods_receiving_vouchers",
                column: "purchase_requisition_id");

            migrationBuilder.CreateIndex(
                name: "IX_goods_receiving_vouchers_received_by",
                table: "goods_receiving_vouchers",
                column: "received_by");

            migrationBuilder.CreateIndex(
                name: "IX_goods_receiving_vouchers_voucher_number",
                table: "goods_receiving_vouchers",
                column: "voucher_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_inventory_stocks_item_id_shelf_id",
                table: "inventory_stocks",
                columns: new[] { "item_id", "shelf_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_inventory_stocks_shelf_id",
                table: "inventory_stocks",
                column: "shelf_id");

            migrationBuilder.CreateIndex(
                name: "IX_item_categories_code",
                table: "item_categories",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_item_categories_name",
                table: "item_categories",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_items_category_id",
                table: "items",
                column: "category_id");

            migrationBuilder.CreateIndex(
                name: "IX_items_item_code",
                table: "items",
                column: "item_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_monthly_consumable_plan_items_item_id",
                table: "monthly_consumable_plan_items",
                column: "item_id");

            migrationBuilder.CreateIndex(
                name: "IX_monthly_consumable_plan_items_linked_requisition_id",
                table: "monthly_consumable_plan_items",
                column: "linked_requisition_id");

            migrationBuilder.CreateIndex(
                name: "IX_monthly_consumable_plan_items_plan_id",
                table: "monthly_consumable_plan_items",
                column: "plan_id");

            migrationBuilder.CreateIndex(
                name: "IX_monthly_consumable_plans_authorized_by",
                table: "monthly_consumable_plans",
                column: "authorized_by");

            migrationBuilder.CreateIndex(
                name: "IX_monthly_consumable_plans_department_id",
                table: "monthly_consumable_plans",
                column: "department_id");

            migrationBuilder.CreateIndex(
                name: "IX_monthly_consumable_plans_generated_by",
                table: "monthly_consumable_plans",
                column: "generated_by");

            migrationBuilder.CreateIndex(
                name: "IX_monthly_consumable_plans_plan_code",
                table: "monthly_consumable_plans",
                column: "plan_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_monthly_consumable_plans_plan_year_plan_month_department_id",
                table: "monthly_consumable_plans",
                columns: new[] { "plan_year", "plan_month", "department_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_notifications_recipient_id",
                table: "notifications",
                column: "recipient_id");

            migrationBuilder.CreateIndex(
                name: "IX_password_reset_requests_reviewed_by",
                table: "password_reset_requests",
                column: "reviewed_by");

            migrationBuilder.CreateIndex(
                name: "IX_password_reset_requests_user_id",
                table: "password_reset_requests",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_property_condition_reports_asset_id",
                table: "property_condition_reports",
                column: "asset_id");

            migrationBuilder.CreateIndex(
                name: "IX_property_condition_reports_reported_by",
                table: "property_condition_reports",
                column: "reported_by");

            migrationBuilder.CreateIndex(
                name: "IX_property_condition_reports_reviewed_by",
                table: "property_condition_reports",
                column: "reviewed_by");

            migrationBuilder.CreateIndex(
                name: "IX_purchase_requisition_items_item_id",
                table: "purchase_requisition_items",
                column: "item_id");

            migrationBuilder.CreateIndex(
                name: "IX_purchase_requisition_items_purchase_requisition_id",
                table: "purchase_requisition_items",
                column: "purchase_requisition_id");

            migrationBuilder.CreateIndex(
                name: "IX_purchase_requisitions_approved_by",
                table: "purchase_requisitions",
                column: "approved_by");

            migrationBuilder.CreateIndex(
                name: "IX_purchase_requisitions_budget_authorized_by",
                table: "purchase_requisitions",
                column: "budget_authorized_by");

            migrationBuilder.CreateIndex(
                name: "IX_purchase_requisitions_prepared_by",
                table: "purchase_requisitions",
                column: "prepared_by");

            migrationBuilder.CreateIndex(
                name: "IX_purchase_requisitions_purchase_number",
                table: "purchase_requisitions",
                column: "purchase_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_purchase_requisitions_source_requisition_id",
                table: "purchase_requisitions",
                column: "source_requisition_id");

            migrationBuilder.CreateIndex(
                name: "IX_requisition_approvals_actor_id",
                table: "requisition_approvals",
                column: "actor_id");

            migrationBuilder.CreateIndex(
                name: "IX_requisition_approvals_requisition_id",
                table: "requisition_approvals",
                column: "requisition_id");

            migrationBuilder.CreateIndex(
                name: "IX_requisition_items_item_id",
                table: "requisition_items",
                column: "item_id");

            migrationBuilder.CreateIndex(
                name: "IX_requisition_items_requisition_id",
                table: "requisition_items",
                column: "requisition_id");

            migrationBuilder.CreateIndex(
                name: "IX_requisitions_department_id",
                table: "requisitions",
                column: "department_id");

            migrationBuilder.CreateIndex(
                name: "IX_requisitions_parent_consolidated_id",
                table: "requisitions",
                column: "parent_consolidated_id");

            migrationBuilder.CreateIndex(
                name: "IX_requisitions_requested_by",
                table: "requisitions",
                column: "requested_by");

            migrationBuilder.CreateIndex(
                name: "IX_requisitions_requisition_number",
                table: "requisitions",
                column: "requisition_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_requisitions_stream_id",
                table: "requisitions",
                column: "stream_id");

            migrationBuilder.CreateIndex(
                name: "IX_revoked_tokens_token_jti",
                table: "revoked_tokens",
                column: "token_jti",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_revoked_tokens_user_id",
                table: "revoked_tokens",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_security_settings_updated_by",
                table: "security_settings",
                column: "updated_by");

            migrationBuilder.CreateIndex(
                name: "IX_shelf_approval_history_actor_id",
                table: "shelf_approval_history",
                column: "actor_id");

            migrationBuilder.CreateIndex(
                name: "IX_shelf_approval_history_shelf_id",
                table: "shelf_approval_history",
                column: "shelf_id");

            migrationBuilder.CreateIndex(
                name: "IX_shelves_created_by",
                table: "shelves",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "IX_shelves_reviewed_by",
                table: "shelves",
                column: "reviewed_by");

            migrationBuilder.CreateIndex(
                name: "IX_shelves_shelf_code",
                table: "shelves",
                column: "shelf_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_stock_record_card_entries_item_id",
                table: "stock_record_card_entries",
                column: "item_id");

            migrationBuilder.CreateIndex(
                name: "IX_stock_record_card_entries_recorded_by",
                table: "stock_record_card_entries",
                column: "recorded_by");

            migrationBuilder.CreateIndex(
                name: "IX_stock_taking_items_item_id",
                table: "stock_taking_items",
                column: "item_id");

            migrationBuilder.CreateIndex(
                name: "IX_stock_taking_items_session_id_item_id_shelf_id",
                table: "stock_taking_items",
                columns: new[] { "session_id", "item_id", "shelf_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_stock_taking_items_shelf_id",
                table: "stock_taking_items",
                column: "shelf_id");

            migrationBuilder.CreateIndex(
                name: "IX_stock_taking_sessions_conducted_by",
                table: "stock_taking_sessions",
                column: "conducted_by");

            migrationBuilder.CreateIndex(
                name: "IX_stock_taking_sessions_session_code",
                table: "stock_taking_sessions",
                column: "session_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_stock_taking_sessions_verified_by",
                table: "stock_taking_sessions",
                column: "verified_by");

            migrationBuilder.CreateIndex(
                name: "IX_streams_department_id_code",
                table: "streams",
                columns: new[] { "department_id", "code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_technical_inspections_asset_id",
                table: "technical_inspections",
                column: "asset_id");

            migrationBuilder.CreateIndex(
                name: "IX_technical_inspections_goods_receiving_voucher_id",
                table: "technical_inspections",
                column: "goods_receiving_voucher_id");

            migrationBuilder.CreateIndex(
                name: "IX_technical_inspections_inspected_by",
                table: "technical_inspections",
                column: "inspected_by");

            migrationBuilder.CreateIndex(
                name: "IX_technical_inspections_inspection_number",
                table: "technical_inspections",
                column: "inspection_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_technical_inspections_item_id",
                table: "technical_inspections",
                column: "item_id");

            migrationBuilder.CreateIndex(
                name: "IX_technical_inspections_purchase_requisition_id",
                table: "technical_inspections",
                column: "purchase_requisition_id");

            migrationBuilder.CreateIndex(
                name: "IX_users_department_id",
                table: "users",
                column: "department_id");

            migrationBuilder.CreateIndex(
                name: "IX_users_email",
                table: "users",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_users_stream_id",
                table: "users",
                column: "stream_id");

            migrationBuilder.CreateIndex(
                name: "IX_users_username",
                table: "users",
                column: "username",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_workshop_transactions_asset_id",
                table: "workshop_transactions",
                column: "asset_id");

            migrationBuilder.CreateIndex(
                name: "IX_workshop_transactions_department_id",
                table: "workshop_transactions",
                column: "department_id");

            migrationBuilder.CreateIndex(
                name: "IX_workshop_transactions_item_id",
                table: "workshop_transactions",
                column: "item_id");

            migrationBuilder.CreateIndex(
                name: "IX_workshop_transactions_shop_assistant_id",
                table: "workshop_transactions",
                column: "shop_assistant_id");

            migrationBuilder.CreateIndex(
                name: "IX_workshop_transactions_stream_id",
                table: "workshop_transactions",
                column: "stream_id");

            migrationBuilder.CreateIndex(
                name: "IX_workshop_transactions_transaction_number",
                table: "workshop_transactions",
                column: "transaction_number",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "asset_assignments");

            migrationBuilder.DropTable(
                name: "asset_maintenance_records");

            migrationBuilder.DropTable(
                name: "asset_transfers");

            migrationBuilder.DropTable(
                name: "asset_valuations");

            migrationBuilder.DropTable(
                name: "audit_logs");

            migrationBuilder.DropTable(
                name: "bin_card_entries");

            migrationBuilder.DropTable(
                name: "compensation_records");

            migrationBuilder.DropTable(
                name: "consumable_allocation_standards");

            migrationBuilder.DropTable(
                name: "depreciation_records");

            migrationBuilder.DropTable(
                name: "disposal_requests");

            migrationBuilder.DropTable(
                name: "employee_clearances");

            migrationBuilder.DropTable(
                name: "goods_issuing_items");

            migrationBuilder.DropTable(
                name: "inventory_stocks");

            migrationBuilder.DropTable(
                name: "monthly_consumable_plan_items");

            migrationBuilder.DropTable(
                name: "notifications");

            migrationBuilder.DropTable(
                name: "password_reset_requests");

            migrationBuilder.DropTable(
                name: "purchase_requisition_items");

            migrationBuilder.DropTable(
                name: "requisition_approvals");

            migrationBuilder.DropTable(
                name: "revoked_tokens");

            migrationBuilder.DropTable(
                name: "security_settings");

            migrationBuilder.DropTable(
                name: "shelf_approval_history");

            migrationBuilder.DropTable(
                name: "stock_record_card_entries");

            migrationBuilder.DropTable(
                name: "stock_taking_items");

            migrationBuilder.DropTable(
                name: "workshop_transactions");

            migrationBuilder.DropTable(
                name: "property_condition_reports");

            migrationBuilder.DropTable(
                name: "asset_returns");

            migrationBuilder.DropTable(
                name: "technical_inspections");

            migrationBuilder.DropTable(
                name: "goods_issuing_vouchers");

            migrationBuilder.DropTable(
                name: "requisition_items");

            migrationBuilder.DropTable(
                name: "monthly_consumable_plans");

            migrationBuilder.DropTable(
                name: "stock_taking_sessions");

            migrationBuilder.DropTable(
                name: "assets");

            migrationBuilder.DropTable(
                name: "goods_receiving_items");

            migrationBuilder.DropTable(
                name: "goods_receiving_vouchers");

            migrationBuilder.DropTable(
                name: "items");

            migrationBuilder.DropTable(
                name: "shelves");

            migrationBuilder.DropTable(
                name: "purchase_requisitions");

            migrationBuilder.DropTable(
                name: "item_categories");

            migrationBuilder.DropTable(
                name: "requisitions");

            migrationBuilder.DropTable(
                name: "users");

            migrationBuilder.DropTable(
                name: "streams");

            migrationBuilder.DropTable(
                name: "departments");
        }
    }
}
