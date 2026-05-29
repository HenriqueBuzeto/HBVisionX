using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UpdateCrmAutomationExecutionRetryLogic : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "block_reason",
                table: "crm_automation_executions",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "error_details",
                table: "crm_automation_executions",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "max_retries",
                table: "crm_automation_executions",
                type: "integer",
                nullable: false,
                defaultValue: 3);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "next_retry_at",
                table: "crm_automation_executions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "provider_used",
                table: "crm_automation_executions",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "retry_count",
                table: "crm_automation_executions",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "ux_crm_automations_tenant_customer_sale_workflow",
                table: "crm_automations",
                columns: new[] { "tenant_id", "customer_id", "trigger_sale_id", "workflow_id" },
                unique: true,
                filter: "trigger_sale_id IS NOT NULL AND status != 'failed'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_crm_automations_tenant_customer_sale_workflow",
                table: "crm_automations");

            migrationBuilder.DropColumn(
                name: "block_reason",
                table: "crm_automation_executions");

            migrationBuilder.DropColumn(
                name: "error_details",
                table: "crm_automation_executions");

            migrationBuilder.DropColumn(
                name: "max_retries",
                table: "crm_automation_executions");

            migrationBuilder.DropColumn(
                name: "next_retry_at",
                table: "crm_automation_executions");

            migrationBuilder.DropColumn(
                name: "provider_used",
                table: "crm_automation_executions");

            migrationBuilder.DropColumn(
                name: "retry_count",
                table: "crm_automation_executions");
        }
    }
}
