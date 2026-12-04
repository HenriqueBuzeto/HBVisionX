using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSaasContractApprovalAndPlatformCoupons : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "applied_coupon_code",
                table: "subscription_invoices",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "approval_status",
                table: "saas_contracts",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "pending");

            migrationBuilder.AddColumn<string>(
                name: "review_notes",
                table: "saas_contracts",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "reviewed_at",
                table: "saas_contracts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "reviewed_by_name",
                table: "saas_contracts",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "reviewed_by_role",
                table: "saas_contracts",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "reviewed_by_user_id",
                table: "saas_contracts",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "applied_coupon_code",
                table: "branch_subscriptions",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "platform_coupons",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    description = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false, defaultValue: ""),
                    discount_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "percentage"),
                    discount_value = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false, defaultValue: 0.00m),
                    max_uses = table.Column<int>(type: "integer", nullable: true),
                    uses_count = table.Column<int>(type: "integer", nullable: false),
                    duration_months = table.Column<int>(type: "integer", nullable: true),
                    valid_from = table.Column<DateOnly>(type: "date", nullable: false),
                    valid_until = table.Column<DateOnly>(type: "date", nullable: true),
                    target_legal_entity_id = table.Column<Guid>(type: "uuid", nullable: true),
                    target_tenant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    target_plan_code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    minimum_amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_platform_coupons", x => x.id);
                    table.ForeignKey(
                        name: "FK_platform_coupons_platform_legal_entities_target_legal_entit~",
                        column: x => x.target_legal_entity_id,
                        principalTable: "platform_legal_entities",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_platform_coupons_tenants_target_tenant_id",
                        column: x => x.target_tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "ix_tenant_financial_ledgers_reference_tx_type",
                table: "tenant_financial_ledgers",
                columns: new[] { "reference_id", "transaction_type" });

            migrationBuilder.CreateIndex(
                name: "ix_saas_contracts_approval_status",
                table: "saas_contracts",
                column: "approval_status");

            migrationBuilder.CreateIndex(
                name: "ix_platform_coupons_target_legal_entity",
                table: "platform_coupons",
                column: "target_legal_entity_id");

            migrationBuilder.CreateIndex(
                name: "ix_platform_coupons_target_tenant",
                table: "platform_coupons",
                column: "target_tenant_id");

            migrationBuilder.CreateIndex(
                name: "ux_platform_coupons_code",
                table: "platform_coupons",
                column: "code",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "platform_coupons");

            migrationBuilder.DropIndex(
                name: "ix_tenant_financial_ledgers_reference_tx_type",
                table: "tenant_financial_ledgers");

            migrationBuilder.DropIndex(
                name: "ix_saas_contracts_approval_status",
                table: "saas_contracts");

            migrationBuilder.DropColumn(
                name: "applied_coupon_code",
                table: "subscription_invoices");

            migrationBuilder.DropColumn(
                name: "approval_status",
                table: "saas_contracts");

            migrationBuilder.DropColumn(
                name: "review_notes",
                table: "saas_contracts");

            migrationBuilder.DropColumn(
                name: "reviewed_at",
                table: "saas_contracts");

            migrationBuilder.DropColumn(
                name: "reviewed_by_name",
                table: "saas_contracts");

            migrationBuilder.DropColumn(
                name: "reviewed_by_role",
                table: "saas_contracts");

            migrationBuilder.DropColumn(
                name: "reviewed_by_user_id",
                table: "saas_contracts");

            migrationBuilder.DropColumn(
                name: "applied_coupon_code",
                table: "branch_subscriptions");
        }
    }
}
