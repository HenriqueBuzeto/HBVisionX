using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ReconcileGiftCardAndSalePaymentContracts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"ALTER TABLE laboratories ADD COLUMN IF NOT EXISTS contact text;");

            migrationBuilder.Sql(@"
                CREATE TABLE IF NOT EXISTS financial_receivable_sequences (
                    id uuid NOT NULL DEFAULT gen_random_uuid(),
                    tenant_id uuid NOT NULL,
                    branch_id uuid NOT NULL,
                    year integer NOT NULL,
                    prefix character varying(10) NOT NULL DEFAULT 'REC',
                    next_number integer NOT NULL DEFAULT 1,
                    created_at timestamp with time zone NOT NULL DEFAULT now(),
                    created_by uuid NULL,
                    updated_at timestamp with time zone NOT NULL DEFAULT now(),
                    updated_by uuid NULL,
                    deleted_at timestamp with time zone NULL,
                    CONSTRAINT ""PK_financial_receivable_sequences"" PRIMARY KEY (id),
                    CONSTRAINT ""FK_financial_receivable_sequences_branches_branch_id"" FOREIGN KEY (branch_id) REFERENCES branches (id) ON DELETE CASCADE
                );
                CREATE UNIQUE INDEX IF NOT EXISTS ux_financial_receivable_sequences_tenant_branch_year ON financial_receivable_sequences (tenant_id, branch_id, year);

                CREATE TABLE IF NOT EXISTS replenishment_policies (
                    id uuid NOT NULL DEFAULT gen_random_uuid(),
                    branch_id uuid NOT NULL,
                    warehouse_id uuid NULL,
                    product_id uuid NOT NULL,
                    product_variant_id uuid NULL,
                    preferred_supplier_id uuid NULL,
                    method character varying(30) NOT NULL DEFAULT 'MIN_MAX',
                    minimum_stock numeric(14,4) NOT NULL DEFAULT 0,
                    maximum_stock numeric(14,4) NOT NULL DEFAULT 0,
                    safety_stock numeric(14,4) NOT NULL DEFAULT 0,
                    reorder_point numeric(14,4) NOT NULL DEFAULT 0,
                    lead_time_days integer NOT NULL,
                    review_period_days integer NOT NULL,
                    min_lot_size numeric(14,4) NOT NULL DEFAULT 1,
                    multiple_lot_size numeric(14,4) NOT NULL DEFAULT 1,
                    is_active boolean NOT NULL,
                    notes character varying(500) NULL,
                    version integer NOT NULL DEFAULT 1,
                    tenant_id uuid NOT NULL,
                    created_at timestamp with time zone NOT NULL,
                    created_by uuid NULL,
                    updated_at timestamp with time zone NOT NULL,
                    updated_by uuid NULL,
                    deleted_at timestamp with time zone NULL,
                    CONSTRAINT ""PK_replenishment_policies"" PRIMARY KEY (id),
                    CONSTRAINT ""FK_replenishment_policies_branches_branch_id"" FOREIGN KEY (branch_id) REFERENCES branches (id) ON DELETE RESTRICT,
                    CONSTRAINT ""FK_replenishment_policies_product_variants_product_variant_id"" FOREIGN KEY (product_variant_id) REFERENCES product_variants (id),
                    CONSTRAINT ""FK_replenishment_policies_products_product_id"" FOREIGN KEY (product_id) REFERENCES products (id) ON DELETE CASCADE
                );

                CREATE TABLE IF NOT EXISTS replenishment_decisions (
                    id uuid NOT NULL DEFAULT gen_random_uuid(),
                    branch_id uuid NOT NULL,
                    product_id uuid NOT NULL,
                    product_variant_id uuid NULL,
                    policy_id uuid NULL,
                    suggestion_type character varying(30) NOT NULL,
                    suggested_quantity numeric(14,4) NOT NULL,
                    approved_quantity numeric(14,4) NOT NULL,
                    status character varying(30) NOT NULL DEFAULT 'PENDING',
                    source_branch_id uuid NULL,
                    supplier_id uuid NULL,
                    generated_purchase_order_id uuid NULL,
                    generated_stock_transfer_id uuid NULL,
                    reason character varying(500) NULL,
                    rejection_reason character varying(500) NULL,
                    decided_by_user_id uuid NULL,
                    decided_at timestamp with time zone NULL,
                    calculation_snapshot_json text NULL,
                    tenant_id uuid NOT NULL,
                    created_at timestamp with time zone NOT NULL,
                    created_by uuid NULL,
                    updated_at timestamp with time zone NOT NULL,
                    updated_by uuid NULL,
                    deleted_at timestamp with time zone NULL,
                    CONSTRAINT ""PK_replenishment_decisions"" PRIMARY KEY (id),
                    CONSTRAINT ""FK_replenishment_decisions_branches_branch_id"" FOREIGN KEY (branch_id) REFERENCES branches (id) ON DELETE RESTRICT,
                    CONSTRAINT ""FK_replenishment_decisions_products_product_id"" FOREIGN KEY (product_id) REFERENCES products (id) ON DELETE CASCADE,
                    CONSTRAINT ""FK_replenishment_decisions_replenishment_policies_policy_id"" FOREIGN KEY (policy_id) REFERENCES replenishment_policies (id)
                );

                CREATE TABLE IF NOT EXISTS service_order_items (
                    id uuid NOT NULL PRIMARY KEY DEFAULT gen_random_uuid(),
                    tenant_id uuid NOT NULL,
                    optical_service_order_id uuid NOT NULL,
                    item_type text NOT NULL,
                    description text NULL,
                    description_snapshot text NULL,
                    quantity numeric(12,4) NOT NULL,
                    gross_unit_price numeric(12,2) NOT NULL,
                    item_discount_amount numeric(12,2) NOT NULL,
                    allocated_order_discount_amount numeric(12,2) NOT NULL DEFAULT 0,
                    agreement_id uuid NULL,
                    agreement_discount_amount numeric(12,2) NOT NULL DEFAULT 0,
                    pricing_decision_snapshot_id uuid NULL,
                    net_unit_price numeric(12,2) NOT NULL,
                    net_line_total numeric(12,2) NOT NULL,
                    product_id uuid NULL,
                    variant_id uuid NULL,
                    sku_snapshot text NULL,
                    brand_snapshot text NULL,
                    eye_side text NULL,
                    requires_stock_reservation boolean NOT NULL DEFAULT false,
                    stock_reservation_id uuid NULL,
                    version integer NOT NULL DEFAULT 1,
                    created_at timestamp with time zone NOT NULL DEFAULT now(),
                    updated_at timestamp with time zone NOT NULL DEFAULT now(),
                    deleted_at timestamp with time zone NULL
                );
                CREATE INDEX IF NOT EXISTS ix_service_order_items_tenant_optical_service_order ON service_order_items (tenant_id, optical_service_order_id);

                CREATE TABLE IF NOT EXISTS data_migration_entity_maps (
                    id uuid NOT NULL,
                    imported_at timestamp with time zone NOT NULL,
                    is_created_by_migration boolean NOT NULL,
                    last_reimported_at timestamp with time zone NULL,
                    legacy_raw_tax_id text NULL,
                    migration_job_id uuid NOT NULL,
                    source_hash text NULL,
                    source_id text NOT NULL,
                    source_system text NOT NULL,
                    source_table text NOT NULL,
                    target_entity_id uuid NOT NULL,
                    target_entity_type text NOT NULL,
                    tax_id_validation_result text NULL,
                    tenant_id uuid NOT NULL,
                    CONSTRAINT ""PK_data_migration_entity_maps"" PRIMARY KEY (id)
                );
                CREATE INDEX IF NOT EXISTS ""IX_data_migration_entity_maps_tenant_id_migration_job_id"" ON data_migration_entity_maps (tenant_id, migration_job_id);
                CREATE INDEX IF NOT EXISTS ""IX_data_migration_entity_maps_tenant_id_target_entity_type_tar"" ON data_migration_entity_maps (tenant_id, target_entity_type, target_entity_id);
                CREATE UNIQUE INDEX IF NOT EXISTS ""IX_data_migration_entity_maps_tenant_id_source_system_source_t"" ON data_migration_entity_maps (tenant_id, source_system, source_table, source_id);
            ");

            migrationBuilder.DropForeignKey(
                name: "FK_gift_card_transactions_gift_cards_gift_card_id",
                table: "gift_card_transactions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_sale_payments_method_valid",
                table: "sale_payments");

            migrationBuilder.AlterColumn<string>(
                name: "status",
                table: "gift_cards",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "ACTIVE",
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "redeem_scope",
                table: "gift_cards",
                type: "character varying(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "TENANT",
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<decimal>(
                name: "original_balance",
                table: "gift_cards",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric");

            migrationBuilder.AlterColumn<string>(
                name: "code",
                table: "gift_cards",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<decimal>(
                name: "available_balance",
                table: "gift_cards",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric");

            migrationBuilder.AlterColumn<string>(
                name: "transaction_type",
                table: "gift_card_transactions",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "idempotency_key",
                table: "gift_card_transactions",
                type: "character varying(128)",
                maxLength: 128,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<decimal>(
                name: "balance_after",
                table: "gift_card_transactions",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric");

            migrationBuilder.AlterColumn<decimal>(
                name: "amount",
                table: "gift_card_transactions",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric");

            migrationBuilder.AddCheckConstraint(
                name: "ck_sale_payments_method_valid",
                table: "sale_payments",
                sql: "method IN ('pix','cash','card','transfer','boleto','other','gift_card','giftcard')");

            migrationBuilder.CreateIndex(
                name: "IX_gift_cards_tenant_id_code",
                table: "gift_cards",
                columns: new[] { "tenant_id", "code" },
                unique: true,
                filter: "deleted_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_gift_cards_tenant_id_issued_branch_id",
                table: "gift_cards",
                columns: new[] { "tenant_id", "issued_branch_id" },
                filter: "deleted_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_gift_cards_tenant_id_status",
                table: "gift_cards",
                columns: new[] { "tenant_id", "status" },
                filter: "deleted_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_gift_card_transactions_tenant_id_gift_card_id",
                table: "gift_card_transactions",
                columns: new[] { "tenant_id", "gift_card_id" });

            migrationBuilder.CreateIndex(
                name: "IX_gift_card_transactions_tenant_id_idempotency_key",
                table: "gift_card_transactions",
                columns: new[] { "tenant_id", "idempotency_key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_gift_card_transactions_tenant_id_sale_id",
                table: "gift_card_transactions",
                columns: new[] { "tenant_id", "sale_id" });

            migrationBuilder.AddForeignKey(
                name: "FK_gift_card_transactions_gift_cards_gift_card_id",
                table: "gift_card_transactions",
                column: "gift_card_id",
                principalTable: "gift_cards",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_gift_card_transactions_gift_cards_gift_card_id",
                table: "gift_card_transactions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_sale_payments_method_valid",
                table: "sale_payments");

            migrationBuilder.DropIndex(
                name: "IX_gift_cards_tenant_id_code",
                table: "gift_cards");

            migrationBuilder.DropIndex(
                name: "IX_gift_cards_tenant_id_issued_branch_id",
                table: "gift_cards");

            migrationBuilder.DropIndex(
                name: "IX_gift_cards_tenant_id_status",
                table: "gift_cards");

            migrationBuilder.DropIndex(
                name: "IX_gift_card_transactions_tenant_id_gift_card_id",
                table: "gift_card_transactions");

            migrationBuilder.DropIndex(
                name: "IX_gift_card_transactions_tenant_id_idempotency_key",
                table: "gift_card_transactions");

            migrationBuilder.DropIndex(
                name: "IX_gift_card_transactions_tenant_id_sale_id",
                table: "gift_card_transactions");

            migrationBuilder.AlterColumn<string>(
                name: "status",
                table: "gift_cards",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30,
                oldDefaultValue: "ACTIVE");

            migrationBuilder.AlterColumn<string>(
                name: "redeem_scope",
                table: "gift_cards",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(40)",
                oldMaxLength: 40,
                oldDefaultValue: "TENANT");

            migrationBuilder.AlterColumn<decimal>(
                name: "original_balance",
                table: "gift_cards",
                type: "numeric",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AlterColumn<string>(
                name: "code",
                table: "gift_cards",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(64)",
                oldMaxLength: 64);

            migrationBuilder.AlterColumn<decimal>(
                name: "available_balance",
                table: "gift_cards",
                type: "numeric",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AlterColumn<string>(
                name: "transaction_type",
                table: "gift_card_transactions",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30);

            migrationBuilder.AlterColumn<string>(
                name: "idempotency_key",
                table: "gift_card_transactions",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(128)",
                oldMaxLength: 128);

            migrationBuilder.AlterColumn<decimal>(
                name: "balance_after",
                table: "gift_card_transactions",
                type: "numeric",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AlterColumn<decimal>(
                name: "amount",
                table: "gift_card_transactions",
                type: "numeric",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AddCheckConstraint(
                name: "ck_sale_payments_method_valid",
                table: "sale_payments",
                sql: "method IN ('pix','cash','card','transfer','boleto','other')");

            migrationBuilder.AddForeignKey(
                name: "FK_gift_card_transactions_gift_cards_gift_card_id",
                table: "gift_card_transactions",
                column: "gift_card_id",
                principalTable: "gift_cards",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
