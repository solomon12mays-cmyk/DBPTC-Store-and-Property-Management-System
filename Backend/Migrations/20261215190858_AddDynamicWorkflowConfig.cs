using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace DbptcSpms.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddDynamicWorkflowConfig : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "workflow_step_configs",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    workflow_type = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    step_key = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    step_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    step_order = table.Column<int>(type: "integer", nullable: false),
                    assigned_role = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    enabled = table.Column<bool>(type: "boolean", nullable: false),
                    can_reject = table.Column<bool>(type: "boolean", nullable: false),
                    requires_comment = table.Column<bool>(type: "boolean", nullable: false),
                    has_availability_branch = table.Column<bool>(type: "boolean", nullable: false),
                    yes_next_step_key = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    no_next_step_key = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    updated_by = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_workflow_step_configs", x => x.id);
                    table.ForeignKey(
                        name: "FK_workflow_step_configs_users_updated_by",
                        column: x => x.updated_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_workflow_step_configs_updated_by",
                table: "workflow_step_configs",
                column: "updated_by");

            migrationBuilder.CreateIndex(
                name: "IX_workflow_step_configs_workflow_type_step_key",
                table: "workflow_step_configs",
                columns: new[] { "workflow_type", "step_key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_workflow_step_configs_workflow_type_step_order",
                table: "workflow_step_configs",
                columns: new[] { "workflow_type", "step_order" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "workflow_step_configs");
        }
    }
}
