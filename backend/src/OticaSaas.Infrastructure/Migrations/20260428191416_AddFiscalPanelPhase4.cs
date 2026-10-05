using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddFiscalPanelPhase4 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "content_base64",
                table: "fiscal_files",
                type: "text",
                nullable: true);

            migrationBuilder.Sql("DROP TABLE IF EXISTS product_fiscal_profiles CASCADE;");

            migrationBuilder.CreateTable(
                name: "product_fiscal_profiles",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    ncm = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    cfop_saida_interna = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_product_fiscal_profiles", x => x.id);
                    table.ForeignKey(
                        name: "FK_product_fiscal_profiles_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_product_fiscal_profiles_product_id",
                table: "product_fiscal_profiles",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "ix_product_fiscal_profiles_tenant_created_at_desc",
                table: "product_fiscal_profiles",
                columns: new[] { "tenant_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ux_product_fiscal_profiles_tenant_product_id",
                table: "product_fiscal_profiles",
                columns: new[] { "tenant_id", "product_id" },
                unique: true,
                filter: "\"deleted_at\" IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "product_fiscal_profiles");

            migrationBuilder.DropColumn(
                name: "content_base64",
                table: "fiscal_files");
        }
    }
}
