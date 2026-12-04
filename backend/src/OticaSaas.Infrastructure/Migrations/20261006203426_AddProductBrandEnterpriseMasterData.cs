using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddProductBrandEnterpriseMasterData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_stock_movements_cost_status",
                table: "stock_movements");

            migrationBuilder.AlterColumn<string>(
                name: "normalized_name",
                table: "product_brands",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "text",
                oldDefaultValue: "");

            migrationBuilder.AlterColumn<string>(
                name: "name",
                table: "product_brands",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AddColumn<Guid>(
                name: "default_supplier_id",
                table: "product_brands",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "default_warranty_months",
                table: "product_brands",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "manufacturer_name",
                table: "product_brands",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "notes",
                table: "product_brands",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "representative_email",
                table: "product_brands",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "representative_name",
                table: "product_brands",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "representative_phone",
                table: "product_brands",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "segment",
                table: "product_brands",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "suggested_markup_percent",
                table: "product_brands",
                type: "numeric(8,2)",
                precision: 8,
                scale: 2,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "product_brand_suppliers",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                    supplier_id = table.Column<Guid>(type: "uuid", nullable: false),
                    is_default = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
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
                    table.PrimaryKey("PK_product_brand_suppliers", x => x.id);
                    table.ForeignKey(
                        name: "FK_product_brand_suppliers_product_brands_brand_id",
                        column: x => x.brand_id,
                        principalTable: "product_brands",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_product_brand_suppliers_suppliers_supplier_id",
                        column: x => x.supplier_id,
                        principalTable: "suppliers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_stock_movements_cost_status",
                table: "stock_movements",
                sql: "\"cost_status\" IN ('FINAL', 'UNAVAILABLE', 'PROVISIONAL')");

            migrationBuilder.CreateIndex(
                name: "IX_product_brands_default_supplier_id",
                table: "product_brands",
                column: "default_supplier_id");

            migrationBuilder.CreateIndex(
                name: "ix_product_brands_tenant_default_supplier_id",
                table: "product_brands",
                columns: new[] { "tenant_id", "default_supplier_id" });

            migrationBuilder.CreateIndex(
                name: "IX_product_brand_suppliers_brand_id",
                table: "product_brand_suppliers",
                column: "brand_id");

            migrationBuilder.CreateIndex(
                name: "IX_product_brand_suppliers_supplier_id",
                table: "product_brand_suppliers",
                column: "supplier_id");

            migrationBuilder.CreateIndex(
                name: "ix_product_brand_suppliers_tenant_supplier_id",
                table: "product_brand_suppliers",
                columns: new[] { "tenant_id", "supplier_id" });

            migrationBuilder.CreateIndex(
                name: "ux_product_brand_suppliers_tenant_brand_supplier",
                table: "product_brand_suppliers",
                columns: new[] { "tenant_id", "brand_id", "supplier_id" },
                unique: true,
                filter: "\"deleted_at\" IS NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_product_brands_suppliers_default_supplier_id",
                table: "product_brands",
                column: "default_supplier_id",
                principalTable: "suppliers",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_product_brands_suppliers_default_supplier_id",
                table: "product_brands");

            migrationBuilder.DropTable(
                name: "product_brand_suppliers");

            migrationBuilder.DropCheckConstraint(
                name: "ck_stock_movements_cost_status",
                table: "stock_movements");

            migrationBuilder.DropIndex(
                name: "IX_product_brands_default_supplier_id",
                table: "product_brands");

            migrationBuilder.DropIndex(
                name: "ix_product_brands_tenant_default_supplier_id",
                table: "product_brands");

            migrationBuilder.DropColumn(
                name: "default_supplier_id",
                table: "product_brands");

            migrationBuilder.DropColumn(
                name: "default_warranty_months",
                table: "product_brands");

            migrationBuilder.DropColumn(
                name: "manufacturer_name",
                table: "product_brands");

            migrationBuilder.DropColumn(
                name: "notes",
                table: "product_brands");

            migrationBuilder.DropColumn(
                name: "representative_email",
                table: "product_brands");

            migrationBuilder.DropColumn(
                name: "representative_name",
                table: "product_brands");

            migrationBuilder.DropColumn(
                name: "representative_phone",
                table: "product_brands");

            migrationBuilder.DropColumn(
                name: "segment",
                table: "product_brands");

            migrationBuilder.DropColumn(
                name: "suggested_markup_percent",
                table: "product_brands");

            migrationBuilder.AlterColumn<string>(
                name: "normalized_name",
                table: "product_brands",
                type: "text",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200,
                oldDefaultValue: "");

            migrationBuilder.AlterColumn<string>(
                name: "name",
                table: "product_brands",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200);

            migrationBuilder.AddCheckConstraint(
                name: "ck_stock_movements_cost_status",
                table: "stock_movements",
                sql: "\"cost_status\" IN ('FINAL', 'UNAVAILABLE')");
        }
    }
}
