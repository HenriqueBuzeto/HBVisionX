using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class HardenDreEconomicFoundationsIntegrity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_financial_accounts_financial_accounts_parent_id",
                table: "financial_accounts");

            migrationBuilder.DropForeignKey(
                name: "FK_financial_payables_financial_accounts_financial_account_id",
                table: "financial_payables");

            migrationBuilder.DropIndex(
                name: "IX_financial_payables_financial_account_id",
                table: "financial_payables");

            migrationBuilder.DropIndex(
                name: "IX_financial_accounts_parent_id",
                table: "financial_accounts");

            migrationBuilder.AlterColumn<decimal>(
                name: "historical_unit_cost",
                table: "return_items",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "historical_total_cost",
                table: "return_items",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric",
                oldNullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_financial_accounts_tenant_id_id",
                table: "financial_accounts",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.AddCheckConstraint(
                name: "ck_stock_movements_cost_status",
                table: "stock_movements",
                sql: "\"cost_status\" IN ('FINAL', 'UNAVAILABLE', 'PROVISIONAL')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_stock_movements_valuation_source",
                table: "stock_movements",
                sql: "\"valuation_source\" IS NULL OR \"valuation_source\" IN ('INVENTORY_WEIGHTED_AVERAGE', 'PURCHASE_RECONCILIATION', 'UNAVAILABLE')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_stock_balances_cost_status",
                table: "stock_balances",
                sql: "\"cost_status\" IN ('FINAL', 'UNAVAILABLE')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_sale_items_cost_source",
                table: "sale_items",
                sql: "\"cost_source\" IN ('INVENTORY_WEIGHTED_AVERAGE', 'UNAVAILABLE')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_sale_items_cost_status",
                table: "sale_items",
                sql: "\"cost_status\" IN ('FINAL', 'UNAVAILABLE')");

            migrationBuilder.AddForeignKey(
                name: "FK_financial_accounts_financial_accounts_tenant_id_parent_id",
                table: "financial_accounts",
                columns: new[] { "tenant_id", "parent_id" },
                principalTable: "financial_accounts",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_financial_payables_financial_accounts_tenant_id_financial_a~",
                table: "financial_payables",
                columns: new[] { "tenant_id", "financial_account_id" },
                principalTable: "financial_accounts",
                principalColumns: new[] { "tenant_id", "id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_financial_accounts_financial_accounts_tenant_id_parent_id",
                table: "financial_accounts");

            migrationBuilder.DropForeignKey(
                name: "FK_financial_payables_financial_accounts_tenant_id_financial_a~",
                table: "financial_payables");

            migrationBuilder.DropCheckConstraint(
                name: "ck_stock_movements_cost_status",
                table: "stock_movements");

            migrationBuilder.DropCheckConstraint(
                name: "ck_stock_movements_valuation_source",
                table: "stock_movements");

            migrationBuilder.DropCheckConstraint(
                name: "ck_stock_balances_cost_status",
                table: "stock_balances");

            migrationBuilder.DropCheckConstraint(
                name: "ck_sale_items_cost_source",
                table: "sale_items");

            migrationBuilder.DropCheckConstraint(
                name: "ck_sale_items_cost_status",
                table: "sale_items");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_financial_accounts_tenant_id_id",
                table: "financial_accounts");

            migrationBuilder.AlterColumn<decimal>(
                name: "historical_unit_cost",
                table: "return_items",
                type: "numeric",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldPrecision: 18,
                oldScale: 4,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "historical_total_cost",
                table: "return_items",
                type: "numeric",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldPrecision: 18,
                oldScale: 4,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_financial_payables_financial_account_id",
                table: "financial_payables",
                column: "financial_account_id");

            migrationBuilder.CreateIndex(
                name: "IX_financial_accounts_parent_id",
                table: "financial_accounts",
                column: "parent_id");

            migrationBuilder.AddForeignKey(
                name: "FK_financial_accounts_financial_accounts_parent_id",
                table: "financial_accounts",
                column: "parent_id",
                principalTable: "financial_accounts",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_financial_payables_financial_accounts_financial_account_id",
                table: "financial_payables",
                column: "financial_account_id",
                principalTable: "financial_accounts",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
