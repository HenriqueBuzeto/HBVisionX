using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

using Microsoft.EntityFrameworkCore.Infrastructure;

namespace OticaSaas.Infrastructure.Migrations
{
    [DbContext(typeof(OticaSaas.Infrastructure.Persistence.AppDbContext))]
    [Migration("20260730191500_UpdatePurchaseOrderStage1")]
    public partial class UpdatePurchaseOrderStage1 : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
DROP TABLE IF EXISTS purchase_order_status_histories CASCADE;
DROP TABLE IF EXISTS purchase_order_approvals CASCADE;
DROP TABLE IF EXISTS purchase_approval_policies CASCADE;
DROP TABLE IF EXISTS purchase_order_sequences CASCADE;
");
            // purchase_orders additions
            migrationBuilder.AddColumn<string>(name: "order_number", table: "purchase_orders", type: "character varying(50)", maxLength: 50, nullable: false, defaultValue: "");
            migrationBuilder.AddColumn<long>(name: "version", table: "purchase_orders", type: "bigint", nullable: false, defaultValue: 1L);
            migrationBuilder.AddColumn<string>(name: "order_type", table: "purchase_orders", type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "STOCK_PRODUCT");
            migrationBuilder.AddColumn<string>(name: "priority", table: "purchase_orders", type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "NORMAL");
            migrationBuilder.AddColumn<DateTimeOffset>(name: "issued_at", table: "purchase_orders", type: "timestamp with time zone", nullable: false, defaultValue: DateTimeOffset.UtcNow);
            migrationBuilder.AddColumn<DateOnly>(name: "estimated_delivery_date", table: "purchase_orders", type: "date", nullable: true);
            migrationBuilder.AddColumn<Guid>(name: "buyer_id", table: "purchase_orders", type: "uuid", nullable: false, defaultValue: Guid.Empty);
            migrationBuilder.AddColumn<Guid>(name: "cost_center_id", table: "purchase_orders", type: "uuid", nullable: true);
            migrationBuilder.AddColumn<string>(name: "payment_condition", table: "purchase_orders", type: "text", nullable: true);
            migrationBuilder.AddColumn<string>(name: "external_reference", table: "purchase_orders", type: "character varying(100)", maxLength: 100, nullable: true);
            
            migrationBuilder.AddColumn<decimal>(name: "subtotal_amount", table: "purchase_orders", type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m);
            migrationBuilder.AddColumn<decimal>(name: "items_discount_amount", table: "purchase_orders", type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m);
            migrationBuilder.AddColumn<decimal>(name: "general_discount_amount", table: "purchase_orders", type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m);
            migrationBuilder.AddColumn<decimal>(name: "freight_amount", table: "purchase_orders", type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m);
            migrationBuilder.AddColumn<decimal>(name: "insurance_amount", table: "purchase_orders", type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m);
            migrationBuilder.AddColumn<decimal>(name: "other_expenses_amount", table: "purchase_orders", type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m);
            migrationBuilder.AddColumn<decimal>(name: "estimated_taxes_amount", table: "purchase_orders", type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m);

            migrationBuilder.AddColumn<string>(name: "internal_notes", table: "purchase_orders", type: "text", nullable: true);
            migrationBuilder.AddColumn<string>(name: "supplier_notes", table: "purchase_orders", type: "text", nullable: true);
            migrationBuilder.AddColumn<string>(name: "rejection_reason", table: "purchase_orders", type: "text", nullable: true);
            migrationBuilder.AddColumn<string>(name: "cancellation_reason", table: "purchase_orders", type: "text", nullable: true);
            migrationBuilder.AddColumn<string>(name: "correction_notes", table: "purchase_orders", type: "text", nullable: true);
            migrationBuilder.AddColumn<string>(name: "order_snapshot_hash", table: "purchase_orders", type: "character varying(64)", maxLength: 64, nullable: true);
            migrationBuilder.AddColumn<Guid>(name: "approval_cycle_id", table: "purchase_orders", type: "uuid", nullable: true);

