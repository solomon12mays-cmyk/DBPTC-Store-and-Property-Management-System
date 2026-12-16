using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace DbptcSpms.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddDepartmentHeadChangeRequests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "department_head_change_requests",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    department_id = table.Column<long>(type: "bigint", nullable: false),
                    requested_by = table.Column<long>(type: "bigint", nullable: false),
                    current_head_user_id = table.Column<long>(type: "bigint", nullable: true),
                    proposed_user_id = table.Column<long>(type: "bigint", nullable: true),
                    proposed_username = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    proposed_email = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    proposed_full_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    proposed_father_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    previous_head_action = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    previous_head_new_stream_id = table.Column<long>(type: "bigint", nullable: true),
                    reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    reviewed_by = table.Column<long>(type: "bigint", nullable: true),
                    review_comment = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    reviewed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_department_head_change_requests", x => x.id);
                    table.ForeignKey(
                        name: "FK_department_head_change_requests_departments_department_id",
                        column: x => x.department_id,
                        principalTable: "departments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_department_head_change_requests_streams_previous_head_new_s~",
                        column: x => x.previous_head_new_stream_id,
                        principalTable: "streams",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_department_head_change_requests_users_current_head_user_id",
                        column: x => x.current_head_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_department_head_change_requests_users_proposed_user_id",
                        column: x => x.proposed_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_department_head_change_requests_users_requested_by",
                        column: x => x.requested_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_department_head_change_requests_users_reviewed_by",
                        column: x => x.reviewed_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_department_head_change_requests_current_head_user_id",
                table: "department_head_change_requests",
                column: "current_head_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_department_head_change_requests_department_id_status",
                table: "department_head_change_requests",
                columns: new[] { "department_id", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_department_head_change_requests_previous_head_new_stream_id",
                table: "department_head_change_requests",
                column: "previous_head_new_stream_id");

            migrationBuilder.CreateIndex(
                name: "IX_department_head_change_requests_proposed_user_id",
                table: "department_head_change_requests",
                column: "proposed_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_department_head_change_requests_requested_by",
                table: "department_head_change_requests",
                column: "requested_by");

            migrationBuilder.CreateIndex(
                name: "IX_department_head_change_requests_reviewed_by",
                table: "department_head_change_requests",
                column: "reviewed_by");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "department_head_change_requests");
        }
    }
}
