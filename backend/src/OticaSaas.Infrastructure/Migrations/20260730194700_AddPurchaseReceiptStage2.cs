using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

using Microsoft.EntityFrameworkCore.Infrastructure;

namespace OticaSaas.Infrastructure.Migrations
{
    [DbContext(typeof(OticaSaas.Infrastructure.Persistence.AppDbContext))]
    [Migration("20260730194700_AddPurchaseReceiptStage2")]
    public partial class AddPurchaseReceiptStage2 : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
DROP TABLE IF EXISTS purchase_receipt_status_histories CASCADE;
DROP TABLE IF EXISTS purchase_receipt_reversals CASCADE;
DROP TABLE IF EXISTS purchase_receipt_manual_approvals CASCADE;
DROP TABLE IF EXISTS purchase_receipt_exceptions CASCADE;
DROP TABLE IF EXISTS purchase_receipt_tolerance_policies CASCADE;
DROP TABLE IF EXISTS purchase_receipt_item_dispositions CASCADE;
DROP TABLE IF EXISTS purchase_receipt_items CASCADE;
DROP TABLE IF EXISTS purchase_receipts CASCADE;
DROP TABLE IF EXISTS purchase_receipt_sequences CASCADE;
DROP TABLE IF EXISTS stock_location_balances CASCADE;
DROP TABLE IF EXISTS warehouses CASCADE;
");
            // StockMovement extensions
            migrationBuilder.AddColumn<string>(name: "cost_status", table: "stock_movements", type: "character varying(30)", nullable: false, defaultValue: "PROVISIONAL");
            migrationBuilder.AddColumn<Guid>(name: "original_stock_movement_id", table: "stock_movements", type: "uuid", nullable: true);
            migrationBuilder.AddColumn<Guid>(name: "purchase_receipt_reversal_id", table: "stock_movements", type: "uuid", nullable: true);
            migrationBuilder.AddColumn<string>(name: "movement_operation_key", table: "stock_movements", type: "character varying(150)", nullable: true);

            migrationBuilder.CreateIndex(
                name: "ux_stock_movements_operation_key",
                table: "stock_movements",
                column: "movement_operation_key",
                unique: true,
                filter: "movement_operation_key IS NOT NULL");

            // PurchaseOrder extension
            migrationBuilder.AddColumn<int>(name: "pre_receiving_status", table: "purchase_orders", type: "integer", nullable: true);

