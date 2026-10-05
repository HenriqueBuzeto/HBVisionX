using System;
using System.Collections.Generic;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    public partial class AddPurchaseReconciliationPhase4_1 : Migration
    {
        /// <inheritdoc />
                protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
DROP TABLE IF EXISTS purchase_cost_allocations CASCADE;
DROP TABLE IF EXISTS purchase_reconciliation_divergences CASCADE;
DROP TABLE IF EXISTS purchase_reconciliation_history CASCADE;
DROP TABLE IF EXISTS purchase_reconciliation_item_receipts CASCADE;
DROP TABLE IF EXISTS purchase_reconciliation_items CASCADE;
DROP TABLE IF EXISTS purchase_reconciliation_purchase_orders CASCADE;
DROP TABLE IF EXISTS purchase_reconciliation_receipts CASCADE;
DROP TABLE IF EXISTS purchase_reconciliations CASCADE;
");
            migrationBuilder.CreateTable(
                name: "purchase_cost_allocations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    purchase_reconciliation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    purchase_reconciliation_item_id = table.Column<Guid>(type: "uuid", nullable: true),
                    cost_type = table.Column<string>(type: "text", nullable: false),
                    allocation_method = table.Column<string>(type: "text", nullable: false),
                    source_amount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    allocated_amount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    allocation_basis = table.Column<string>(type: "text", nullable: true),
                    basis_value = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    percentage = table.Column<decimal>(type: "numeric(9,6)", nullable: false),
                    is_manual = table.Column<bool>(type: "boolean", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_purchase_cost_allocations", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_purchase_cost_allocations_purchase_reconciliation_id",
                table: "purchase_cost_allocations",
                column: "purchase_reconciliation_id");
            migrationBuilder.CreateIndex(
                name: "IX_purchase_cost_allocations_purchase_reconciliation_item_id",
                table: "purchase_cost_allocations",
                column: "purchase_reconciliation_item_id");
            migrationBuilder.CreateTable(
                name: "purchase_reconciliation_divergences",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    purchase_reconciliation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    purchase_reconciliation_item_id = table.Column<Guid>(type: "uuid", nullable: true),
                    code = table.Column<string>(type: "text", nullable: false),
                    category = table.Column<string>(type: "text", nullable: false),
                    description = table.Column<string>(type: "text", nullable: false),
                    severity = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    source_version = table.Column<int>(type: "integer", nullable: false),
                    detected_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    detected_by = table.Column<Guid>(type: "uuid", nullable: true),
                    resolution_type = table.Column<string>(type: "text", nullable: true),
                    resolution_reason = table.Column<string>(type: "text", nullable: true),
                    resolved_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    resolved_by = table.Column<Guid>(type: "uuid", nullable: true),
                    was_override = table.Column<bool>(type: "boolean", nullable: false),
                    invalidation_reason = table.Column<string>(type: "text", nullable: true),
                    invalidated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    invalidated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_purchase_reconciliation_divergences", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_purchase_reconciliation_divergences_purchase_reconciliatio~1",
                table: "purchase_reconciliation_divergences",
                column: "purchase_reconciliation_item_id");
            migrationBuilder.CreateIndex(
                name: "IX_purchase_reconciliation_divergences_purchase_reconciliation~",
                table: "purchase_reconciliation_divergences",
                column: "purchase_reconciliation_id");
            migrationBuilder.CreateTable(
                name: "purchase_reconciliation_history",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    purchase_reconciliation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    from_status = table.Column<string>(type: "text", nullable: false),
                    to_status = table.Column<string>(type: "text", nullable: false),
                    action = table.Column<string>(type: "text", nullable: false),
                    reason = table.Column<string>(type: "text", nullable: true),
                    performed_by = table.Column<Guid>(type: "uuid", nullable: false),
                    performed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    correlation_id = table.Column<string>(type: "text", nullable: true),
                    version = table.Column<int>(type: "integer", nullable: false),
                    metadata_json = table.Column<string>(type: "jsonb", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_purchase_reconciliation_history", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_purchase_reconciliation_history_purchase_reconciliation_id",
                table: "purchase_reconciliation_history",
                column: "purchase_reconciliation_id");
            migrationBuilder.CreateTable(
                name: "purchase_reconciliation_item_receipts",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    purchase_reconciliation_item_id = table.Column<Guid>(type: "uuid", nullable: false),
                    purchase_receipt_item_id = table.Column<Guid>(type: "uuid", nullable: false),
                    received_quantity = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    accepted_quantity = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    quarantine_quantity = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    rejected_quantity = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_purchase_reconciliation_item_receipts", x => x.id);
                    table.ForeignKey(
                        name: "FK_purchase_reconciliation_item_receipts_purchase_receipt_item~",
                        column: x => x.purchase_receipt_item_id,
                        principalTable: "purchase_receipt_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_purchase_reconciliation_item_receipts_purchase_receipt_item~",
                table: "purchase_reconciliation_item_receipts",
                column: "purchase_receipt_item_id");
            migrationBuilder.CreateIndex(
                name: "IX_purchase_reconciliation_item_receipts_purchase_reconciliati~",
                table: "purchase_reconciliation_item_receipts",
                column: "purchase_reconciliation_item_id");
            migrationBuilder.CreateTable(
                name: "purchase_reconciliation_items",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    purchase_reconciliation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: true),
                    product_variant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    primary_purchase_order_item_id = table.Column<Guid>(type: "uuid", nullable: true),
                    supplier_invoice_item_id = table.Column<Guid>(type: "uuid", nullable: true),
                    product_name_snapshot = table.Column<string>(type: "text", nullable: true),
                    variant_name_snapshot = table.Column<string>(type: "text", nullable: true),
                    sku_snapshot = table.Column<string>(type: "text", nullable: true),
                    gtin_snapshot = table.Column<string>(type: "text", nullable: true),
                    supplier_code_snapshot = table.Column<string>(type: "text", nullable: true),
                    commercial_unit_snapshot = table.Column<string>(type: "text", nullable: true),
                    stock_unit_snapshot = table.Column<string>(type: "text", nullable: true),
                    conversion_factor_snapshot = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    ordered_quantity = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    invoiced_quantity = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    received_quantity = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    accepted_quantity = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    quarantine_quantity = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    rejected_quantity = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    recognized_quantity = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    ordered_unit_price = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    invoiced_unit_price = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    recognized_unit_price = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    item_discount = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    item_additional_costs = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    final_unit_cost = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_purchase_reconciliation_items", x => x.id);
                    table.ForeignKey(
                        name: "FK_purchase_reconciliation_items_product_variants_product_vari~",
                        column: x => x.product_variant_id,
                        principalTable: "product_variants",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_purchase_reconciliation_items_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_purchase_reconciliation_items_purchase_order_items_primary_~",
                        column: x => x.primary_purchase_order_item_id,
                        principalTable: "purchase_order_items",
                        principalColumn: "id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_purchase_reconciliation_items_primary_purchase_order_item_id",
                table: "purchase_reconciliation_items",
                column: "primary_purchase_order_item_id");
            migrationBuilder.CreateIndex(
                name: "IX_purchase_reconciliation_items_product_id",
                table: "purchase_reconciliation_items",
                column: "product_id");
            migrationBuilder.CreateIndex(
                name: "IX_purchase_reconciliation_items_product_variant_id",
                table: "purchase_reconciliation_items",
                column: "product_variant_id");
            migrationBuilder.CreateIndex(
                name: "IX_purchase_reconciliation_items_purchase_reconciliation_id",
                table: "purchase_reconciliation_items",
                column: "purchase_reconciliation_id");
            migrationBuilder.CreateIndex(
                name: "IX_purchase_reconciliation_items_supplier_invoice_item_id",
                table: "purchase_reconciliation_items",
                column: "supplier_invoice_item_id");
            migrationBuilder.CreateTable(
                name: "purchase_reconciliation_purchase_orders",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    purchase_reconciliation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    purchase_order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    is_primary = table.Column<bool>(type: "boolean", nullable: false),
                    linked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    linked_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_purchase_reconciliation_purchase_orders", x => x.id);
                    table.ForeignKey(
                        name: "FK_purchase_reconciliation_purchase_orders_purchase_orders_pur~",
                        column: x => x.purchase_order_id,
                        principalTable: "purchase_orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_purchase_reconciliation_purchase_orders_purchase_order_id",
                table: "purchase_reconciliation_purchase_orders",
                column: "purchase_order_id");
            migrationBuilder.CreateIndex(
                name: "IX_purchase_reconciliation_purchase_orders_purchase_reconcilia~",
                table: "purchase_reconciliation_purchase_orders",
                column: "purchase_reconciliation_id");
            migrationBuilder.CreateIndex(
                name: "IX_purchase_reconciliation_purchase_orders_tenant_id_purchase_~",
                table: "purchase_reconciliation_purchase_orders",
                columns: new[] { "tenant_id", "purchase_reconciliation_id", "purchase_order_id" },
                unique: true);
            migrationBuilder.CreateTable(
                name: "purchase_reconciliation_receipts",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    purchase_reconciliation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    purchase_receipt_id = table.Column<Guid>(type: "uuid", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    linked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    linked_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_purchase_reconciliation_receipts", x => x.id);
                    table.ForeignKey(
                        name: "FK_purchase_reconciliation_receipts_purchase_receipts_purchase~",
                        column: x => x.purchase_receipt_id,
                        principalTable: "purchase_receipts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_purchase_reconciliation_receipts_purchase_receipt_id",
                table: "purchase_reconciliation_receipts",
                column: "purchase_receipt_id");
            migrationBuilder.CreateIndex(
                name: "IX_purchase_reconciliation_receipts_purchase_reconciliation_id",
                table: "purchase_reconciliation_receipts",
                column: "purchase_reconciliation_id");
            migrationBuilder.CreateIndex(
                name: "IX_purchase_reconciliation_receipts_tenant_id_purchase_reconci~",
                table: "purchase_reconciliation_receipts",
                columns: new[] { "tenant_id", "purchase_reconciliation_id", "purchase_receipt_id" },
                unique: true);
            migrationBuilder.CreateTable(
                name: "purchase_reconciliations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    supplier_id = table.Column<Guid>(type: "uuid", nullable: false),
                    supplier_invoice_id = table.Column<Guid>(type: "uuid", nullable: false),
                    reconciliation_cycle = table.Column<int>(type: "integer", nullable: false),
                    number = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false),
                    primary_purchase_order_id = table.Column<Guid>(type: "uuid", nullable: true),
                    creation_idempotency_key = table.Column<string>(type: "text", nullable: true),
                    posting_id = table.Column<Guid>(type: "uuid", nullable: true),
                    review_started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    review_started_by = table.Column<Guid>(type: "uuid", nullable: true),
                    submitted_for_approval_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    posted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    posted_by = table.Column<Guid>(type: "uuid", nullable: true),
                    reversed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    reversed_by = table.Column<Guid>(type: "uuid", nullable: true),
                    return_reason = table.Column<string>(type: "text", nullable: true),
                    reversal_reason = table.Column<string>(type: "text", nullable: true),
                    total_recognized_amount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    total_discounts = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    total_freight = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    total_insurance = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    total_other_expenses = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    final_acquisition_cost = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    fiscal_validation_status = table.Column<string>(type: "text", nullable: false),
                    fiscal_posting_status = table.Column<string>(type: "text", nullable: false),
                    tax_review_status = table.Column<string>(type: "text", nullable: false),
                    fiscal_provider_reference = table.Column<string>(type: "text", nullable: true),
                    fiscal_metadata_json = table.Column<string>(type: "jsonb", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_purchase_reconciliations", x => x.id);
                    table.ForeignKey(
                        name: "FK_purchase_reconciliations_purchase_orders_primary_purchase_o~",
                        column: x => x.primary_purchase_order_id,
                        principalTable: "purchase_orders",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_purchase_reconciliations_suppliers_supplier_id",
                        column: x => x.supplier_id,
                        principalTable: "suppliers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_purchase_reconciliations_primary_purchase_order_id",
                table: "purchase_reconciliations",
                column: "primary_purchase_order_id");
            migrationBuilder.CreateIndex(
                name: "IX_purchase_reconciliations_supplier_id",
                table: "purchase_reconciliations",
                column: "supplier_id");
            migrationBuilder.CreateIndex(
                name: "IX_purchase_reconciliations_supplier_invoice_id",
                table: "purchase_reconciliations",
                column: "supplier_invoice_id");
            migrationBuilder.CreateIndex(
                name: "IX_purchase_reconciliations_tenant_id_branch_id_number",
                table: "purchase_reconciliations",
                columns: new[] { "tenant_id", "branch_id", "number" },
                unique: true);
            migrationBuilder.CreateIndex(
                name: "IX_purchase_reconciliations_tenant_id_branch_id_status",
                table: "purchase_reconciliations",
                columns: new[] { "tenant_id", "branch_id", "status" });
            migrationBuilder.CreateIndex(
                name: "IX_purchase_reconciliations_tenant_id_created_at",
                table: "purchase_reconciliations",
                columns: new[] { "tenant_id", "created_at" });
            migrationBuilder.CreateIndex(
                name: "IX_purchase_reconciliations_tenant_id_status_updated_at",
                table: "purchase_reconciliations",
                columns: new[] { "tenant_id", "status", "updated_at" });
            migrationBuilder.CreateIndex(
                name: "IX_purchase_reconciliations_tenant_id_supplier_id",
                table: "purchase_reconciliations",
                columns: new[] { "tenant_id", "supplier_id" });
            migrationBuilder.CreateIndex(
                name: "IX_purchase_reconciliations_tenant_id_supplier_invoice_id_reco~",
                table: "purchase_reconciliations",
                columns: new[] { "tenant_id", "supplier_invoice_id", "reconciliation_cycle" },
                unique: true);
            migrationBuilder.CreateIndex(
                name: "IX_purchase_reconciliations_tenant_id_updated_at",
                table: "purchase_reconciliations",
                columns: new[] { "tenant_id", "updated_at" });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "purchase_cost_allocations");
            migrationBuilder.DropTable(name: "purchase_reconciliation_divergences");
            migrationBuilder.DropTable(name: "purchase_reconciliation_history");
            migrationBuilder.DropTable(name: "purchase_reconciliation_item_receipts");
            migrationBuilder.DropTable(name: "purchase_reconciliation_items");
            migrationBuilder.DropTable(name: "purchase_reconciliation_purchase_orders");
            migrationBuilder.DropTable(name: "purchase_reconciliation_receipts");
            migrationBuilder.DropTable(name: "purchase_reconciliations");
        }
    }
}
