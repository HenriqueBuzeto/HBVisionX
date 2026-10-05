using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

using Microsoft.EntityFrameworkCore.Infrastructure;

namespace OticaSaas.Infrastructure.Migrations
{
    [DbContext(typeof(OticaSaas.Infrastructure.Persistence.AppDbContext))]
    [Migration("20260721162000_AddSaleItemProductVariant")]
    public partial class AddSaleItemProductVariant : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "product_variant_id",
                table: "sale_items",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_sale_items_product_variant_id",
                table: "sale_items",
                column: "product_variant_id");

            migrationBuilder.AddForeignKey(
                name: "fk_sale_items_product_variants_product_variant_id",
                table: "sale_items",
                column: "product_variant_id",
                principalTable: "product_variants",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddColumn<string>(
                name: "imported_hash",
                table: "migration_imported_entities",
                type: "text",
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "imported_hash",
                table: "migration_imported_entities");

            migrationBuilder.DropForeignKey(
                name: "fk_sale_items_product_variants_product_variant_id",
                table: "sale_items");

            migrationBuilder.DropIndex(
                name: "ix_sale_items_product_variant_id",
                table: "sale_items");

            migrationBuilder.DropColumn(
                name: "product_variant_id",
                table: "sale_items");
        }
    }
}
