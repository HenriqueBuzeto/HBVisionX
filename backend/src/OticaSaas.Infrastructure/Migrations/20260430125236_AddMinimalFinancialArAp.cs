using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMinimalFinancialArAp : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TABLE IF EXISTS financial_payables CASCADE;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS financial_receivables CASCADE;");
            migrationBuilder.Sql("DROP TABLE IF EXISTS financial_receivable_sequences CASCADE;");

            migrationBuilder.CreateTable(
                name: "financial_payables",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    supplier_id = table.Column<Guid>(type: "uuid", nullable: true),
                    description = table.Column<string>(type: "text", nullable: false),
                    amount = table.Column<decimal>(type: "numeric", nullable: false),
                    issue_date = table.Column<DateOnly>(type: "date", nullable: false),
                    due_date = table.Column<DateOnly>(type: "date", nullable: false),
                    paid_date = table.Column<DateOnly>(type: "date", nullable: true),
                    status = table.Column<string>(type: "text", nullable: false, defaultValue: "open"),
                    source = table.Column<string>(type: "text", nullable: false, defaultValue: "manual"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_financial_payables", x => x.id);
                    table.CheckConstraint("ck_financial_payables_source", "\"source\" IN ('migration', 'manual', 'sale')");
                    table.CheckConstraint("ck_financial_payables_status", "\"status\" IN ('open', 'paid', 'overdue', 'canceled')");
                    table.ForeignKey(
                        name: "FK_financial_payables_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_financial_payables_suppliers_supplier_id",
                        column: x => x.supplier_id,
                        principalTable: "suppliers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "financial_receivables",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: true),
                    description = table.Column<string>(type: "text", nullable: false),
                    amount = table.Column<decimal>(type: "numeric", nullable: false),
                    issue_date = table.Column<DateOnly>(type: "date", nullable: false),
                    due_date = table.Column<DateOnly>(type: "date", nullable: false),
                    paid_date = table.Column<DateOnly>(type: "date", nullable: true),
                    status = table.Column<string>(type: "text", nullable: false, defaultValue: "open"),
                    source = table.Column<string>(type: "text", nullable: false, defaultValue: "manual"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_financial_receivables", x => x.id);
                    table.CheckConstraint("ck_financial_receivables_source", "\"source\" IN ('migration', 'manual', 'sale')");
                    table.CheckConstraint("ck_financial_receivables_status", "\"status\" IN ('open', 'paid', 'overdue', 'canceled')");
                    table.ForeignKey(
                        name: "FK_financial_receivables_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_financial_receivables_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_financial_payables_branch_id",
                table: "financial_payables",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "IX_financial_payables_supplier_id",
                table: "financial_payables",
                column: "supplier_id");

            migrationBuilder.CreateIndex(
                name: "ix_financial_payables_tenant_branch_id",
                table: "financial_payables",
                columns: new[] { "tenant_id", "branch_id" });

            migrationBuilder.CreateIndex(
                name: "ix_financial_payables_tenant_id",
                table: "financial_payables",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_financial_payables_tenant_supplier_id",
                table: "financial_payables",
                columns: new[] { "tenant_id", "supplier_id" });

            migrationBuilder.CreateIndex(
                name: "IX_financial_receivables_branch_id",
                table: "financial_receivables",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "IX_financial_receivables_customer_id",
                table: "financial_receivables",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "ix_financial_receivables_tenant_branch_id",
                table: "financial_receivables",
                columns: new[] { "tenant_id", "branch_id" });

            migrationBuilder.CreateIndex(
                name: "ix_financial_receivables_tenant_customer_id",
                table: "financial_receivables",
                columns: new[] { "tenant_id", "customer_id" });

            migrationBuilder.CreateIndex(
                name: "ix_financial_receivables_tenant_id",
                table: "financial_receivables",
                column: "tenant_id");

            migrationBuilder.CreateTable(
                name: "financial_receivable_sequences",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    year = table.Column<int>(type: "integer", nullable: false),
                    prefix = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false, defaultValue: "REC"),
                    next_number = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_financial_receivable_sequences", x => x.id);
                    table.ForeignKey(
                        name: "FK_financial_receivable_sequences_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ux_financial_receivable_sequences_tenant_branch_year",
                table: "financial_receivable_sequences",
                columns: new[] { "tenant_id", "branch_id", "year" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "financial_payables");

            migrationBuilder.DropTable(
                name: "financial_receivables");
        }
    }
}
