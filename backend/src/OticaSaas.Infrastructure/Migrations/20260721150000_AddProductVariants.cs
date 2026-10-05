using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

using Microsoft.EntityFrameworkCore.Infrastructure;

namespace OticaSaas.Infrastructure.Migrations
{
    [DbContext(typeof(OticaSaas.Infrastructure.Persistence.AppDbContext))]
    [Migration("20260721150000_AddProductVariants")]
    public partial class AddProductVariants : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TABLE IF EXISTS product_variants CASCADE;");

            // 1. Create table product_variants
            migrationBuilder.CreateTable(
                name: "product_variants",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sku = table.Column<string>(type: "text", nullable: false),
                    ean = table.Column<string>(type: "text", nullable: true),
                    color = table.Column<string>(type: "text", nullable: true),
                    size = table.Column<string>(type: "text", nullable: true),
                    attributes = table.Column<string>(type: "jsonb", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_product_variants", x => x.id);
                    table.ForeignKey(
                        name: "fk_product_variants_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            // 2. Add product_variant_id columns to operational tables
            migrationBuilder.AddColumn<Guid>(
                name: "product_variant_id",
                table: "product_barcodes",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "product_variant_id",
                table: "stock_balances",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "product_variant_id",
                table: "stock_movements",
                type: "uuid",
                nullable: true);

            // 3. Create Indexes
            migrationBuilder.CreateIndex(
                name: "ux_product_variants_tenant_sku",
                table: "product_variants",
                columns: new[] { "tenant_id", "sku" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_product_variants_tenant_ean",
                table: "product_variants",
                columns: new[] { "tenant_id", "ean" },
                unique: true,
                filter: "ean IS NOT NULL AND ean <> ''");

            migrationBuilder.CreateIndex(
                name: "ix_product_variants_tenant_product_id",
                table: "product_variants",
                columns: new[] { "tenant_id", "product_id" });

            migrationBuilder.CreateIndex(
                name: "ix_product_variants_tenant_product_active",
                table: "product_variants",
                columns: new[] { "tenant_id", "product_id", "is_active" });

            migrationBuilder.CreateIndex(
                name: "ix_product_barcodes_product_variant_id",
                table: "product_barcodes",
                column: "product_variant_id");

            migrationBuilder.CreateIndex(
                name: "ix_stock_balances_product_variant_id",
                table: "stock_balances",
                column: "product_variant_id");

            migrationBuilder.CreateIndex(
                name: "ix_stock_movements_product_variant_id",
                table: "stock_movements",
                column: "product_variant_id");

            // 4. FKs for operational tables referencing variants
            migrationBuilder.AddForeignKey(
                name: "fk_product_barcodes_product_variants_product_variant_id",
                table: "product_barcodes",
                column: "product_variant_id",
                principalTable: "product_variants",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_balances_product_variants_product_variant_id",
                table: "stock_balances",
                column: "product_variant_id",
                principalTable: "product_variants",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_movements_product_variants_product_variant_id",
                table: "stock_movements",
                column: "product_variant_id",
                principalTable: "product_variants",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_stock_movements_product_variants_product_variant_id",
                table: "stock_movements");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_balances_product_variants_product_variant_id",
                table: "stock_balances");

            migrationBuilder.DropForeignKey(
                name: "fk_product_barcodes_product_variants_product_variant_id",
                table: "product_barcodes");

            migrationBuilder.DropColumn(
                name: "product_variant_id",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "product_variant_id",
                table: "stock_balances");

            migrationBuilder.DropColumn(
                name: "product_variant_id",
                table: "product_barcodes");

            migrationBuilder.DropTable(
                name: "product_variants");
        }
    }
}
