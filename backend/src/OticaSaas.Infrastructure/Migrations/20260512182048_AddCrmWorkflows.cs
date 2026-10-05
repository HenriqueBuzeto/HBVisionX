using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCrmWorkflows : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
DROP TABLE IF EXISTS crm_automation_executions CASCADE;
DROP TABLE IF EXISTS crm_workflow_steps CASCADE;
DROP TABLE IF EXISTS crm_automations CASCADE;
DROP TABLE IF EXISTS crm_workflows CASCADE;
DROP TABLE IF EXISTS crm_message_templates CASCADE;
DROP TABLE IF EXISTS crm_customer_segments CASCADE;
");

            migrationBuilder.CreateTable(
                name: "crm_customer_segments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    criteria = table.Column<string>(type: "jsonb", nullable: true),
                    customer_count = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    is_dynamic = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    last_calculated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_crm_customer_segments", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "crm_message_templates",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    channel = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    subject = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    body = table.Column<string>(type: "text", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    tags = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_crm_message_templates", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "crm_workflows",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    trigger_event = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    priority = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    stopped_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_crm_workflows", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "crm_automations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    workflow_id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    trigger_sale_id = table.Column<Guid>(type: "uuid", nullable: true),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, defaultValue: "pending"),
                    current_step_index = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    completed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    failed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    failure_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    retry_count = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    next_retry_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_crm_automations", x => x.id);
                    table.ForeignKey(
                        name: "FK_crm_automations_crm_workflows_workflow_id",
                        column: x => x.workflow_id,
                        principalTable: "crm_workflows",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "crm_workflow_steps",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    workflow_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    order = table.Column<int>(type: "integer", nullable: false),
                    configuration = table.Column<string>(type: "jsonb", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    next_step_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_crm_workflow_steps", x => x.id);
                    table.ForeignKey(
                        name: "FK_crm_workflow_steps_crm_workflow_steps_next_step_id",
                        column: x => x.next_step_id,
                        principalTable: "crm_workflow_steps",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_crm_workflow_steps_crm_workflows_workflow_id",
                        column: x => x.workflow_id,
                        principalTable: "crm_workflows",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "crm_automation_executions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    automation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    workflow_step_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, defaultValue: "pending"),
                    step_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    input_data = table.Column<string>(type: "jsonb", nullable: true),
                    output_data = table.Column<string>(type: "jsonb", nullable: true),
                    error_message = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    completed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    duration = table.Column<TimeSpan>(type: "interval", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_crm_automation_executions", x => x.id);
                    table.ForeignKey(
                        name: "FK_crm_automation_executions_crm_automations_automation_id",
                        column: x => x.automation_id,
                        principalTable: "crm_automations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_crm_automation_executions_automation_id",
                table: "crm_automation_executions",
                column: "automation_id");

            migrationBuilder.CreateIndex(
                name: "ix_crm_automation_executions_deleted_at",
                table: "crm_automation_executions",
                column: "deleted_at");

            migrationBuilder.CreateIndex(
                name: "ix_crm_automation_executions_tenant_automation_status",
                table: "crm_automation_executions",
                columns: new[] { "tenant_id", "automation_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_crm_automation_executions_tenant_step_status",
                table: "crm_automation_executions",
                columns: new[] { "tenant_id", "workflow_step_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_crm_automations_deleted_at",
                table: "crm_automations",
                column: "deleted_at");

            migrationBuilder.CreateIndex(
                name: "ix_crm_automations_tenant_customer_status",
                table: "crm_automations",
                columns: new[] { "tenant_id", "customer_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_crm_automations_tenant_status_retry",
                table: "crm_automations",
                columns: new[] { "tenant_id", "status", "next_retry_at" });

            migrationBuilder.CreateIndex(
                name: "ix_crm_automations_tenant_workflow_status",
                table: "crm_automations",
                columns: new[] { "tenant_id", "workflow_id", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_crm_automations_workflow_id",
                table: "crm_automations",
                column: "workflow_id");

            migrationBuilder.CreateIndex(
                name: "ix_crm_customer_segments_deleted_at",
                table: "crm_customer_segments",
                column: "deleted_at");

            migrationBuilder.CreateIndex(
                name: "ix_crm_customer_segments_tenant_active",
                table: "crm_customer_segments",
                columns: new[] { "tenant_id", "is_active" });

            migrationBuilder.CreateIndex(
                name: "ix_crm_customer_segments_tenant_dynamic",
                table: "crm_customer_segments",
                columns: new[] { "tenant_id", "is_dynamic" });

            migrationBuilder.CreateIndex(
                name: "ix_crm_message_templates_deleted_at",
                table: "crm_message_templates",
                column: "deleted_at");

            migrationBuilder.CreateIndex(
                name: "ix_crm_message_templates_tenant_channel_active",
                table: "crm_message_templates",
                columns: new[] { "tenant_id", "channel", "is_active" });

            migrationBuilder.CreateIndex(
                name: "ix_crm_message_templates_tenant_tags",
                table: "crm_message_templates",
                columns: new[] { "tenant_id", "tags" });

            migrationBuilder.CreateIndex(
                name: "ix_crm_workflow_steps_deleted_at",
                table: "crm_workflow_steps",
                column: "deleted_at");

            migrationBuilder.CreateIndex(
                name: "IX_crm_workflow_steps_next_step_id",
                table: "crm_workflow_steps",
                column: "next_step_id");

            migrationBuilder.CreateIndex(
                name: "ix_crm_workflow_steps_tenant_workflow_active",
                table: "crm_workflow_steps",
                columns: new[] { "tenant_id", "workflow_id", "is_active" });

            migrationBuilder.CreateIndex(
                name: "ix_crm_workflow_steps_tenant_workflow_order",
                table: "crm_workflow_steps",
                columns: new[] { "tenant_id", "workflow_id", "order" });

            migrationBuilder.CreateIndex(
                name: "IX_crm_workflow_steps_workflow_id",
                table: "crm_workflow_steps",
                column: "workflow_id");

            migrationBuilder.CreateIndex(
                name: "ix_crm_workflows_deleted_at",
                table: "crm_workflows",
                column: "deleted_at");

            migrationBuilder.CreateIndex(
                name: "ix_crm_workflows_tenant_priority_active",
                table: "crm_workflows",
                columns: new[] { "tenant_id", "priority", "is_active" });

            migrationBuilder.CreateIndex(
                name: "ix_crm_workflows_tenant_trigger_active",
                table: "crm_workflows",
                columns: new[] { "tenant_id", "trigger_event", "is_active" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "crm_automation_executions");

            migrationBuilder.DropTable(
                name: "crm_customer_segments");

            migrationBuilder.DropTable(
                name: "crm_message_templates");

            migrationBuilder.DropTable(
                name: "crm_workflow_steps");

            migrationBuilder.DropTable(
                name: "crm_automations");

            migrationBuilder.DropTable(
                name: "crm_workflows");
        }
    }
}
