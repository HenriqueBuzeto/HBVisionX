using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMissingCommercialColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX IF EXISTS \"IX_sales_orders_idempotency_key\";");
            migrationBuilder.Sql("DROP INDEX IF EXISTS \"ux_purchase_order_approvals_active\";");

            migrationBuilder.Sql("ALTER TABLE sales ADD COLUMN IF NOT EXISTS customer_optical_prescription_id uuid NULL;");
            migrationBuilder.Sql("ALTER TABLE sales ADD COLUMN IF NOT EXISTS optical_data_status text NULL;");
            migrationBuilder.Sql("ALTER TABLE sales ADD COLUMN IF NOT EXISTS optical_service_required boolean NOT NULL DEFAULT false;");
            migrationBuilder.Sql("ALTER TABLE products ADD COLUMN IF NOT EXISTS origin_system text NULL;");

            // migrationBuilder.AddColumn<string>(
            //     name: "product_type",
            //     table: "products",
            //     type: "text",
            //     nullable: true);

            migrationBuilder.Sql("DROP TABLE IF EXISTS customer_optical_prescriptions CASCADE;");
            migrationBuilder.CreateTable(
                name: "customer_optical_prescriptions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    prescription_date = table.Column<DateOnly>(type: "date", nullable: true),
                    expiry_date = table.Column<DateOnly>(type: "date", nullable: true),
                    prescriber_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    prescriber_registration = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    notes = table.Column<string>(type: "text", nullable: true),
                    right_sphere = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    right_cylinder = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    right_axis = table.Column<int>(type: "integer", nullable: true),
                    right_addition = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    right_prism_horizontal = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    right_prism_horizontal_base = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    right_prism_vertical = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    right_prism_vertical_base = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    left_sphere = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    left_cylinder = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    left_axis = table.Column<int>(type: "integer", nullable: true),
                    left_addition = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    left_prism_horizontal = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    left_prism_horizontal_base = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    left_prism_vertical = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    left_prism_vertical_base = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_optical_prescriptions", x => x.id);
                    table.ForeignKey(
                        name: "FK_customer_optical_prescriptions_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.Sql("CREATE UNIQUE INDEX IF NOT EXISTS \"IX_sales_orders_idempotency_key\" ON sales_orders (idempotency_key) WHERE idempotency_key IS NOT NULL;");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_sales_customer_optical_prescription_id\" ON sales (customer_optical_prescription_id);");
            migrationBuilder.Sql("CREATE UNIQUE INDEX IF NOT EXISTS \"ux_purchase_order_approvals_active\" ON purchase_order_approvals (tenant_id, purchase_order_id, approval_level, sequence) WHERE invalidated_at IS NULL;");
            migrationBuilder.Sql("CREATE INDEX IF NOT EXISTS \"IX_customer_optical_prescriptions_customer_id\" ON customer_optical_prescriptions (customer_id);");

            migrationBuilder.Sql("ALTER TABLE sales DROP CONSTRAINT IF EXISTS \"FK_sales_customer_optical_prescriptions_customer_optical_presc~\";");
            migrationBuilder.AddForeignKey(
                name: "FK_sales_customer_optical_prescriptions_customer_optical_presc~",
                table: "sales",
                column: "customer_optical_prescription_id",
                principalTable: "customer_optical_prescriptions",
                principalColumn: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_sales_customer_optical_prescriptions_customer_optical_presc~",
                table: "sales");

            migrationBuilder.DropTable(
                name: "customer_optical_prescriptions");

            migrationBuilder.DropIndex(
                name: "IX_sales_orders_idempotency_key",
                table: "sales_orders");

            migrationBuilder.DropIndex(
                name: "IX_sales_customer_optical_prescription_id",
                table: "sales");

            migrationBuilder.DropIndex(
                name: "ux_purchase_order_approvals_active",
                table: "purchase_order_approvals");

            migrationBuilder.DropColumn(
                name: "customer_optical_prescription_id",
                table: "sales");

            migrationBuilder.DropColumn(
                name: "optical_data_status",
                table: "sales");

            migrationBuilder.DropColumn(
                name: "optical_service_required",
                table: "sales");

            migrationBuilder.DropColumn(
                name: "origin_system",
                table: "products");

            // migrationBuilder.DropColumn(
            //     name: "product_type",
            //     table: "products");

            migrationBuilder.CreateIndex(
                name: "IX_sales_orders_idempotency_key",
                table: "sales_orders",
                column: "idempotency_key",
                unique: true,
                filter: "idempotency_key IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ux_purchase_order_approvals_active",
                table: "purchase_order_approvals",
                columns: new[] { "tenant_id", "purchase_order_id", "approval_level", "sequence" },
                unique: true,
                filter: "invalidated_at IS NULL");
        }
    }
}
