using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCrmAuditLog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TABLE IF EXISTS crm_audit_logs CASCADE;");

            migrationBuilder.CreateTable(
                name: "crm_audit_logs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    automation_id = table.Column<Guid>(type: "uuid", nullable: true),
                    workflow_id = table.Column<Guid>(type: "uuid", nullable: true),
                    workflow_step_id = table.Column<Guid>(type: "uuid", nullable: true),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: true),
                    trigger_sale_id = table.Column<Guid>(type: "uuid", nullable: true),
                    action = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    channel = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    provider = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    block_reason = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    error_message = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    error_details = table.Column<string>(type: "text", nullable: true),
                    input_data = table.Column<string>(type: "jsonb", nullable: true),
                    output_data = table.Column<string>(type: "jsonb", nullable: true),
                    message_preview = table.Column<string>(type: "text", nullable: true),
                    recipient = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    actor_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    ip_address = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: true),
                    user_agent = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_crm_audit_logs", x => x.id);
                    table.ForeignKey(
                        name: "FK_crm_audit_logs_crm_automations_automation_id",
                        column: x => x.automation_id,
                        principalTable: "crm_automations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_crm_audit_logs_crm_workflow_steps_workflow_step_id",
                        column: x => x.workflow_step_id,
                        principalTable: "crm_workflow_steps",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_crm_audit_logs_crm_workflows_workflow_id",
                        column: x => x.workflow_id,
                        principalTable: "crm_workflows",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_crm_audit_logs_automation_id",
                table: "crm_audit_logs",
                column: "automation_id");

            migrationBuilder.CreateIndex(
                name: "ix_crm_audit_logs_block_reason",
                table: "crm_audit_logs",
                column: "block_reason");

            migrationBuilder.CreateIndex(
                name: "ix_crm_audit_logs_tenant_action_created",
                table: "crm_audit_logs",
                columns: new[] { "tenant_id", "action", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_crm_audit_logs_tenant_automation_created",
                table: "crm_audit_logs",
                columns: new[] { "tenant_id", "automation_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_crm_audit_logs_tenant_created",
                table: "crm_audit_logs",
                columns: new[] { "tenant_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_crm_audit_logs_tenant_customer_created",
                table: "crm_audit_logs",
                columns: new[] { "tenant_id", "customer_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "IX_crm_audit_logs_workflow_id",
                table: "crm_audit_logs",
                column: "workflow_id");

            migrationBuilder.CreateIndex(
                name: "IX_crm_audit_logs_workflow_step_id",
                table: "crm_audit_logs",
                column: "workflow_step_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "crm_audit_logs");
        }
    }
}