            // purchase_order_items additions/changes
            migrationBuilder.AddColumn<Guid>(name: "product_variant_id", table: "purchase_order_items", type: "uuid", nullable: true);
            migrationBuilder.AddColumn<string>(name: "supplier_product_code", table: "purchase_order_items", type: "character varying(50)", maxLength: 50, nullable: true);
            migrationBuilder.AddColumn<string>(name: "unit_of_measure", table: "purchase_order_items", type: "character varying(10)", maxLength: 10, nullable: false, defaultValue: "UN");
            migrationBuilder.AddColumn<decimal>(name: "discount_amount", table: "purchase_order_items", type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m);
            migrationBuilder.AddColumn<decimal>(name: "additional_amount", table: "purchase_order_items", type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m);
            migrationBuilder.AddColumn<decimal>(name: "quantity_canceled", table: "purchase_order_items", type: "numeric(18,4)", precision: 18, scale: 4, nullable: false, defaultValue: 0m);
            migrationBuilder.AddColumn<string>(name: "item_notes", table: "purchase_order_items", type: "text", nullable: true);
            
            // Alter unit_cost precision to 18, 6
            migrationBuilder.AlterColumn<decimal>(
                name: "unit_cost",
                table: "purchase_order_items",
                type: "numeric(18,6)",
                precision: 18,
                scale: 6,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            // purchase_order_sequences
            migrationBuilder.CreateTable(
                name: "purchase_order_sequences",
                columns: table => new
                {
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    year = table.Column<int>(type: "integer", nullable: false),
                    last_number = table.Column<int>(type: "integer", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_purchase_order_sequences", x => new { x.tenant_id, x.branch_id, x.year });
                });

            // purchase_approval_policies
            migrationBuilder.CreateTable(
                name: "purchase_approval_policies",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: true),
                    role_id = table.Column<Guid>(type: "uuid", nullable: true),
                    user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    minimum_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    maximum_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    approval_level = table.Column<int>(type: "integer", nullable: false),
                    sequence = table.Column<int>(type: "integer", nullable: false),
                    requires_distinct_approver = table.Column<bool>(type: "boolean", nullable: false),
                    allows_own_approval = table.Column<bool>(type: "boolean", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_purchase_approval_policies", x => x.id);
                });

            // purchase_order_approvals
            migrationBuilder.CreateTable(
                name: "purchase_order_approvals",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    purchase_order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    decision = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    approval_level = table.Column<int>(type: "integer", nullable: false),
                    sequence = table.Column<int>(type: "integer", nullable: false),
                    required_role = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    approval_limit = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    order_version = table.Column<long>(type: "bigint", nullable: false),
                    order_snapshot_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    decided_by = table.Column<Guid>(type: "uuid", nullable: false),
                    decided_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    reason = table.Column<string>(type: "text", nullable: true),
                    is_override = table.Column<bool>(type: "boolean", nullable: false),
                    invalidated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    invalidated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    invalidation_reason = table.Column<string>(type: "text", nullable: true),
                    requires_distinct_approver = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    allows_own_approval = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_purchase_order_approvals", x => x.id);
                    table.ForeignKey(
                        name: "FK_purchase_order_approvals_purchase_orders_PurchaseOrderId",
                        column: x => x.purchase_order_id,
                        principalTable: "purchase_orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            // purchase_order_status_histories
            migrationBuilder.CreateTable(
                name: "purchase_order_status_histories",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    purchase_order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    previous_status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    next_status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    changed_by = table.Column<Guid>(type: "uuid", nullable: false),
                    changed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    reason = table.Column<string>(type: "text", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_purchase_order_status_histories", x => x.id);
                    table.ForeignKey(
                        name: "FK_purchase_order_status_histories_purchase_orders_PurchaseO~",
                        column: x => x.purchase_order_id,
                        principalTable: "purchase_orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            // Unique index configurations
            migrationBuilder.CreateIndex(
                name: "ux_purchase_orders_tenant_branch_number",
                table: "purchase_orders",
                columns: new[] { "tenant_id", "branch_id", "order_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_purchase_order_approvals_active",
                table: "purchase_order_approvals",
                columns: new[] { "tenant_id", "purchase_order_id", "approval_level", "sequence" },
                unique: true,
                filter: "invalidated_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_purchase_approval_policies_tenant_id",
                table: "purchase_approval_policies",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_purchase_order_approvals_tenant_id",
                table: "purchase_order_approvals",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_purchase_order_status_histories_tenant_id",
                table: "purchase_order_status_histories",
                column: "tenant_id");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "purchase_order_status_histories");
            migrationBuilder.DropTable(name: "purchase_order_approvals");
            migrationBuilder.DropTable(name: "purchase_approval_policies");
            migrationBuilder.DropTable(name: "purchase_order_sequences");

            migrationBuilder.DropIndex(name: "ux_purchase_orders_tenant_branch_number", table: "purchase_orders");

            migrationBuilder.DropColumn(name: "order_number", table: "purchase_orders");
            migrationBuilder.DropColumn(name: "version", table: "purchase_orders");
            migrationBuilder.DropColumn(name: "order_type", table: "purchase_orders");
            migrationBuilder.DropColumn(name: "priority", table: "purchase_orders");
            migrationBuilder.DropColumn(name: "issued_at", table: "purchase_orders");
            migrationBuilder.DropColumn(name: "estimated_delivery_date", table: "purchase_orders");
            migrationBuilder.DropColumn(name: "buyer_id", table: "purchase_orders");
            migrationBuilder.DropColumn(name: "cost_center_id", table: "purchase_orders");
            migrationBuilder.DropColumn(name: "payment_condition", table: "purchase_orders");
            migrationBuilder.DropColumn(name: "external_reference", table: "purchase_orders");
            migrationBuilder.DropColumn(name: "subtotal_amount", table: "purchase_orders");
            migrationBuilder.DropColumn(name: "items_discount_amount", table: "purchase_orders");
            migrationBuilder.DropColumn(name: "general_discount_amount", table: "purchase_orders");
            migrationBuilder.DropColumn(name: "freight_amount", table: "purchase_orders");
            migrationBuilder.DropColumn(name: "insurance_amount", table: "purchase_orders");
            migrationBuilder.DropColumn(name: "other_expenses_amount", table: "purchase_orders");
            migrationBuilder.DropColumn(name: "estimated_taxes_amount", table: "purchase_orders");
            migrationBuilder.DropColumn(name: "internal_notes", table: "purchase_orders");
            migrationBuilder.DropColumn(name: "supplier_notes", table: "purchase_orders");
            migrationBuilder.DropColumn(name: "rejection_reason", table: "purchase_orders");
            migrationBuilder.DropColumn(name: "cancellation_reason", table: "purchase_orders");
            migrationBuilder.DropColumn(name: "correction_notes", table: "purchase_orders");
            migrationBuilder.DropColumn(name: "order_snapshot_hash", table: "purchase_orders");
            migrationBuilder.DropColumn(name: "approval_cycle_id", table: "purchase_orders");

            migrationBuilder.DropColumn(name: "product_variant_id", table: "purchase_order_items");
            migrationBuilder.DropColumn(name: "supplier_product_code", table: "purchase_order_items");
            migrationBuilder.DropColumn(name: "unit_of_measure", table: "purchase_order_items");
            migrationBuilder.DropColumn(name: "discount_amount", table: "purchase_order_items");
            migrationBuilder.DropColumn(name: "additional_amount", table: "purchase_order_items");
            migrationBuilder.DropColumn(name: "quantity_canceled", table: "purchase_order_items");
            migrationBuilder.DropColumn(name: "item_notes", table: "purchase_order_items");

            migrationBuilder.AlterColumn<decimal>(
                name: "unit_cost",
                table: "purchase_order_items",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)",
                oldPrecision: 18,
                oldScale: 6);
        }
    }
}
