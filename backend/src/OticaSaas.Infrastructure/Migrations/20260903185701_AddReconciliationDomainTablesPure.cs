using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddReconciliationDomainTablesPure : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "acquirer_reconciliation_groups",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    notes = table.Column<string>(type: "text", nullable: false),
                    is_auto_reconciled = table.Column<bool>(type: "boolean", nullable: false),
                    reconciled_by = table.Column<Guid>(type: "uuid", nullable: false),
                    reconciled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    is_reversed = table.Column<bool>(type: "boolean", nullable: false),
                    reversed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    reversed_by = table.Column<Guid>(type: "uuid", nullable: true),
                    reverse_reason = table.Column<string>(type: "text", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_acquirer_reconciliation_groups", x => x.id);
                    table.ForeignKey(
                        name: "FK_acquirer_reconciliation_groups_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "acquirer_statement_imports",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    acquirer_name = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    merchant_id = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    file_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    file_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    payload_raw = table.Column<string>(type: "text", nullable: false),
                    item_count = table.Column<int>(type: "integer", nullable: false),
                    imported_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    imported_by = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_acquirer_statement_imports", x => x.id);
                    table.ForeignKey(
                        name: "FK_acquirer_statement_imports_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "bank_reconciliation_groups",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    notes = table.Column<string>(type: "text", nullable: false),
                    is_auto_reconciled = table.Column<bool>(type: "boolean", nullable: false),
                    reconciled_by = table.Column<Guid>(type: "uuid", nullable: false),
                    reconciled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    is_reversed = table.Column<bool>(type: "boolean", nullable: false),
                    reversed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    reversed_by = table.Column<Guid>(type: "uuid", nullable: true),
                    reverse_reason = table.Column<string>(type: "text", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bank_reconciliation_groups", x => x.id);
                    table.ForeignKey(
                        name: "FK_bank_reconciliation_groups_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "bank_statement_imports",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    bank_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    file_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    file_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    format = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    payload_raw = table.Column<string>(type: "text", nullable: false),
                    item_count = table.Column<int>(type: "integer", nullable: false),
                    imported_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    imported_by = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bank_statement_imports", x => x.id);
                    table.ForeignKey(
                        name: "FK_bank_statement_imports_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "card_settlements_expected",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sale_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sale_payment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    acquirer_name = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    merchant_id = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    nsu = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    authorization_code = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    pix_end_to_end_id = table.Column<string>(type: "text", nullable: true),
                    installment_number = table.Column<int>(type: "integer", nullable: false),
                    total_installments = table.Column<int>(type: "integer", nullable: false),
                    gross_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    contracted_mdr_rate = table.Column<decimal>(type: "numeric(8,4)", precision: 8, scale: 4, nullable: false),
                    expected_mdr_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    expected_anticipation_fee_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    expected_net_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    settled_net_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    sale_date = table.Column<DateOnly>(type: "date", nullable: false),
                    expected_due_date = table.Column<DateOnly>(type: "date", nullable: false),
                    actual_settlement_date = table.Column<DateOnly>(type: "date", nullable: true),
                    status = table.Column<int>(type: "integer", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_card_settlements_expected", x => x.id);
                    table.ForeignKey(
                        name: "FK_card_settlements_expected_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_card_settlements_expected_sale_payments_sale_payment_id",
                        column: x => x.sale_payment_id,
                        principalTable: "sale_payments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_card_settlements_expected_sales_sale_id",
                        column: x => x.sale_id,
                        principalTable: "sales",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "financial_payable_payments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    financial_payable_id = table.Column<Guid>(type: "uuid", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    discount_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m),
                    interest_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m),
                    penalty_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m),
                    paid_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    payment_method = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    cash_account_id = table.Column<Guid>(type: "uuid", nullable: true),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    idempotency_key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    external_reference = table.Column<string>(type: "text", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_financial_payable_payments", x => x.id);
                    table.ForeignKey(
                        name: "FK_financial_payable_payments_financial_payables_financial_pay~",
                        column: x => x.financial_payable_id,
                        principalTable: "financial_payables",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "financial_receivable_payments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    financial_receivable_id = table.Column<Guid>(type: "uuid", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    discount_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m),
                    interest_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m),
                    penalty_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m),
                    paid_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    payment_method = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    idempotency_key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    external_reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_financial_receivable_payments", x => x.id);
                    table.ForeignKey(
                        name: "FK_financial_receivable_payments_financial_receivables_financi~",
                        column: x => x.financial_receivable_id,
                        principalTable: "financial_receivables",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "acquirer_statement_items",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    import_id = table.Column<Guid>(type: "uuid", nullable: false),
                    acquirer_name = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    merchant_id = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    nsu = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    authorization_code = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    pix_end_to_end_id = table.Column<string>(type: "text", nullable: true),
                    installment_number = table.Column<int>(type: "integer", nullable: false),
                    gross_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    mdr_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    anticipation_fee_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    net_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    fee_discrepancy_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    transaction_date = table.Column<DateOnly>(type: "date", nullable: false),
                    settlement_date = table.Column<DateOnly>(type: "date", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    ignore_reason = table.Column<string>(type: "text", nullable: true),
                    ignored_by = table.Column<Guid>(type: "uuid", nullable: true),
                    ignored_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_acquirer_statement_items", x => x.id);
                    table.ForeignKey(
                        name: "FK_acquirer_statement_items_acquirer_statement_imports_import_~",
                        column: x => x.import_id,
                        principalTable: "acquirer_statement_imports",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_acquirer_statement_items_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "bank_statement_items",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    bank_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    import_id = table.Column<Guid>(type: "uuid", nullable: false),
                    fit_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    tx_date = table.Column<DateOnly>(type: "date", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    memo = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    check_num = table.Column<string>(type: "text", nullable: true),
                    payee_name = table.Column<string>(type: "text", nullable: true),
                    status = table.Column<int>(type: "integer", nullable: false),
                    ignore_reason = table.Column<string>(type: "text", nullable: true),
                    ignored_by = table.Column<Guid>(type: "uuid", nullable: true),
                    ignored_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bank_statement_items", x => x.id);
                    table.ForeignKey(
                        name: "FK_bank_statement_items_bank_statement_imports_import_id",
                        column: x => x.import_id,
                        principalTable: "bank_statement_imports",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_bank_statement_items_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "financial_payable_payment_reversals",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    financial_payable_id = table.Column<Guid>(type: "uuid", nullable: false),
                    financial_payable_payment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    reverted_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    reverted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_financial_payable_payment_reversals", x => x.id);
                    table.ForeignKey(
                        name: "FK_financial_payable_payment_reversals_financial_payable_payme~",
                        column: x => x.financial_payable_payment_id,
                        principalTable: "financial_payable_payments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_financial_payable_payment_reversals_financial_payables_fina~",
                        column: x => x.financial_payable_id,
                        principalTable: "financial_payables",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "financial_receivable_payment_reversals",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    financial_receivable_payment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    financial_receivable_id = table.Column<Guid>(type: "uuid", nullable: false),
                    reverted_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    reverted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    reason = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_financial_receivable_payment_reversals", x => x.id);
                    table.ForeignKey(
                        name: "FK_financial_receivable_payment_reversals_financial_receivable~",
                        column: x => x.financial_receivable_id,
                        principalTable: "financial_receivables",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_financial_receivable_payment_reversals_financial_receivabl~1",
                        column: x => x.financial_receivable_payment_id,
                        principalTable: "financial_receivable_payments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "acquirer_reconciliation_links",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    group_id = table.Column<Guid>(type: "uuid", nullable: false),
                    acquirer_statement_item_id = table.Column<Guid>(type: "uuid", nullable: false),
                    card_settlement_expected_id = table.Column<Guid>(type: "uuid", nullable: false),
                    cash_movement_id = table.Column<Guid>(type: "uuid", nullable: true),
                    reconciled_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    mdr_discrepancy = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    confidence_score = table.Column<int>(type: "integer", nullable: false),
                    match_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_acquirer_reconciliation_links", x => x.id);
                    table.ForeignKey(
                        name: "FK_acquirer_reconciliation_links_acquirer_reconciliation_group~",
                        column: x => x.group_id,
                        principalTable: "acquirer_reconciliation_groups",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_acquirer_reconciliation_links_acquirer_statement_items_acqu~",
                        column: x => x.acquirer_statement_item_id,
                        principalTable: "acquirer_statement_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_acquirer_reconciliation_links_card_settlements_expected_car~",
                        column: x => x.card_settlement_expected_id,
                        principalTable: "card_settlements_expected",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_acquirer_reconciliation_links_cash_movements_cash_movement_~",
                        column: x => x.cash_movement_id,
                        principalTable: "cash_movements",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "bank_reconciliation_links",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    group_id = table.Column<Guid>(type: "uuid", nullable: false),
                    statement_item_id = table.Column<Guid>(type: "uuid", nullable: false),
                    cash_movement_id = table.Column<Guid>(type: "uuid", nullable: true),
                    amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    confidence_score = table.Column<int>(type: "integer", nullable: false),
                    match_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bank_reconciliation_links", x => x.id);
                    table.ForeignKey(
                        name: "FK_bank_reconciliation_links_bank_reconciliation_groups_group_~",
                        column: x => x.group_id,
                        principalTable: "bank_reconciliation_groups",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_bank_reconciliation_links_bank_statement_items_statement_it~",
                        column: x => x.statement_item_id,
                        principalTable: "bank_statement_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_bank_reconciliation_links_cash_movements_cash_movement_id",
                        column: x => x.cash_movement_id,
                        principalTable: "cash_movements",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.Sql(@"
DO $$
BEGIN
    IF EXISTS (
        SELECT 1 FROM information_schema.columns 
        WHERE table_name = 'migration_imported_entities' AND column_name = 'tenant_id'
    ) THEN
        CREATE INDEX IF NOT EXISTS ix_migration_imported_entities_tenant_id ON migration_imported_entities (tenant_id);
    END IF;
END $$;
");

            migrationBuilder.Sql(@"
DO $$
BEGIN
    ALTER TABLE financial_receivables DROP CONSTRAINT IF EXISTS ck_financial_receivables_status;
    ALTER TABLE financial_receivables ADD CONSTRAINT ck_financial_receivables_status CHECK (""status"" IN ('open', 'OPEN', 'partially_paid', 'PARTIALLY_PAID', 'paid', 'PAID', 'overdue', 'OVERDUE', 'canceled', 'CANCELED'));

    ALTER TABLE financial_payables DROP CONSTRAINT IF EXISTS ck_financial_payables_status;
    ALTER TABLE financial_payables ADD CONSTRAINT ck_financial_payables_status CHECK (""status"" IN ('open', 'OPEN', 'partially_paid', 'PARTIALLY_PAID', 'paid', 'PAID', 'overdue', 'OVERDUE', 'canceled', 'CANCELED'));
END $$;
");

            migrationBuilder.CreateIndex(
                name: "IX_acquirer_reconciliation_groups_branch_id",
                table: "acquirer_reconciliation_groups",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "ix_acquirer_reconciliation_groups_tenant_branch",
                table: "acquirer_reconciliation_groups",
                columns: new[] { "tenant_id", "branch_id" });

            migrationBuilder.CreateIndex(
                name: "ix_acquirer_reconciliation_links_acquirer_item",
                table: "acquirer_reconciliation_links",
                columns: new[] { "tenant_id", "acquirer_statement_item_id" });

            migrationBuilder.CreateIndex(
                name: "IX_acquirer_reconciliation_links_acquirer_statement_item_id",
                table: "acquirer_reconciliation_links",
                column: "acquirer_statement_item_id");

            migrationBuilder.CreateIndex(
                name: "ix_acquirer_reconciliation_links_card_expected",
                table: "acquirer_reconciliation_links",
                columns: new[] { "tenant_id", "card_settlement_expected_id" });

            migrationBuilder.CreateIndex(
                name: "IX_acquirer_reconciliation_links_card_settlement_expected_id",
                table: "acquirer_reconciliation_links",
                column: "card_settlement_expected_id");

            migrationBuilder.CreateIndex(
                name: "IX_acquirer_reconciliation_links_cash_movement_id",
                table: "acquirer_reconciliation_links",
                column: "cash_movement_id");

            migrationBuilder.CreateIndex(
                name: "IX_acquirer_reconciliation_links_group_id",
                table: "acquirer_reconciliation_links",
                column: "group_id");

            migrationBuilder.CreateIndex(
                name: "ix_acquirer_reconciliation_links_tenant_group",
                table: "acquirer_reconciliation_links",
                columns: new[] { "tenant_id", "group_id" });

            migrationBuilder.CreateIndex(
                name: "IX_acquirer_statement_imports_branch_id",
                table: "acquirer_statement_imports",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "ux_acquirer_statement_imports_unique_hash",
                table: "acquirer_statement_imports",
                columns: new[] { "tenant_id", "branch_id", "acquirer_name", "merchant_id", "file_hash" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_acquirer_statement_items_branch_id",
                table: "acquirer_statement_items",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "IX_acquirer_statement_items_import_id",
                table: "acquirer_statement_items",
                column: "import_id");

            migrationBuilder.CreateIndex(
                name: "ix_acquirer_statement_items_settlement_date",
                table: "acquirer_statement_items",
                columns: new[] { "tenant_id", "settlement_date" });

            migrationBuilder.CreateIndex(
                name: "ix_acquirer_statement_items_status",
                table: "acquirer_statement_items",
                columns: new[] { "tenant_id", "branch_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ux_acquirer_statement_items_unique_scope",
                table: "acquirer_statement_items",
                columns: new[] { "tenant_id", "branch_id", "acquirer_name", "merchant_id", "nsu", "authorization_code", "installment_number", "settlement_date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_bank_reconciliation_groups_branch_id",
                table: "bank_reconciliation_groups",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "ix_bank_reconciliation_groups_tenant_branch",
                table: "bank_reconciliation_groups",
                columns: new[] { "tenant_id", "branch_id" });

            migrationBuilder.CreateIndex(
                name: "IX_bank_reconciliation_links_cash_movement_id",
                table: "bank_reconciliation_links",
                column: "cash_movement_id");

            migrationBuilder.CreateIndex(
                name: "IX_bank_reconciliation_links_group_id",
                table: "bank_reconciliation_links",
                column: "group_id");

            migrationBuilder.CreateIndex(
                name: "IX_bank_reconciliation_links_statement_item_id",
                table: "bank_reconciliation_links",
                column: "statement_item_id");

            migrationBuilder.CreateIndex(
                name: "ix_bank_reconciliation_links_tenant_cash_movement",
                table: "bank_reconciliation_links",
                columns: new[] { "tenant_id", "cash_movement_id" });

            migrationBuilder.CreateIndex(
                name: "ix_bank_reconciliation_links_tenant_group",
                table: "bank_reconciliation_links",
                columns: new[] { "tenant_id", "group_id" });

            migrationBuilder.CreateIndex(
                name: "ix_bank_reconciliation_links_tenant_statement_item",
                table: "bank_reconciliation_links",
                columns: new[] { "tenant_id", "statement_item_id" });

            migrationBuilder.CreateIndex(
                name: "IX_bank_statement_imports_branch_id",
                table: "bank_statement_imports",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "ux_bank_statement_imports_tenant_branch_account_hash",
                table: "bank_statement_imports",
                columns: new[] { "tenant_id", "branch_id", "bank_account_id", "file_hash" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_bank_statement_items_branch_id",
                table: "bank_statement_items",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "IX_bank_statement_items_import_id",
                table: "bank_statement_items",
                column: "import_id");

            migrationBuilder.CreateIndex(
                name: "ix_bank_statement_items_tenant_account_date",
                table: "bank_statement_items",
                columns: new[] { "tenant_id", "bank_account_id", "tx_date" });

            migrationBuilder.CreateIndex(
                name: "ix_bank_statement_items_tenant_branch_status",
                table: "bank_statement_items",
                columns: new[] { "tenant_id", "branch_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ux_bank_statement_items_tenant_branch_account_fitid",
                table: "bank_statement_items",
                columns: new[] { "tenant_id", "branch_id", "bank_account_id", "fit_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_card_settlements_expected_branch_id",
                table: "card_settlements_expected",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "ix_card_settlements_expected_due_date",
                table: "card_settlements_expected",
                columns: new[] { "tenant_id", "expected_due_date" });

            migrationBuilder.CreateIndex(
                name: "IX_card_settlements_expected_sale_id",
                table: "card_settlements_expected",
                column: "sale_id");

            migrationBuilder.CreateIndex(
                name: "IX_card_settlements_expected_sale_payment_id",
                table: "card_settlements_expected",
                column: "sale_payment_id");

            migrationBuilder.CreateIndex(
                name: "ix_card_settlements_expected_status",
                table: "card_settlements_expected",
                columns: new[] { "tenant_id", "branch_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ux_card_settlements_expected_unique_scope",
                table: "card_settlements_expected",
                columns: new[] { "tenant_id", "branch_id", "acquirer_name", "merchant_id", "nsu", "authorization_code", "installment_number", "expected_due_date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_financial_payable_payment_reversals_financial_payable_id",
                table: "financial_payable_payment_reversals",
                column: "financial_payable_id");

            migrationBuilder.CreateIndex(
                name: "IX_financial_payable_payment_reversals_financial_payable_payme~",
                table: "financial_payable_payment_reversals",
                column: "financial_payable_payment_id");

            migrationBuilder.CreateIndex(
                name: "IX_financial_payable_payment_reversals_tenant_id_branch_id_fin~",
                table: "financial_payable_payment_reversals",
                columns: new[] { "tenant_id", "branch_id", "financial_payable_id" });

            migrationBuilder.CreateIndex(
                name: "IX_financial_payable_payments_financial_payable_id",
                table: "financial_payable_payments",
                column: "financial_payable_id");

            migrationBuilder.CreateIndex(
                name: "IX_financial_payable_payments_tenant_id_branch_id_financial_pa~",
                table: "financial_payable_payments",
                columns: new[] { "tenant_id", "branch_id", "financial_payable_id" });

            migrationBuilder.CreateIndex(
                name: "IX_financial_receivable_payment_reversals_financial_receivabl~1",
                table: "financial_receivable_payment_reversals",
                column: "financial_receivable_payment_id");

            migrationBuilder.CreateIndex(
                name: "IX_financial_receivable_payment_reversals_financial_receivable~",
                table: "financial_receivable_payment_reversals",
                column: "financial_receivable_id");

            migrationBuilder.CreateIndex(
                name: "ix_financial_receivable_payment_reversals_tenant_branch_receivable",
                table: "financial_receivable_payment_reversals",
                columns: new[] { "tenant_id", "branch_id", "financial_receivable_id" });

            migrationBuilder.CreateIndex(
                name: "IX_financial_receivable_payments_financial_receivable_id",
                table: "financial_receivable_payments",
                column: "financial_receivable_id");

            migrationBuilder.CreateIndex(
                name: "ix_financial_receivable_payments_tenant_branch_receivable",
                table: "financial_receivable_payments",
                columns: new[] { "tenant_id", "branch_id", "financial_receivable_id" });

            migrationBuilder.Sql("CREATE UNIQUE INDEX IF NOT EXISTS ux_financial_receivable_payments_tenant_idempotency ON financial_receivable_payments (tenant_id, idempotency_key);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "financial_payable_payment_reversals");

            migrationBuilder.DropTable(
                name: "financial_receivable_payment_reversals");

            migrationBuilder.DropTable(
                name: "financial_payable_payments");

            migrationBuilder.DropTable(
                name: "financial_receivable_payments");

            migrationBuilder.DropTable(
                name: "acquirer_reconciliation_links");

            migrationBuilder.DropTable(
                name: "bank_reconciliation_links");

            migrationBuilder.DropTable(
                name: "acquirer_reconciliation_groups");

            migrationBuilder.DropTable(
                name: "acquirer_statement_items");

            migrationBuilder.DropTable(
                name: "card_settlements_expected");

            migrationBuilder.DropTable(
                name: "bank_reconciliation_groups");

            migrationBuilder.DropTable(
                name: "bank_statement_items");

            migrationBuilder.DropTable(
                name: "acquirer_statement_imports");

            migrationBuilder.DropTable(
                name: "bank_statement_imports");
        }
    }
}
