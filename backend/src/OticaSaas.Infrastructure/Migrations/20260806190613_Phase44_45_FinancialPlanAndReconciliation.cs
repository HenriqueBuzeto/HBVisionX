using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Phase44_45_FinancialPlanAndReconciliation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
DROP TABLE IF EXISTS purchase_financial_installments CASCADE;
DROP TABLE IF EXISTS purchase_financial_plan_history CASCADE;
DROP TABLE IF EXISTS purchase_financial_plans CASCADE;
");
            migrationBuilder.DropCheckConstraint(
                name: "ck_financial_payables_source",
                table: "financial_payables");

            migrationBuilder.CreateTable(
                name: "purchase_financial_plans",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    purchase_reconciliation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    supplier_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    payment_term_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    installment_count = table.Column<int>(type: "integer", nullable: false),
                    first_due_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    interval_days = table.Column<int>(type: "integer", nullable: false),
                    chart_of_account_id = table.Column<Guid>(type: "uuid", nullable: true),
                    cost_center_id = table.Column<Guid>(type: "uuid", nullable: true),
                    payment_method_id = table.Column<Guid>(type: "uuid", nullable: true),
                    financial_account_id = table.Column<Guid>(type: "uuid", nullable: true),
                    gross_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    additional_expenses_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    discount_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    bonus_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    net_payable_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    version = table.Column<long>(type: "bigint", nullable: false),
                    plan_hash = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    confirmed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    confirmed_by = table.Column<Guid>(type: "uuid", nullable: true),
                    invalidated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    invalidated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    invalidation_reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_purchase_financial_plans", x => x.id);
                    table.ForeignKey(
                        name: "FK_purchase_financial_plans_purchase_reconciliations_purchase_~",
                        column: x => x.purchase_reconciliation_id,
                        principalTable: "purchase_reconciliations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "purchase_financial_installments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    purchase_financial_plan_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sequence = table.Column<int>(type: "integer", nullable: false),
                    due_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    payment_method_id = table.Column<Guid>(type: "uuid", nullable: true),
                    financial_account_id = table.Column<Guid>(type: "uuid", nullable: true),
                    notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_purchase_financial_installments", x => x.id);
                    table.ForeignKey(
                        name: "FK_purchase_financial_installments_purchase_financial_plans_pu~",
                        column: x => x.purchase_financial_plan_id,
                        principalTable: "purchase_financial_plans",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "purchase_financial_plan_history",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    purchase_financial_plan_id = table.Column<Guid>(type: "uuid", nullable: false),
                    action = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    version = table.Column<long>(type: "bigint", nullable: false),
                    performed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    performed_by = table.Column<Guid>(type: "uuid", nullable: true),
                    details = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_purchase_financial_plan_history", x => x.id);
                    table.ForeignKey(
                        name: "FK_purchase_financial_plan_history_purchase_financial_plans_pu~",
                        column: x => x.purchase_financial_plan_id,
                        principalTable: "purchase_financial_plans",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_financial_payables_source",
                table: "financial_payables",
                sql: "\"source\" IN ('migration', 'manual', 'sale', 'PURCHASE_RECONCILIATION')");

            migrationBuilder.CreateIndex(
                name: "IX_purchase_financial_installments_purchase_financial_plan_id_~",
                table: "purchase_financial_installments",
                columns: new[] { "purchase_financial_plan_id", "sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_purchase_financial_plan_history_purchase_financial_plan_id",
                table: "purchase_financial_plan_history",
                column: "purchase_financial_plan_id");

            migrationBuilder.CreateIndex(
                name: "IX_purchase_financial_plans_purchase_reconciliation_id",
                table: "purchase_financial_plans",
                column: "purchase_reconciliation_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_purchase_financial_plans_tenant_id_purchase_reconciliation_~",
                table: "purchase_financial_plans",
                columns: new[] { "tenant_id", "purchase_reconciliation_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "purchase_financial_installments");

            migrationBuilder.DropTable(
                name: "purchase_financial_plan_history");

            migrationBuilder.DropTable(
                name: "purchase_financial_plans");

            migrationBuilder.DropCheckConstraint(
                name: "ck_financial_payables_source",
                table: "financial_payables");

            migrationBuilder.AddCheckConstraint(
                name: "ck_financial_payables_source",
                table: "financial_payables",
                sql: "\"source\" IN ('migration', 'manual', 'sale')");
        }
    }
}
