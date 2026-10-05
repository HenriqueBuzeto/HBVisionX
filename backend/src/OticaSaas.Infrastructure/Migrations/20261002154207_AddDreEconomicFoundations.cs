using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDreEconomicFoundations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Stock Movements - Cost snapshot columns & defaults
            migrationBuilder.AlterColumn<string>(
                name: "cost_status",
                table: "stock_movements",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "UNAVAILABLE",
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30,
                oldDefaultValue: "PROVISIONAL");

            migrationBuilder.AddColumn<decimal>(
                name: "average_cost_after",
                table: "stock_movements",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "average_cost_before",
                table: "stock_movements",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "unit_cost",
                table: "stock_movements",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "valuation_source",
                table: "stock_movements",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "value_delta",
                table: "stock_movements",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            // 2. Stock Balances - Moving Weighted Average columns
            migrationBuilder.AddColumn<decimal>(
                name: "average_cost",
                table: "stock_balances",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "cost_status",
                table: "stock_balances",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "UNAVAILABLE");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "cost_updated_at",
                table: "stock_balances",
                type: "timestamp with time zone",
                nullable: true);

            // 3. Sale Items - Economic cost snapshot columns
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "cost_captured_at",
                table: "sale_items",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "cost_source",
                table: "sale_items",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "UNAVAILABLE");

            migrationBuilder.AddColumn<string>(
                name: "cost_status",
                table: "sale_items",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "UNAVAILABLE");

            migrationBuilder.AddColumn<decimal>(
                name: "total_cost_snapshot",
                table: "sale_items",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "unit_cost_snapshot",
                table: "sale_items",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            // 4. Return Items - Historical cost reversal columns
            migrationBuilder.AddColumn<decimal>(
                name: "historical_total_cost",
                table: "return_items",
                type: "numeric",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "historical_unit_cost",
                table: "return_items",
                type: "numeric",
                nullable: true);

            // 5. Financial Accounts - Table, Check Constraints & Indexes
            migrationBuilder.CreateTable(
                name: "financial_accounts",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    normalized_code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    parent_id = table.Column<Guid>(type: "uuid", nullable: true),
                    level = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    nature = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    dre_behavior = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    sort_order = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    version = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_financial_accounts", x => x.id);
                    table.CheckConstraint("ck_financial_accounts_dre_behavior", "\"dre_behavior\" IN ('REVENUE_DEDUCTION', 'OPERATING_EXPENSE', 'FINANCIAL_RESULT', 'NON_DRE')");
                    table.CheckConstraint("ck_financial_accounts_level_positive", "\"level\" > 0");
                    table.CheckConstraint("ck_financial_accounts_nature", "\"nature\" IN ('OPERATING_EXPENSE', 'FINANCIAL_EXPENSE', 'FINANCIAL_REVENUE', 'INVENTORY_ACQUISITION', 'CAPEX', 'TAX', 'OTHER')");
                    table.ForeignKey(
                        name: "FK_financial_accounts_financial_accounts_parent_id",
                        column: x => x.parent_id,
                        principalTable: "financial_accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_financial_accounts_parent_id",
                table: "financial_accounts",
                column: "parent_id");

            migrationBuilder.CreateIndex(
                name: "ix_financial_accounts_tenant_parent_id",
                table: "financial_accounts",
                columns: new[] { "tenant_id", "parent_id" });

            migrationBuilder.CreateIndex(
                name: "ux_financial_accounts_tenant_code",
                table: "financial_accounts",
                columns: new[] { "tenant_id", "code" },
                unique: true,
                filter: "deleted_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ux_financial_accounts_tenant_id",
                table: "financial_accounts",
                columns: new[] { "tenant_id", "id" },
                unique: true);

            // 6. Financial Payables - Account foreign key
            migrationBuilder.AddColumn<Guid>(
                name: "financial_account_id",
                table: "financial_payables",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_financial_payables_financial_account_id",
                table: "financial_payables",
                column: "financial_account_id");

            migrationBuilder.CreateIndex(
                name: "ix_financial_payables_tenant_financial_account_id",
                table: "financial_payables",
                columns: new[] { "tenant_id", "financial_account_id" });

            migrationBuilder.AddForeignKey(
                name: "FK_financial_payables_financial_accounts_financial_account_id",
                table: "financial_payables",
                column: "financial_account_id",
                principalTable: "financial_accounts",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_financial_payables_financial_accounts_financial_account_id",
                table: "financial_payables");

            migrationBuilder.DropIndex(
                name: "IX_financial_payables_financial_account_id",
                table: "financial_payables");

            migrationBuilder.DropIndex(
                name: "ix_financial_payables_tenant_financial_account_id",
                table: "financial_payables");

            migrationBuilder.DropColumn(
                name: "financial_account_id",
                table: "financial_payables");

            migrationBuilder.DropTable(
                name: "financial_accounts");

            migrationBuilder.DropColumn(
                name: "historical_total_cost",
                table: "return_items");

            migrationBuilder.DropColumn(
                name: "historical_unit_cost",
                table: "return_items");

            migrationBuilder.DropColumn(
                name: "cost_captured_at",
                table: "sale_items");

            migrationBuilder.DropColumn(
                name: "cost_source",
                table: "sale_items");

            migrationBuilder.DropColumn(
                name: "cost_status",
                table: "sale_items");

            migrationBuilder.DropColumn(
                name: "total_cost_snapshot",
                table: "sale_items");

            migrationBuilder.DropColumn(
                name: "unit_cost_snapshot",
                table: "sale_items");

            migrationBuilder.DropColumn(
                name: "average_cost",
                table: "stock_balances");

            migrationBuilder.DropColumn(
                name: "cost_status",
                table: "stock_balances");

            migrationBuilder.DropColumn(
                name: "cost_updated_at",
                table: "stock_balances");

            migrationBuilder.DropColumn(
                name: "average_cost_after",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "average_cost_before",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "unit_cost",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "valuation_source",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "value_delta",
                table: "stock_movements");

            migrationBuilder.AlterColumn<string>(
                name: "cost_status",
                table: "stock_movements",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "PROVISIONAL",
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30,
                oldDefaultValue: "UNAVAILABLE");
        }
    }
}
