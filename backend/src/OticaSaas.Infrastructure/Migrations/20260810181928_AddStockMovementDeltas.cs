using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddStockMovementDeltas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE stock_balances DROP CONSTRAINT IF EXISTS fk_stock_balances_product_variants_product_variant_id;");

            migrationBuilder.Sql("ALTER TABLE stock_balances DROP CONSTRAINT IF EXISTS ck_stock_balances_blocked_qty_non_negative;");
            migrationBuilder.Sql("ALTER TABLE stock_balances DROP CONSTRAINT IF EXISTS ck_stock_balances_consigned_qty_non_negative;");
            migrationBuilder.Sql("ALTER TABLE stock_balances DROP CONSTRAINT IF EXISTS ck_stock_balances_in_conditional_qty_non_negative;");
            migrationBuilder.Sql("ALTER TABLE stock_balances DROP CONSTRAINT IF EXISTS ck_stock_balances_in_transfer_qty_non_negative;");
            migrationBuilder.Sql("ALTER TABLE stock_balances DROP CONSTRAINT IF EXISTS ck_stock_balances_physical_qty_non_negative;");
            migrationBuilder.Sql("ALTER TABLE stock_balances DROP CONSTRAINT IF EXISTS ck_stock_balances_reserved_qty_non_negative;");

            migrationBuilder.Sql("DROP INDEX IF EXISTS ix_stock_movements_tenant_branch_created_at_desc;");
            migrationBuilder.Sql("DROP INDEX IF EXISTS ix_stock_balances_tenant_branch;");
            migrationBuilder.Sql("DROP INDEX IF EXISTS ux_stock_balances_tenant_branch_product;");

            migrationBuilder.Sql("ALTER TABLE stock_movements DROP COLUMN IF EXISTS original_stock_movement_id;");
            migrationBuilder.Sql("ALTER TABLE stock_balances DROP COLUMN IF EXISTS blocked_qty;");
            migrationBuilder.Sql("ALTER TABLE stock_balances DROP COLUMN IF EXISTS consigned_qty;");

            migrationBuilder.RenameColumn("purchase_receipt_reversal_id", "stock_movements", "reversal_of_movement_id");
            migrationBuilder.RenameColumn("quantity_delta", "stock_movements", "reserved_delta");
            migrationBuilder.RenameColumn("quantity_before", "stock_movements", "reserved_before");
            migrationBuilder.RenameColumn("quantity_after", "stock_movements", "reserved_after");
            migrationBuilder.RenameColumn("movement_operation_key", "stock_movements", "correlation_id");

            migrationBuilder.RenameColumn("reserved_qty", "stock_balances", "reserved_quantity");
            migrationBuilder.RenameColumn("physical_qty", "stock_balances", "physical_quantity");
            migrationBuilder.RenameColumn("in_transfer_qty", "stock_balances", "quarantine_quantity");
            migrationBuilder.RenameColumn("in_conditional_qty", "stock_balances", "blocked_quantity");

            migrationBuilder.AddColumn<Guid>("warehouse_id", "stock_balances", "uuid", nullable: false, defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));
            migrationBuilder.AddColumn<decimal>("legacy_in_transfer_quantity", "stock_balances", "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m);
            migrationBuilder.AddColumn<decimal>("legacy_in_conditional_quantity", "stock_balances", "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m);
            migrationBuilder.AddColumn<decimal>("legacy_consigned_quantity", "stock_balances", "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m);

            migrationBuilder.AddColumn<Guid>("warehouse_id", "stock_movements", "uuid", nullable: false, defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));
            migrationBuilder.AddColumn<string>("source_module", "stock_movements", "text", nullable: true);
            migrationBuilder.AddColumn<decimal>("quarantine_delta", "stock_movements", "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m);
            migrationBuilder.AddColumn<decimal>("quarantine_before", "stock_movements", "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m);
            migrationBuilder.AddColumn<decimal>("quarantine_after", "stock_movements", "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m);
            migrationBuilder.AddColumn<string>("posting_id", "stock_movements", "text", nullable: true);
            migrationBuilder.AddColumn<decimal>("physical_delta", "stock_movements", "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m);
            migrationBuilder.AddColumn<decimal>("physical_before", "stock_movements", "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m);
            migrationBuilder.AddColumn<decimal>("physical_after", "stock_movements", "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m);
            migrationBuilder.AddColumn<decimal>("blocked_delta", "stock_movements", "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m);
            migrationBuilder.AddColumn<decimal>("blocked_before", "stock_movements", "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m);
            migrationBuilder.AddColumn<decimal>("blocked_after", "stock_movements", "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m);
            
            migrationBuilder.AddCheckConstraint("ck_stock_balances_reserved_qty_non_negative", "stock_balances", "\"reserved_quantity\" >= 0");
            migrationBuilder.AddCheckConstraint("ck_stock_balances_quarantine_qty_non_negative", "stock_balances", "\"quarantine_quantity\" >= 0");
            migrationBuilder.AddCheckConstraint("ck_stock_balances_physical_qty_non_negative", "stock_balances", "\"physical_quantity\" >= 0");
            migrationBuilder.AddCheckConstraint("ck_stock_balances_blocked_qty_non_negative", "stock_balances", "\"blocked_quantity\" >= 0");

            migrationBuilder.CreateIndex("ux_stock_balances_without_variant", "stock_balances", new[] { "tenant_id", "warehouse_id", "product_id" }, unique: true, filter: "product_variant_id IS NULL");
            migrationBuilder.CreateIndex("ux_stock_balances_with_variant", "stock_balances", new[] { "tenant_id", "warehouse_id", "product_id", "product_variant_id" }, unique: true, filter: "product_variant_id IS NOT NULL");
            migrationBuilder.CreateIndex("IX_stock_balances_warehouse_id", "stock_balances", "warehouse_id");
            migrationBuilder.CreateIndex("ix_stock_balances_tenant_branch_warehouse", "stock_balances", new[] { "tenant_id", "branch_id", "warehouse_id" });
            
            migrationBuilder.CreateIndex("ux_stock_movements_idempotency", "stock_movements", new[] { "tenant_id", "source_module", "correlation_id" }, unique: true, filter: "correlation_id IS NOT NULL");
            migrationBuilder.CreateIndex("IX_stock_movements_warehouse_id", "stock_movements", "warehouse_id");
            migrationBuilder.CreateIndex("ix_stock_movements_tenant_branch_warehouse_created_at_desc", "stock_movements", new[] { "tenant_id", "branch_id", "warehouse_id", "created_at" });

            migrationBuilder.Sql(@"
                -- Criar um armazém para cada filial que não tem armazém
                INSERT INTO warehouses (id, tenant_id, branch_id, name, type, is_active, created_at, updated_at)
                SELECT gen_random_uuid(), tenant_id, id, 'Armazém Padrão', 'STANDARD', true, NOW(), NOW()
                FROM branches
                WHERE NOT EXISTS (SELECT 1 FROM warehouses w WHERE w.branch_id = branches.id);

                -- Atualizar o warehouse_id nos movimentos e saldos com o armazém da filial correspondente
                UPDATE stock_movements sm SET warehouse_id = (SELECT w.id FROM warehouses w WHERE w.branch_id = sm.branch_id LIMIT 1) WHERE warehouse_id = '00000000-0000-0000-0000-000000000000';
                UPDATE stock_balances sb SET warehouse_id = (SELECT w.id FROM warehouses w WHERE w.branch_id = sb.branch_id LIMIT 1) WHERE warehouse_id = '00000000-0000-0000-0000-000000000000';
            ");

            migrationBuilder.AddForeignKey("fk_stock_movements_warehouses_warehouse_id", "stock_movements", "warehouse_id", "warehouses", principalColumn: "id", onDelete: ReferentialAction.Cascade);
            migrationBuilder.AddForeignKey("fk_stock_balances_warehouses_warehouse_id", "stock_balances", "warehouse_id", "warehouses", principalColumn: "id", onDelete: ReferentialAction.Cascade);
            migrationBuilder.AddForeignKey("fk_stock_balances_product_variants_product_variant_id", "stock_balances", "product_variant_id", "product_variants", principalColumn: "id");
            
            migrationBuilder.Sql("ALTER TABLE customers ADD COLUMN IF NOT EXISTS origin_branch_id uuid;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "origin_branch_id",
                table: "customers");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_balances_product_variants_product_variant_id",
                table: "stock_balances");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_balances_warehouses_warehouse_id",
                table: "stock_balances");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_movements_warehouses_warehouse_id",
                table: "stock_movements");

            migrationBuilder.DropIndex(
                name: "ix_stock_movements_tenant_branch_warehouse_created_at_desc",
                table: "stock_movements");

            migrationBuilder.DropIndex(
                name: "IX_stock_movements_warehouse_id",
                table: "stock_movements");

            migrationBuilder.DropIndex(
                name: "ux_stock_movements_idempotency",
                table: "stock_movements");

            migrationBuilder.DropIndex(
                name: "ix_stock_balances_tenant_branch_warehouse",
                table: "stock_balances");

            migrationBuilder.DropIndex(
                name: "IX_stock_balances_warehouse_id",
                table: "stock_balances");

            migrationBuilder.DropIndex(
                name: "ux_stock_balances_with_variant",
                table: "stock_balances");

            migrationBuilder.DropIndex(
                name: "ux_stock_balances_without_variant",
                table: "stock_balances");

            migrationBuilder.DropCheckConstraint(
                name: "ck_stock_balances_blocked_qty_non_negative",
                table: "stock_balances");

            migrationBuilder.DropCheckConstraint(
                name: "ck_stock_balances_physical_qty_non_negative",
                table: "stock_balances");

            migrationBuilder.DropCheckConstraint(
                name: "ck_stock_balances_quarantine_qty_non_negative",
                table: "stock_balances");

            migrationBuilder.DropCheckConstraint(
                name: "ck_stock_balances_reserved_qty_non_negative",
                table: "stock_balances");

            migrationBuilder.DropColumn(
                name: "blocked_after",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "blocked_before",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "blocked_delta",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "physical_after",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "physical_before",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "physical_delta",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "posting_id",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "quarantine_after",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "quarantine_before",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "quarantine_delta",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "source_module",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "warehouse_id",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "legacy_consigned_quantity",
                table: "stock_balances");

            migrationBuilder.DropColumn(
                name: "legacy_in_conditional_quantity",
                table: "stock_balances");

            migrationBuilder.DropColumn(
                name: "legacy_in_transfer_quantity",
                table: "stock_balances");

            migrationBuilder.DropColumn(
                name: "warehouse_id",
                table: "stock_balances");

            migrationBuilder.RenameColumn(
                name: "reversal_of_movement_id",
                table: "stock_movements",
                newName: "purchase_receipt_reversal_id");

            migrationBuilder.RenameColumn(
                name: "reserved_delta",
                table: "stock_movements",
                newName: "quantity_delta");

            migrationBuilder.RenameColumn(
                name: "reserved_before",
                table: "stock_movements",
                newName: "quantity_before");

            migrationBuilder.RenameColumn(
                name: "reserved_after",
                table: "stock_movements",
                newName: "quantity_after");

            migrationBuilder.RenameColumn(
                name: "correlation_id",
                table: "stock_movements",
                newName: "movement_operation_key");

            migrationBuilder.RenameColumn(
                name: "reserved_quantity",
                table: "stock_balances",
                newName: "reserved_qty");

            migrationBuilder.RenameColumn(
                name: "quarantine_quantity",
                table: "stock_balances",
                newName: "physical_qty");

            migrationBuilder.RenameColumn(
                name: "physical_quantity",
                table: "stock_balances",
                newName: "in_transfer_qty");

            migrationBuilder.RenameColumn(
                name: "blocked_quantity",
                table: "stock_balances",
                newName: "in_conditional_qty");

            migrationBuilder.AddColumn<Guid>(
                name: "original_stock_movement_id",
                table: "stock_movements",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "blocked_qty",
                table: "stock_balances",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "consigned_qty",
                table: "stock_balances",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateIndex(
                name: "ix_stock_movements_tenant_branch_created_at_desc",
                table: "stock_movements",
                columns: new[] { "tenant_id", "branch_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_stock_balances_tenant_branch",
                table: "stock_balances",
                columns: new[] { "tenant_id", "branch_id" });

            migrationBuilder.CreateIndex(
                name: "ux_stock_balances_tenant_branch_product",
                table: "stock_balances",
                columns: new[] { "tenant_id", "branch_id", "product_id" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_stock_balances_blocked_qty_non_negative",
                table: "stock_balances",
                sql: "\"blocked_qty\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_stock_balances_consigned_qty_non_negative",
                table: "stock_balances",
                sql: "\"consigned_qty\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_stock_balances_in_conditional_qty_non_negative",
                table: "stock_balances",
                sql: "\"in_conditional_qty\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_stock_balances_in_transfer_qty_non_negative",
                table: "stock_balances",
                sql: "\"in_transfer_qty\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_stock_balances_physical_qty_non_negative",
                table: "stock_balances",
                sql: "\"physical_qty\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_stock_balances_reserved_qty_non_negative",
                table: "stock_balances",
                sql: "\"reserved_qty\" >= 0");

            migrationBuilder.AddForeignKey(
                name: "fk_stock_balances_product_variants_product_variant_id",
                table: "stock_balances",
                column: "product_variant_id",
                principalTable: "product_variants",
                principalColumn: "id");
        }
    }
}
