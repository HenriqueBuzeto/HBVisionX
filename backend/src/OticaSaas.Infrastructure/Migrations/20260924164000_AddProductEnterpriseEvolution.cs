using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddProductEnterpriseEvolution : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                CREATE TABLE IF NOT EXISTS service_order_items (
                    id uuid NOT NULL PRIMARY KEY DEFAULT gen_random_uuid(),
                    tenant_id uuid NOT NULL,
                    optical_service_order_id uuid NOT NULL,
                    item_type text NOT NULL,
                    description text NOT NULL,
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
                ALTER TABLE service_order_items ADD COLUMN IF NOT EXISTS description_snapshot text NULL;
                UPDATE service_order_items SET description_snapshot = description WHERE description_snapshot IS NULL AND description IS NOT NULL;
                ALTER TABLE service_order_items ALTER COLUMN description DROP NOT NULL;
                ALTER TABLE service_order_items ADD COLUMN IF NOT EXISTS agreement_id uuid NULL;
                ALTER TABLE service_order_items ADD COLUMN IF NOT EXISTS agreement_discount_amount numeric(12,2) NOT NULL DEFAULT 0;
                ALTER TABLE service_order_items ADD COLUMN IF NOT EXISTS pricing_decision_snapshot_id uuid NULL;
                ALTER TABLE service_order_items ADD COLUMN IF NOT EXISTS sku_snapshot text NULL;
                ALTER TABLE service_order_items ADD COLUMN IF NOT EXISTS brand_snapshot text NULL;
                ALTER TABLE service_order_items ADD COLUMN IF NOT EXISTS allocated_order_discount_amount numeric(12,2) NOT NULL DEFAULT 0;
                CREATE INDEX IF NOT EXISTS ix_service_order_items_tenant_optical_service_order ON service_order_items (tenant_id, optical_service_order_id);
                ALTER TABLE financial_receivables DROP CONSTRAINT IF EXISTS ck_financial_receivables_status;
                ALTER TABLE financial_receivables ADD CONSTRAINT ck_financial_receivables_status CHECK (status IN ('open', 'OPEN', 'partially_paid', 'PARTIALLY_PAID', 'paid', 'PAID', 'overdue', 'OVERDUE', 'canceled', 'CANCELED', 'renegotiated', 'RENEGOTIATED'));
            ");
            migrationBuilder.Sql("DROP INDEX IF EXISTS \"IX_products_tenant_id_sku\";");
            migrationBuilder.Sql("DROP INDEX IF EXISTS \"ux_products_tenant_sku\";");
            migrationBuilder.Sql("DROP INDEX IF EXISTS \"ix_product_barcodes_tenant_product_id\";");

            migrationBuilder.AddColumn<int>(
                name: "version",
                table: "products",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<string>(
                name: "cest",
                table: "product_fiscal_profiles",
                type: "character varying(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "origin_code",
                table: "product_fiscal_profiles",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "tax_unit",
                table: "product_fiscal_profiles",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true,
                defaultValue: "UN");

            migrationBuilder.AlterColumn<decimal>(
                name: "temple",
                table: "frames",
                type: "numeric(6,2)",
                precision: 6,
                scale: 2,
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "eye_size",
                table: "frames",
                type: "numeric(6,2)",
                precision: 6,
                scale: 2,
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "bridge",
                table: "frames",
                type: "numeric(6,2)",
                precision: 6,
                scale: 2,
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ed",
                table: "frames",
                type: "numeric(6,2)",
                precision: 6,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "measure_b",
                table: "frames",
                type: "numeric(6,2)",
                precision: 6,
                scale: 2,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "product_suppliers",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    supplier_id = table.Column<Guid>(type: "uuid", nullable: false),
                    supplier_product_code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    supplier_reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    last_cost = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    lead_time_days = table.Column<int>(type: "integer", nullable: true),
                    is_preferred = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_product_suppliers", x => x.id);
                    table.ForeignKey(
                        name: "FK_product_suppliers_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_product_suppliers_suppliers_supplier_id",
                        column: x => x.supplier_id,
                        principalTable: "suppliers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ux_products_tenant_sku",
                table: "products",
                columns: new[] { "tenant_id", "sku" },
                unique: true,
                filter: "\"sku\" IS NOT NULL AND \"deleted_at\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_product_barcodes_tenant_product_id",
                table: "product_barcodes",
                columns: new[] { "tenant_id", "product_id" },
                unique: true,
                filter: "\"is_primary\" = true AND \"deleted_at\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_product_suppliers_product_id",
                table: "product_suppliers",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "IX_product_suppliers_supplier_id",
                table: "product_suppliers",
                column: "supplier_id");

            migrationBuilder.CreateIndex(
                name: "ix_product_suppliers_tenant_supplier_id",
                table: "product_suppliers",
                columns: new[] { "tenant_id", "supplier_id" });

            migrationBuilder.CreateIndex(
                name: "ux_product_suppliers_tenant_product_supplier",
                table: "product_suppliers",
                columns: new[] { "tenant_id", "product_id", "supplier_id" },
                unique: true,
                filter: "\"deleted_at\" IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "product_suppliers");

            migrationBuilder.DropIndex(
                name: "ux_products_tenant_sku",
                table: "products");

            migrationBuilder.DropIndex(
                name: "ix_product_barcodes_tenant_product_id",
                table: "product_barcodes");

            migrationBuilder.DropColumn(
                name: "version",
                table: "products");

            migrationBuilder.DropColumn(
                name: "cest",
                table: "product_fiscal_profiles");

            migrationBuilder.DropColumn(
                name: "origin_code",
                table: "product_fiscal_profiles");

            migrationBuilder.DropColumn(
                name: "tax_unit",
                table: "product_fiscal_profiles");

            migrationBuilder.DropColumn(
                name: "ed",
                table: "frames");

            migrationBuilder.DropColumn(
                name: "measure_b",
                table: "frames");

            migrationBuilder.AlterColumn<int>(
                name: "temple",
                table: "frames",
                type: "integer",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(6,2)",
                oldPrecision: 6,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "eye_size",
                table: "frames",
                type: "integer",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(6,2)",
                oldPrecision: 6,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "bridge",
                table: "frames",
                type: "integer",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(6,2)",
                oldPrecision: 6,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_products_tenant_id_sku",
                table: "products",
                columns: new[] { "tenant_id", "sku" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_product_barcodes_tenant_product_id",
                table: "product_barcodes",
                columns: new[] { "tenant_id", "product_id" });
        }
    }
}