            // warehouses
            migrationBuilder.CreateTable(
                name: "warehouses",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "STANDARD"),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_warehouses", x => x.id);
                });

            // stock_location_balances
            migrationBuilder.CreateTable(
                name: "stock_location_balances",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    warehouse_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_variant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    physical_qty = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false, defaultValue: 0m),
                    blocked_qty = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false, defaultValue: 0m)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_stock_location_balances", x => x.id);
                    table.CheckConstraint("ck_stock_location_balance_physical_qty", "physical_qty >= 0");
                    table.CheckConstraint("ck_stock_location_balance_blocked_qty", "blocked_qty >= 0");
                    table.CheckConstraint("ck_stock_location_balance_blocked_physical", "blocked_qty <= physical_qty");
                });

            migrationBuilder.CreateIndex(
                name: "ux_stock_location_balance_with_variant",
                table: "stock_location_balances",
                columns: new[] { "tenant_id", "branch_id", "warehouse_id", "product_id", "product_variant_id" },
                unique: true,
                filter: "product_variant_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ux_stock_location_balance_without_variant",
                table: "stock_location_balances",
                columns: new[] { "tenant_id", "branch_id", "warehouse_id", "product_id" },
                unique: true,
                filter: "product_variant_id IS NULL");

            // purchase_receipt_sequences
            migrationBuilder.CreateTable(
                name: "purchase_receipt_sequences",
                columns: table => new
                {
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    year = table.Column<int>(type: "integer", nullable: false),
                    last_number = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_purchase_receipt_sequences", x => new { x.tenant_id, x.branch_id, x.year });
                });

            // purchase_receipts
            migrationBuilder.CreateTable(
                name: "purchase_receipts",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    source_type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "PURCHASE_ORDER"),
                    purchase_order_id = table.Column<Guid>(type: "uuid", nullable: true),
                    manual_authorization_id = table.Column<Guid>(type: "uuid", nullable: true),
                    receipt_number = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    received_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    received_by_id = table.Column<Guid>(type: "uuid", nullable: true),
                    carrier_id = table.Column<Guid>(type: "uuid", nullable: true),
                    volumes_count = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    notes = table.Column<string>(type: "text", nullable: true),
                    version = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_purchase_receipts", x => x.id);
                    table.CheckConstraint("ck_purchase_receipt_volumes_count", "volumes_count >= 0");
                });

            migrationBuilder.CreateIndex(
                name: "ux_purchase_receipts_number",
                table: "purchase_receipts",
                columns: new[] { "tenant_id", "branch_id", "receipt_number" },
                unique: true);

            // purchase_receipt_items
            migrationBuilder.CreateTable(
                name: "purchase_receipt_items",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    purchase_receipt_id = table.Column<Guid>(type: "uuid", nullable: false),
                    purchase_order_item_id = table.Column<Guid>(type: "uuid", nullable: true),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_variant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    supplier_product_code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    description = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    purchase_unit_of_measure = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false, defaultValue: "UN"),
                    stock_unit_of_measure = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false, defaultValue: "UN"),
                    conversion_factor = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false, defaultValue: 1m),
                    quantity_physically_received = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false, defaultValue: 0m),
                    quantity_in_stock_unit = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false, defaultValue: 0m),
                    expected_unit_cost = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false, defaultValue: 0m)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_purchase_receipt_items", x => x.id);
                    table.CheckConstraint("ck_purchase_receipt_item_physically_received", "quantity_physically_received >= 0");
                    table.CheckConstraint("ck_purchase_receipt_item_in_stock_unit", "quantity_in_stock_unit >= 0");
                    table.CheckConstraint("ck_purchase_receipt_item_conversion_factor", "conversion_factor > 0");
                });

            // purchase_receipt_item_dispositions
            migrationBuilder.CreateTable(
                name: "purchase_receipt_item_dispositions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    purchase_receipt_item_id = table.Column<Guid>(type: "uuid", nullable: false),
                    disposition_type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "ACCEPTED"),
                    quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    warehouse_id = table.Column<Guid>(type: "uuid", nullable: true),
                    reason_id = table.Column<Guid>(type: "uuid", nullable: true),
                    notes = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_purchase_receipt_item_dispositions", x => x.id);
                });

            // purchase_receipt_tolerance_policies
            migrationBuilder.CreateTable(
                name: "purchase_receipt_tolerance_policies",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: true),
                    supplier_id = table.Column<Guid>(type: "uuid", nullable: true),
                    category_id = table.Column<Guid>(type: "uuid", nullable: true),
                    product_id = table.Column<Guid>(type: "uuid", nullable: true),
                    tolerance_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "PERCENTAGE"),
                    tolerance_value = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false, defaultValue: 0m),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_purchase_receipt_tolerance_policies", x => x.id);
                    table.CheckConstraint("ck_purchase_receipt_tolerance_policy_tolerance_value", "tolerance_value >= 0");
                });

            // purchase_receipt_exceptions
            migrationBuilder.CreateTable(
                name: "purchase_receipt_exceptions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    purchase_receipt_id = table.Column<Guid>(type: "uuid", nullable: false),
                    purchase_receipt_item_id = table.Column<Guid>(type: "uuid", nullable: false),
                    exception_type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "OVER_RECEIPT"),
                    excess_quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    tolerance_policy_id = table.Column<Guid>(type: "uuid", nullable: true),
                    tolerance_type_snapshot = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    tolerance_value_snapshot = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    allowed_quantity_snapshot = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    pending_quantity_snapshot = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    physically_received_quantity_snapshot = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    receipt_version = table.Column<long>(type: "bigint", nullable: false),
                    requested_reason = table.Column<string>(type: "text", nullable: true),
                    was_override = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "PENDING"),
                    requested_by = table.Column<Guid>(type: "uuid", nullable: false),
                    requested_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    decided_by = table.Column<Guid>(type: "uuid", nullable: true),
                    decided_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    decision_reason = table.Column<string>(type: "text", nullable: true),
                    invalidated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    invalidated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    invalidation_reason = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_purchase_receipt_exceptions", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ux_purchase_receipt_exceptions_active",
                table: "purchase_receipt_exceptions",
                columns: new[] { "tenant_id", "purchase_receipt_item_id" },
                unique: true,
                filter: "status = 'PENDING'");

            // purchase_receipt_manual_approvals
            migrationBuilder.CreateTable(
                name: "purchase_receipt_manual_approvals",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    purchase_receipt_id = table.Column<Guid>(type: "uuid", nullable: false),
                    receipt_version = table.Column<long>(type: "bigint", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "PENDING"),
                    requested_by = table.Column<Guid>(type: "uuid", nullable: false),
                    requested_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    request_reason = table.Column<string>(type: "text", nullable: true),
                    decided_by = table.Column<Guid>(type: "uuid", nullable: true),
                    decided_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    decision_reason = table.Column<string>(type: "text", nullable: true),
                    is_override = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    invalidated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    invalidated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    invalidation_reason = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_purchase_receipt_manual_approvals", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ux_purchase_receipt_manual_approvals_active",
                table: "purchase_receipt_manual_approvals",
                columns: new[] { "tenant_id", "purchase_receipt_id" },
                unique: true,
                filter: "status = 'PENDING'");

            // purchase_receipt_reversals
            migrationBuilder.CreateTable(
                name: "purchase_receipt_reversals",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    purchase_receipt_id = table.Column<Guid>(type: "uuid", nullable: false),
                    posting_id = table.Column<Guid>(type: "uuid", nullable: false),
                    reason = table.Column<string>(type: "text", nullable: false),
                    executed_by = table.Column<Guid>(type: "uuid", nullable: false),
                    executed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "POSTED"),
                    failure_reason = table.Column<string>(type: "text", nullable: true),
                    version = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_purchase_receipt_reversals", x => x.id);
                });

            // purchase_receipt_status_histories
            migrationBuilder.CreateTable(
                name: "purchase_receipt_status_histories",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    purchase_receipt_id = table.Column<Guid>(type: "uuid", nullable: false),
                    previous_status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    next_status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    changed_by = table.Column<Guid>(type: "uuid", nullable: false),
                    changed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    reason = table.Column<string>(type: "text", nullable: true),
                    receipt_version = table.Column<long>(type: "bigint", nullable: false),
                    correlation_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_purchase_receipt_status_histories", x => x.id);
                });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "purchase_receipt_status_histories");
            migrationBuilder.DropTable(name: "purchase_receipt_reversals");
            migrationBuilder.DropTable(name: "purchase_receipt_manual_approvals");
            migrationBuilder.DropTable(name: "purchase_receipt_exceptions");
            migrationBuilder.DropTable(name: "purchase_receipt_tolerance_policies");
            migrationBuilder.DropTable(name: "purchase_receipt_item_dispositions");
            migrationBuilder.DropTable(name: "purchase_receipt_items");
            migrationBuilder.DropTable(name: "purchase_receipts");
            migrationBuilder.DropTable(name: "purchase_receipt_sequences");
            migrationBuilder.DropTable(name: "stock_location_balances");
            migrationBuilder.DropTable(name: "warehouses");

            migrationBuilder.DropColumn(name: "pre_receiving_status", table: "purchase_orders");

            migrationBuilder.DropIndex(name: "ux_stock_movements_operation_key", table: "stock_movements");
            migrationBuilder.DropColumn(name: "cost_status", table: "stock_movements");
            migrationBuilder.DropColumn(name: "original_stock_movement_id", table: "stock_movements");
            migrationBuilder.DropColumn(name: "purchase_receipt_reversal_id", table: "stock_movements");
            migrationBuilder.DropColumn(name: "movement_operation_key", table: "stock_movements");
        }
    }
}
