using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddStockTransferEnterpriseAndDiscrepancies : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "status",
                table: "stock_transfers",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "DRAFT",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<string>(
                name: "notes",
                table: "stock_transfers",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "created_by",
                table: "stock_transfers",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                table: "stock_transfers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "fiscal_document_id",
                table: "stock_transfers",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "fiscal_document_key",
                table: "stock_transfers",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "fiscal_notes",
                table: "stock_transfers",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "fiscal_operation_nature",
                table: "stock_transfers",
                type: "character varying(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "fiscal_status",
                table: "stock_transfers",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "NOT_REQUIRED");

            migrationBuilder.AddColumn<string>(
                name: "legal_classification",
                table: "stock_transfers",
                type: "character varying(60)",
                maxLength: 60,
                nullable: false,
                defaultValue: "UNCLASSIFIED_BLOCKED");

            migrationBuilder.AddColumn<Guid>(
                name: "updated_by",
                table: "stock_transfers",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "created_at",
                table: "stock_transfer_items",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<Guid>(
                name: "created_by",
                table: "stock_transfer_items",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "damaged_quantity",
                table: "stock_transfer_items",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                table: "stock_transfer_items",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "tenant_id",
                table: "stock_transfer_items",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<decimal>(
                name: "unit_cost",
                table: "stock_transfer_items",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "updated_at",
                table: "stock_transfer_items",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<Guid>(
                name: "updated_by",
                table: "stock_transfer_items",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "stock_transfer_discrepancies",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    stock_transfer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    stock_transfer_item_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_variant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    expected_quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    received_quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    discrepancy_quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    discrepancy_type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    reason = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "PENDING"),
                    reported_by = table.Column<Guid>(type: "uuid", nullable: false),
                    reported_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    resolved_by = table.Column<Guid>(type: "uuid", nullable: true),
                    resolved_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    resolution_notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_stock_transfer_discrepancies", x => x.id);
                    table.ForeignKey(
                        name: "FK_stock_transfer_discrepancies_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_stock_transfer_discrepancies_stock_transfer_items_stock_tra~",
                        column: x => x.stock_transfer_item_id,
                        principalTable: "stock_transfer_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_stock_transfer_discrepancies_stock_transfers_stock_transfer~",
                        column: x => x.stock_transfer_id,
                        principalTable: "stock_transfers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_stock_transfers_destination_branch_id",
                table: "stock_transfers",
                column: "destination_branch_id");

            migrationBuilder.CreateIndex(
                name: "IX_stock_transfers_destination_warehouse_id",
                table: "stock_transfers",
                column: "destination_warehouse_id");

            migrationBuilder.CreateIndex(
                name: "IX_stock_transfers_fiscal_document_id",
                table: "stock_transfers",
                column: "fiscal_document_id");

            migrationBuilder.CreateIndex(
                name: "IX_stock_transfers_origin_branch_id",
                table: "stock_transfers",
                column: "origin_branch_id");

            migrationBuilder.CreateIndex(
                name: "IX_stock_transfers_origin_warehouse_id",
                table: "stock_transfers",
                column: "origin_warehouse_id");

            migrationBuilder.CreateIndex(
                name: "IX_stock_transfers_tenant_id_fiscal_status",
                table: "stock_transfers",
                columns: new[] { "tenant_id", "fiscal_status" });

            migrationBuilder.CreateIndex(
                name: "IX_stock_transfers_tenant_id_legal_classification",
                table: "stock_transfers",
                columns: new[] { "tenant_id", "legal_classification" });

            migrationBuilder.CreateIndex(
                name: "IX_stock_transfer_items_product_id",
                table: "stock_transfer_items",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "IX_stock_transfer_items_product_variant_id",
                table: "stock_transfer_items",
                column: "product_variant_id");

            migrationBuilder.CreateIndex(
                name: "IX_stock_transfer_discrepancies_product_id",
                table: "stock_transfer_discrepancies",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "IX_stock_transfer_discrepancies_stock_transfer_id",
                table: "stock_transfer_discrepancies",
                column: "stock_transfer_id");

            migrationBuilder.CreateIndex(
                name: "IX_stock_transfer_discrepancies_stock_transfer_item_id",
                table: "stock_transfer_discrepancies",
                column: "stock_transfer_item_id");

            migrationBuilder.CreateIndex(
                name: "IX_stock_transfer_discrepancies_tenant_id_status",
                table: "stock_transfer_discrepancies",
                columns: new[] { "tenant_id", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_stock_transfer_discrepancies_tenant_id_stock_transfer_id",
                table: "stock_transfer_discrepancies",
                columns: new[] { "tenant_id", "stock_transfer_id" });

            migrationBuilder.AddForeignKey(
                name: "FK_stock_transfer_items_product_variants_product_variant_id",
                table: "stock_transfer_items",
                column: "product_variant_id",
                principalTable: "product_variants",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_stock_transfer_items_products_product_id",
                table: "stock_transfer_items",
                column: "product_id",
                principalTable: "products",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_stock_transfers_branches_destination_branch_id",
                table: "stock_transfers",
                column: "destination_branch_id",
                principalTable: "branches",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_stock_transfers_branches_origin_branch_id",
                table: "stock_transfers",
                column: "origin_branch_id",
                principalTable: "branches",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_stock_transfers_fiscal_documents_fiscal_document_id",
                table: "stock_transfers",
                column: "fiscal_document_id",
                principalTable: "fiscal_documents",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_stock_transfers_warehouses_destination_warehouse_id",
                table: "stock_transfers",
                column: "destination_warehouse_id",
                principalTable: "warehouses",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_stock_transfers_warehouses_origin_warehouse_id",
                table: "stock_transfers",
                column: "origin_warehouse_id",
                principalTable: "warehouses",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_stock_transfer_items_product_variants_product_variant_id",
                table: "stock_transfer_items");

            migrationBuilder.DropForeignKey(
                name: "FK_stock_transfer_items_products_product_id",
                table: "stock_transfer_items");

            migrationBuilder.DropForeignKey(
                name: "FK_stock_transfers_branches_destination_branch_id",
                table: "stock_transfers");

            migrationBuilder.DropForeignKey(
                name: "FK_stock_transfers_branches_origin_branch_id",
                table: "stock_transfers");

            migrationBuilder.DropForeignKey(
                name: "FK_stock_transfers_fiscal_documents_fiscal_document_id",
                table: "stock_transfers");

            migrationBuilder.DropForeignKey(
                name: "FK_stock_transfers_warehouses_destination_warehouse_id",
                table: "stock_transfers");

            migrationBuilder.DropForeignKey(
                name: "FK_stock_transfers_warehouses_origin_warehouse_id",
                table: "stock_transfers");

            migrationBuilder.DropTable(
                name: "stock_transfer_discrepancies");

            migrationBuilder.DropIndex(
                name: "IX_stock_transfers_destination_branch_id",
                table: "stock_transfers");

            migrationBuilder.DropIndex(
                name: "IX_stock_transfers_destination_warehouse_id",
                table: "stock_transfers");

            migrationBuilder.DropIndex(
                name: "IX_stock_transfers_fiscal_document_id",
                table: "stock_transfers");

            migrationBuilder.DropIndex(
                name: "IX_stock_transfers_origin_branch_id",
                table: "stock_transfers");

            migrationBuilder.DropIndex(
                name: "IX_stock_transfers_origin_warehouse_id",
                table: "stock_transfers");

            migrationBuilder.DropIndex(
                name: "IX_stock_transfers_tenant_id_fiscal_status",
                table: "stock_transfers");

            migrationBuilder.DropIndex(
                name: "IX_stock_transfers_tenant_id_legal_classification",
                table: "stock_transfers");

            migrationBuilder.DropIndex(
                name: "IX_stock_transfer_items_product_id",
                table: "stock_transfer_items");

            migrationBuilder.DropIndex(
                name: "IX_stock_transfer_items_product_variant_id",
                table: "stock_transfer_items");

            migrationBuilder.DropColumn(
                name: "created_by",
                table: "stock_transfers");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                table: "stock_transfers");

            migrationBuilder.DropColumn(
                name: "fiscal_document_id",
                table: "stock_transfers");

            migrationBuilder.DropColumn(
                name: "fiscal_document_key",
                table: "stock_transfers");

            migrationBuilder.DropColumn(
                name: "fiscal_notes",
                table: "stock_transfers");

            migrationBuilder.DropColumn(
                name: "fiscal_operation_nature",
                table: "stock_transfers");

            migrationBuilder.DropColumn(
                name: "fiscal_status",
                table: "stock_transfers");

            migrationBuilder.DropColumn(
                name: "legal_classification",
                table: "stock_transfers");

            migrationBuilder.DropColumn(
                name: "updated_by",
                table: "stock_transfers");

            migrationBuilder.DropColumn(
                name: "created_at",
                table: "stock_transfer_items");

            migrationBuilder.DropColumn(
                name: "created_by",
                table: "stock_transfer_items");

            migrationBuilder.DropColumn(
                name: "damaged_quantity",
                table: "stock_transfer_items");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                table: "stock_transfer_items");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "stock_transfer_items");

            migrationBuilder.DropColumn(
                name: "unit_cost",
                table: "stock_transfer_items");

            migrationBuilder.DropColumn(
                name: "updated_at",
                table: "stock_transfer_items");

            migrationBuilder.DropColumn(
                name: "updated_by",
                table: "stock_transfer_items");

            migrationBuilder.AlterColumn<string>(
                name: "status",
                table: "stock_transfers",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldDefaultValue: "DRAFT");

            migrationBuilder.AlterColumn<string>(
                name: "notes",
                table: "stock_transfers",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(1000)",
                oldMaxLength: 1000,
                oldNullable: true);
        }
    }
}
