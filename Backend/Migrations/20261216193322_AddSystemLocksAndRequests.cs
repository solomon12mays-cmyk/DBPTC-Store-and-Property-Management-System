using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace DbptcSpms.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddSystemLocksAndRequests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "system_lock_requests",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    request_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    scope_type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    target_module = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    target_department_id = table.Column<long>(type: "bigint", nullable: true),
                    target_user_id = table.Column<long>(type: "bigint", nullable: true),
                    letter_reference = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    letter_summary = table.Column<string>(type: "character varying(1500)", maxLength: 1500, nullable: false),
                    letter_file_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    letter_file_path = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    requested_by = table.Column<long>(type: "bigint", nullable: false),
                    status = table.Column<string>(type: "character varying(25)", maxLength: 25, nullable: false),
                    reviewed_by = table.Column<long>(type: "bigint", nullable: true),
                    review_comment = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    reviewed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_system_lock_requests", x => x.id);
                    table.ForeignKey(
                        name: "FK_system_lock_requests_departments_target_department_id",
                        column: x => x.target_department_id,
                        principalTable: "departments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_system_lock_requests_users_requested_by",
                        column: x => x.requested_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_system_lock_requests_users_reviewed_by",
                        column: x => x.reviewed_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_system_lock_requests_users_target_user_id",
                        column: x => x.target_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "system_locks",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    source_request_id = table.Column<long>(type: "bigint", nullable: false),
                    scope_type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    target_module = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    target_department_id = table.Column<long>(type: "bigint", nullable: true),
                    target_user_id = table.Column<long>(type: "bigint", nullable: true),
                    letter_reference = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    reason = table.Column<string>(type: "character varying(1500)", maxLength: 1500, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    locked_by = table.Column<long>(type: "bigint", nullable: false),
                    locked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    unlocked_by = table.Column<long>(type: "bigint", nullable: true),
                    unlock_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    unlocked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_system_locks", x => x.id);
                    table.ForeignKey(
                        name: "FK_system_locks_departments_target_department_id",
                        column: x => x.target_department_id,
                        principalTable: "departments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_system_locks_system_lock_requests_source_request_id",
                        column: x => x.source_request_id,
                        principalTable: "system_lock_requests",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_system_locks_users_locked_by",
                        column: x => x.locked_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_system_locks_users_target_user_id",
                        column: x => x.target_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_system_locks_users_unlocked_by",
                        column: x => x.unlocked_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_system_lock_requests_requested_by",
                table: "system_lock_requests",
                column: "requested_by");

            migrationBuilder.CreateIndex(
                name: "IX_system_lock_requests_reviewed_by",
                table: "system_lock_requests",
                column: "reviewed_by");

            migrationBuilder.CreateIndex(
                name: "IX_system_lock_requests_status_scope_type",
                table: "system_lock_requests",
                columns: new[] { "status", "scope_type" });

            migrationBuilder.CreateIndex(
                name: "IX_system_lock_requests_target_department_id",
                table: "system_lock_requests",
                column: "target_department_id");

            migrationBuilder.CreateIndex(
                name: "IX_system_lock_requests_target_user_id",
                table: "system_lock_requests",
                column: "target_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_system_locks_is_active_scope_type",
                table: "system_locks",
                columns: new[] { "is_active", "scope_type" });

            migrationBuilder.CreateIndex(
                name: "IX_system_locks_locked_by",
                table: "system_locks",
                column: "locked_by");

            migrationBuilder.CreateIndex(
                name: "IX_system_locks_source_request_id",
                table: "system_locks",
                column: "source_request_id");

            migrationBuilder.CreateIndex(
                name: "IX_system_locks_target_department_id",
                table: "system_locks",
                column: "target_department_id");

            migrationBuilder.CreateIndex(
                name: "IX_system_locks_target_user_id",
                table: "system_locks",
                column: "target_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_system_locks_unlocked_by",
                table: "system_locks",
                column: "unlocked_by");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "system_locks");

            migrationBuilder.DropTable(
                name: "system_lock_requests");
        }
    }
}
