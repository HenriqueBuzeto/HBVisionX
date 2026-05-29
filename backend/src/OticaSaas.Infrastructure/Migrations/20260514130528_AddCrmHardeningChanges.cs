using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCrmHardeningChanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_crm_campaign_targets_campaign_id",
                table: "crm_campaign_targets");

            migrationBuilder.AddColumn<string>(
                name: "idempotency_key",
                table: "crm_campaigns",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "processing_at",
                table: "crm_campaign_targets",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_crm_playbooks_tenant_created_at",
                table: "crm_playbooks",
                columns: new[] { "tenant_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_crm_conversations_tenant_created_at",
                table: "crm_conversations",
                columns: new[] { "tenant_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_crm_campaigns_tenant_created_at",
                table: "crm_campaigns",
                columns: new[] { "tenant_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ux_crm_campaign_targets_campaign_customer",
                table: "crm_campaign_targets",
                columns: new[] { "campaign_id", "customer_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_crm_playbooks_tenant_created_at",
                table: "crm_playbooks");

            migrationBuilder.DropIndex(
                name: "ix_crm_conversations_tenant_created_at",
                table: "crm_conversations");

            migrationBuilder.DropIndex(
                name: "ix_crm_campaigns_tenant_created_at",
                table: "crm_campaigns");

            migrationBuilder.DropIndex(
                name: "ux_crm_campaign_targets_campaign_customer",
                table: "crm_campaign_targets");

            migrationBuilder.DropColumn(
                name: "idempotency_key",
                table: "crm_campaigns");

            migrationBuilder.DropColumn(
                name: "processing_at",
                table: "crm_campaign_targets");

            migrationBuilder.CreateIndex(
                name: "IX_crm_campaign_targets_campaign_id",
                table: "crm_campaign_targets",
                column: "campaign_id");
        }
    }
}
