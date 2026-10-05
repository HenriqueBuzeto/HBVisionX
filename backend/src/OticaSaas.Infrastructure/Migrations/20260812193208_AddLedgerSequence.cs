using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddLedgerSequence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
DROP TABLE IF EXISTS stock_inventory_counts CASCADE;
DROP TABLE IF EXISTS stock_inventory_scopes CASCADE;
DROP TABLE IF EXISTS stock_inventory_status_histories CASCADE;
DROP TABLE IF EXISTS stock_inventory_items CASCADE;
DROP TABLE IF EXISTS stock_inventories CASCADE;
");

            migrationBuilder.AddColumn<long>(
                name: "ledger_sequence",
                table: "stock_movements",
                type: "bigint",
                nullable: false,
                defaultValue: 0L)
                .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn);

            migrationBuilder.CreateTable(
                name: "stock_inventories",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    warehouse_id = table.Column<Guid>(type: "uuid", nullable: true),
                    inventory_number = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, defaultValue: "DRAFT"),
                    name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    planned_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    snapshot_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    snapshot_ledger_sequence = table.Column<long>(type: "bigint", nullable: true),
                    posted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    cancel_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_stock_inventories", x => x.id);
                    table.ForeignKey(
                        name: "FK_stock_inventories_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_stock_inventories_warehouses_warehouse_id",
                        column: x => x.warehouse_id,
                        principalTable: "warehouses",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "stock_inventory_items",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    inventory_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_variant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    is_unexpected = table.Column<bool>(type: "boolean", nullable: false),
                    snapshot_quantity = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    snapshot_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    snapshot_ledger_sequence = table.Column<long>(type: "bigint", nullable: true),
                    final_counted_quantity = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    final_counted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    expected_at_final_count = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    difference_quantity = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    adjustment_movement_id = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_stock_inventory_items", x => x.id);
                    table.ForeignKey(
                        name: "FK_stock_inventory_items_product_variants_product_variant_id",
                        column: x => x.product_variant_id,
                        principalTable: "product_variants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_stock_inventory_items_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_stock_inventory_items_stock_inventories_inventory_id",
                        column: x => x.inventory_id,
                        principalTable: "stock_inventories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "stock_inventory_scopes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    inventory_id = table.Column<Guid>(type: "uuid", nullable: false),
                    scope_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    category_id = table.Column<Guid>(type: "uuid", nullable: true),
                    brand_id = table.Column<Guid>(type: "uuid", nullable: true),
                    product_ids = table.Column<List<Guid>>(type: "uuid[]", nullable: true),
                    include_items_with_zero_balance = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_stock_inventory_scopes", x => x.id);
                    table.ForeignKey(
                        name: "FK_stock_inventory_scopes_stock_inventories_inventory_id",
                        column: x => x.inventory_id,
                        principalTable: "stock_inventories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "stock_inventory_status_histories",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    inventory_id = table.Column<Guid>(type: "uuid", nullable: false),
                    from_status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    to_status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    changed_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_stock_inventory_status_histories", x => x.id);
                    table.ForeignKey(
                        name: "FK_stock_inventory_status_histories_stock_inventories_inventor~",
                        column: x => x.inventory_id,
                        principalTable: "stock_inventories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "stock_inventory_counts",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    inventory_item_id = table.Column<Guid>(type: "uuid", nullable: false),
                    count_number = table.Column<int>(type: "integer", nullable: false),
                    counted_quantity = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    counted_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    counted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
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
                    table.PrimaryKey("PK_stock_inventory_counts", x => x.id);
                    table.ForeignKey(
                        name: "FK_stock_inventory_counts_stock_inventory_items_inventory_item~",
                        column: x => x.inventory_item_id,
                        principalTable: "stock_inventory_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ux_stock_movements_ledger_sequence",
                table: "stock_movements",
                column: "ledger_sequence",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_stock_inventories_branch_id",
                table: "stock_inventories",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "ix_stock_inventories_tenant_id",
                table: "stock_inventories",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "IX_stock_inventories_warehouse_id",
                table: "stock_inventories",
                column: "warehouse_id");

            migrationBuilder.CreateIndex(
                name: "ux_stock_inventories_number",
                table: "stock_inventories",
                columns: new[] { "tenant_id", "inventory_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_stock_inventory_counts_item_id",
                table: "stock_inventory_counts",
                column: "inventory_item_id");

            migrationBuilder.CreateIndex(
                name: "ix_stock_inventory_items_inventory_id",
                table: "stock_inventory_items",
                column: "inventory_id");

            migrationBuilder.CreateIndex(
                name: "IX_stock_inventory_items_product_id",
                table: "stock_inventory_items",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "IX_stock_inventory_items_product_variant_id",
                table: "stock_inventory_items",
                column: "product_variant_id");

            migrationBuilder.CreateIndex(
                name: "ux_stock_inventory_items_product",
                table: "stock_inventory_items",
                columns: new[] { "inventory_id", "product_id", "product_variant_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_stock_inventory_scopes_inventory_id",
                table: "stock_inventory_scopes",
                column: "inventory_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_stock_inventory_status_histories_inventory_id",
                table: "stock_inventory_status_histories",
                column: "inventory_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "stock_inventory_counts");

            migrationBuilder.DropTable(
                name: "stock_inventory_scopes");

            migrationBuilder.DropTable(
                name: "stock_inventory_status_histories");

            migrationBuilder.DropTable(
                name: "stock_inventory_items");

            migrationBuilder.DropTable(
                name: "stock_inventories");

            migrationBuilder.DropIndex(
                name: "ux_stock_movements_ledger_sequence",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "ledger_sequence",
                table: "stock_movements");
        }
    }
}
