using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSprint1ReceivablesAndIdempotency : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "version",
                table: "financial_receivables",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<string>(
                name: "category",
                table: "cash_movements",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "cash");

            migrationBuilder.AddColumn<Guid>(
                name: "correlation_id",
                table: "cash_movements",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "terminal_id",
                table: "cash_movements",
                type: "uuid",
                nullable: true);

            migrationBuilder.Sql("DROP TABLE IF EXISTS idempotency_records CASCADE;");

            migrationBuilder.CreateTable(
                name: "idempotency_records",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    idempotency_key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    route = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    request_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    response_payload = table.Column<string>(type: "text", nullable: true),
                    response_status_code = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "processing"),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    completed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    locked_until = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_idempotency_records", x => x.id);
                });

            migrationBuilder.Sql(@"
DROP TABLE IF EXISTS receivable_payment_reversals CASCADE;
DROP TABLE IF EXISTS receivable_payment_allocations CASCADE;
DROP TABLE IF EXISTS receivable_payments CASCADE;
");

            migrationBuilder.CreateTable(
                name: "receivable_payments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    payment_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    amount_paid = table.Column<decimal>(type: "numeric", nullable: false),
                    payment_method = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    cash_session_id = table.Column<Guid>(type: "uuid", nullable: true),
                    terminal_id = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_receivable_payments", x => x.id);
                    table.ForeignKey(
                        name: "FK_receivable_payments_cash_sessions_cash_session_id",
                        column: x => x.cash_session_id,
                        principalTable: "cash_sessions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_receivable_payments_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "receivable_payment_allocations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    receivable_payment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    financial_receivable_id = table.Column<Guid>(type: "uuid", nullable: false),
                    allocated_amount = table.Column<decimal>(type: "numeric", nullable: false),
                    previous_remaining_amount = table.Column<decimal>(type: "numeric", nullable: false),
                    new_remaining_amount = table.Column<decimal>(type: "numeric", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_receivable_payment_allocations", x => x.id);
                    table.ForeignKey(
                        name: "FK_receivable_payment_allocations_financial_receivables_financ~",
                        column: x => x.financial_receivable_id,
                        principalTable: "financial_receivables",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_receivable_payment_allocations_receivable_payments_receivab~",
                        column: x => x.receivable_payment_id,
                        principalTable: "receivable_payments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "receivable_payment_reversals",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    receivable_payment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    reversal_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    reversed_amount = table.Column<decimal>(type: "numeric", nullable: false),
                    reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    authorized_by_id = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_receivable_payment_reversals", x => x.id);
                    table.ForeignKey(
                        name: "FK_receivable_payment_reversals_receivable_payments_receivable~",
                        column: x => x.receivable_payment_id,
                        principalTable: "receivable_payments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ux_idempotency_records_tenant_branch_route_key",
                table: "idempotency_records",
                columns: new[] { "tenant_id", "branch_id", "route", "idempotency_key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_receivable_payment_allocations_payment_id",
                table: "receivable_payment_allocations",
                column: "receivable_payment_id");

            migrationBuilder.CreateIndex(
                name: "ix_receivable_payment_allocations_receivable_id",
                table: "receivable_payment_allocations",
                column: "financial_receivable_id");

            migrationBuilder.CreateIndex(
                name: "ix_receivable_payment_allocations_tenant_id",
                table: "receivable_payment_allocations",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_receivable_payment_reversals_payment_id",
                table: "receivable_payment_reversals",
                column: "receivable_payment_id");

            migrationBuilder.CreateIndex(
                name: "ix_receivable_payment_reversals_tenant_id",
                table: "receivable_payment_reversals",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "IX_receivable_payments_cash_session_id",
                table: "receivable_payments",
                column: "cash_session_id");

            migrationBuilder.CreateIndex(
                name: "IX_receivable_payments_customer_id",
                table: "receivable_payments",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "ix_receivable_payments_tenant_branch_id",
                table: "receivable_payments",
                columns: new[] { "tenant_id", "branch_id" });

            migrationBuilder.CreateIndex(
                name: "ix_receivable_payments_tenant_customer_id",
                table: "receivable_payments",
                columns: new[] { "tenant_id", "customer_id" });

            migrationBuilder.CreateIndex(
                name: "ix_receivable_payments_tenant_id",
                table: "receivable_payments",
                column: "tenant_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "idempotency_records");

            migrationBuilder.DropTable(
                name: "receivable_payment_allocations");

            migrationBuilder.DropTable(
                name: "receivable_payment_reversals");

            migrationBuilder.DropTable(
                name: "receivable_payments");

            migrationBuilder.DropColumn(
                name: "version",
                table: "financial_receivables");

            migrationBuilder.DropColumn(
                name: "category",
                table: "cash_movements");

            migrationBuilder.DropColumn(
                name: "correlation_id",
                table: "cash_movements");

            migrationBuilder.DropColumn(
                name: "terminal_id",
                table: "cash_movements");
        }
    }
}
