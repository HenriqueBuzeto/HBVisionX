using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCrmCampaigns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
DROP TABLE IF EXISTS crm_campaign_targets CASCADE;
DROP TABLE IF EXISTS crm_campaign_executions CASCADE;
DROP TABLE IF EXISTS crm_campaigns CASCADE;
");

            migrationBuilder.CreateTable(
                name: "crm_campaigns",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    segment_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    min_days_since_last_purchase = table.Column<int>(type: "integer", nullable: true),
                    max_days_since_last_purchase = table.Column<int>(type: "integer", nullable: true),
                    min_lifetime_value = table.Column<decimal>(type: "numeric", nullable: true),
                    min_risk_score = table.Column<decimal>(type: "numeric", nullable: true),
                    max_risk_score = table.Column<decimal>(type: "numeric", nullable: true),
                    has_insurance = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    start_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    end_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    max_daily_sends = table.Column<int>(type: "integer", nullable: false),
                    cooldown_days_per_customer = table.Column<int>(type: "integer", nullable: false),
                    requires_human_approval = table.Column<bool>(type: "boolean", nullable: false),
                    quiet_hour_start = table.Column<int>(type: "integer", nullable: true),
                    quiet_hour_end = table.Column<int>(type: "integer", nullable: true),
                    message_template = table.Column<string>(type: "character varying(5000)", maxLength: 5000, nullable: false),
                    channel = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    total_targets = table.Column<int>(type: "integer", nullable: false),
                    sent_messages = table.Column<int>(type: "integer", nullable: false),
                    delivered_messages = table.Column<int>(type: "integer", nullable: false),
                    read_messages = table.Column<int>(type: "integer", nullable: false),
                    generated_revenue = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    completed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_crm_campaigns", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "crm_campaign_executions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    campaign_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    total_targets = table.Column<int>(type: "integer", nullable: false),
                    processed_targets = table.Column<int>(type: "integer", nullable: false),
                    sent_messages = table.Column<int>(type: "integer", nullable: false),
                    failed_messages = table.Column<int>(type: "integer", nullable: false),
                    skipped_targets = table.Column<int>(type: "integer", nullable: false),
                    started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    completed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    error_message = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_crm_campaign_executions", x => x.id);
                    table.ForeignKey(
                        name: "FK_crm_campaign_executions_crm_campaigns_campaign_id",
                        column: x => x.campaign_id,
                        principalTable: "crm_campaigns",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "crm_campaign_targets",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    campaign_id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    skip_reason = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    phone_number = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    message = table.Column<string>(type: "character varying(5000)", maxLength: 5000, nullable: false),
                    external_message_id = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    sent_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    delivered_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    read_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    requires_human_approval = table.Column<bool>(type: "boolean", nullable: false),
                    assigned_to_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    estimated_value = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    actual_revenue = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    retry_count = table.Column<int>(type: "integer", nullable: false),
                    next_retry_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_crm_campaign_targets", x => x.id);
                    table.ForeignKey(
                        name: "FK_crm_campaign_targets_crm_campaigns_campaign_id",
                        column: x => x.campaign_id,
                        principalTable: "crm_campaigns",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_crm_campaign_targets_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_crm_campaign_targets_users_assigned_to_user_id",
                        column: x => x.assigned_to_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_crm_campaign_executions_campaign_id",
                table: "crm_campaign_executions",
                column: "campaign_id");

            migrationBuilder.CreateIndex(
                name: "ix_crm_campaign_executions_tenant_campaign",
                table: "crm_campaign_executions",
                columns: new[] { "tenant_id", "campaign_id" });

            migrationBuilder.CreateIndex(
                name: "ix_crm_campaign_executions_tenant_started_at",
                table: "crm_campaign_executions",
                columns: new[] { "tenant_id", "started_at" });

            migrationBuilder.CreateIndex(
                name: "ix_crm_campaign_executions_tenant_status",
                table: "crm_campaign_executions",
                columns: new[] { "tenant_id", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_crm_campaign_targets_assigned_to_user_id",
                table: "crm_campaign_targets",
                column: "assigned_to_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_crm_campaign_targets_campaign_id",
                table: "crm_campaign_targets",
                column: "campaign_id");

            migrationBuilder.CreateIndex(
                name: "IX_crm_campaign_targets_customer_id",
                table: "crm_campaign_targets",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "ix_crm_campaign_targets_tenant_campaign",
                table: "crm_campaign_targets",
                columns: new[] { "tenant_id", "campaign_id" });

            migrationBuilder.CreateIndex(
                name: "ix_crm_campaign_targets_tenant_customer",
                table: "crm_campaign_targets",
                columns: new[] { "tenant_id", "customer_id" });

            migrationBuilder.CreateIndex(
                name: "ix_crm_campaign_targets_tenant_retry",
                table: "crm_campaign_targets",
                columns: new[] { "tenant_id", "next_retry_at" });

            migrationBuilder.CreateIndex(
                name: "ix_crm_campaign_targets_tenant_status",
                table: "crm_campaign_targets",
                columns: new[] { "tenant_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_crm_campaigns_tenant_dates",
                table: "crm_campaigns",
                columns: new[] { "tenant_id", "start_date", "end_date" });

            migrationBuilder.CreateIndex(
                name: "ix_crm_campaigns_tenant_status",
                table: "crm_campaigns",
                columns: new[] { "tenant_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_crm_campaigns_tenant_type",
                table: "crm_campaigns",
                columns: new[] { "tenant_id", "type" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "crm_campaign_executions");

            migrationBuilder.DropTable(
                name: "crm_campaign_targets");

            migrationBuilder.DropTable(
                name: "crm_campaigns");
        }
    }
}
