using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSprint30AOpticalCatalogAndPrescriptions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "contact",
                table: "suppliers");

            migrationBuilder.DropColumn(
                name: "contact",
                table: "laboratories");

            migrationBuilder.AlterColumn<string>(
                name: "address",
                table: "suppliers",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "jsonb",
                oldNullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "active",
                table: "suppliers",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "contact_name",
                table: "suppliers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "email",
                table: "suppliers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "phone",
                table: "suppliers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "state_registration",
                table: "suppliers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "supplier_type",
                table: "suppliers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "product_type",
                table: "products",
                type: "text",
                nullable: false,
                defaultValue: "accessory");

            migrationBuilder.Sql("UPDATE products SET product_type = 'accessory' WHERE product_type IS NULL OR product_type = '';");

            migrationBuilder.AlterColumn<string>(
                name: "address",
                table: "laboratories",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "jsonb",
                oldNullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "active",
                table: "laboratories",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "city",
                table: "laboratories",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "contact_name",
                table: "laboratories",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "default_deadline_days",
                table: "laboratories",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "document",
                table: "laboratories",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "email",
                table: "laboratories",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "phone",
                table: "laboratories",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "state",
                table: "laboratories",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "whatsapp",
                table: "laboratories",
                type: "text",
                nullable: true);

            migrationBuilder.Sql(@"
DROP TABLE IF EXISTS optical_work_order_status_histories CASCADE;
DROP TABLE IF EXISTS optical_work_order_items CASCADE;
DROP TABLE IF EXISTS contact_lenses CASCADE;
DROP TABLE IF EXISTS frames CASCADE;
DROP TABLE IF EXISTS lenses CASCADE;
DROP TABLE IF EXISTS prescriptions CASCADE;
DROP TABLE IF EXISTS optical_work_orders CASCADE;
");

            migrationBuilder.CreateTable(
                name: "frames",
                columns: table => new
                {
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    model = table.Column<string>(type: "text", nullable: false),
                    color = table.Column<string>(type: "text", nullable: true),
                    material = table.Column<string>(type: "text", nullable: true),
                    gender = table.Column<string>(type: "text", nullable: true),
                    shape = table.Column<string>(type: "text", nullable: true),
                    bridge = table.Column<int>(type: "integer", nullable: true),
                    temple = table.Column<int>(type: "integer", nullable: true),
                    eye_size = table.Column<int>(type: "integer", nullable: true),
                    manufacturer_code = table.Column<string>(type: "text", nullable: true),
                    internal_code = table.Column<string>(type: "text", nullable: true),
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_frames", x => x.product_id);
                    table.ForeignKey(
                        name: "FK_frames_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "lenses",
                columns: table => new
                {
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    manufacturer = table.Column<string>(type: "text", nullable: false),
                    line = table.Column<string>(type: "text", nullable: true),
                    lens_type = table.Column<string>(type: "text", nullable: true),
                    index = table.Column<decimal>(type: "numeric", nullable: true),
                    material = table.Column<string>(type: "text", nullable: true),
                    blue_light = table.Column<bool>(type: "boolean", nullable: false),
                    photosensitive = table.Column<bool>(type: "boolean", nullable: false),
                    polarized = table.Column<bool>(type: "boolean", nullable: false),
                    anti_reflective = table.Column<bool>(type: "boolean", nullable: false),
                    warranty_months = table.Column<int>(type: "integer", nullable: true),
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_lenses", x => x.product_id);
                    table.ForeignKey(
                        name: "FK_lenses_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "prescriptions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    doctor_id = table.Column<Guid>(type: "uuid", nullable: false),
                    exam_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    expiry_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    od_spherical = table.Column<decimal>(type: "numeric", nullable: true),
                    od_cylinder = table.Column<decimal>(type: "numeric", nullable: true),
                    od_axis = table.Column<int>(type: "integer", nullable: true),
                    od_addition = table.Column<decimal>(type: "numeric", nullable: true),
                    od_prism = table.Column<decimal>(type: "numeric", nullable: true),
                    oe_spherical = table.Column<decimal>(type: "numeric", nullable: true),
                    oe_cylinder = table.Column<decimal>(type: "numeric", nullable: true),
                    oe_axis = table.Column<int>(type: "integer", nullable: true),
                    oe_addition = table.Column<decimal>(type: "numeric", nullable: true),
                    oe_prism = table.Column<decimal>(type: "numeric", nullable: true),
                    dnp_od = table.Column<decimal>(type: "numeric", nullable: true),
                    dnp_oe = table.Column<decimal>(type: "numeric", nullable: true),
                    height_od = table.Column<decimal>(type: "numeric", nullable: true),
                    height_oe = table.Column<decimal>(type: "numeric", nullable: true),
                    notes = table.Column<string>(type: "text", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_prescriptions", x => x.id);
                    table.ForeignKey(
                        name: "FK_prescriptions_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_prescriptions_doctors_doctor_id",
                        column: x => x.doctor_id,
                        principalTable: "doctors",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "optical_work_orders",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    sale_id = table.Column<Guid>(type: "uuid", nullable: true),
                    prescription_id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    notes = table.Column<string>(type: "text", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_optical_work_orders", x => x.id);
                    table.ForeignKey(
                        name: "FK_optical_work_orders_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_optical_work_orders_prescriptions_prescription_id",
                        column: x => x.prescription_id,
                        principalTable: "prescriptions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_optical_work_orders_sales_sale_id",
                        column: x => x.sale_id,
                        principalTable: "sales",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "optical_work_order_items",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    optical_work_order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: true),
                    description = table.Column<string>(type: "text", nullable: false),
                    quantity = table.Column<decimal>(type: "numeric", nullable: false),
                    unit_price = table.Column<decimal>(type: "numeric", nullable: false),
                    item_type = table.Column<string>(type: "text", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_optical_work_order_items", x => x.id);
                    table.ForeignKey(
                        name: "FK_optical_work_order_items_optical_work_orders_optical_work_o~",
                        column: x => x.optical_work_order_id,
                        principalTable: "optical_work_orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_optical_work_order_items_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "optical_work_order_status_histories",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    optical_work_order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    previous_status = table.Column<string>(type: "text", nullable: true),
                    new_status = table.Column<string>(type: "text", nullable: false),
                    changed_by = table.Column<Guid>(type: "uuid", nullable: false),
                    changed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    reason = table.Column<string>(type: "text", nullable: true),
                    notes = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_optical_work_order_status_histories", x => x.id);
                    table.ForeignKey(
                        name: "FK_optical_work_order_status_histories_optical_work_orders_opt~",
                        column: x => x.optical_work_order_id,
                        principalTable: "optical_work_orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_products_tenant_id_sku",
                table: "products",
                columns: new[] { "tenant_id", "sku" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Product_ProductType",
                table: "products",
                sql: "product_type IN ('frame', 'lens', 'contact_lens', 'accessory', 'service', 'assembled_glasses')");

            migrationBuilder.CreateIndex(
                name: "IX_frames_tenant_id_manufacturer_code",
                table: "frames",
                columns: new[] { "tenant_id", "manufacturer_code" });

            migrationBuilder.CreateIndex(
                name: "IX_optical_work_order_items_optical_work_order_id",
                table: "optical_work_order_items",
                column: "optical_work_order_id");

            migrationBuilder.CreateIndex(
                name: "IX_optical_work_order_items_product_id",
                table: "optical_work_order_items",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "IX_optical_work_order_status_histories_optical_work_order_id",
                table: "optical_work_order_status_histories",
                column: "optical_work_order_id");

            migrationBuilder.CreateIndex(
                name: "IX_optical_work_orders_customer_id",
                table: "optical_work_orders",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "IX_optical_work_orders_prescription_id",
                table: "optical_work_orders",
                column: "prescription_id");

            migrationBuilder.CreateIndex(
                name: "IX_optical_work_orders_sale_id",
                table: "optical_work_orders",
                column: "sale_id");

            migrationBuilder.CreateIndex(
                name: "IX_prescriptions_customer_id",
                table: "prescriptions",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "IX_prescriptions_doctor_id",
                table: "prescriptions",
                column: "doctor_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "frames");

            migrationBuilder.DropTable(
                name: "lenses");

            migrationBuilder.DropTable(
                name: "optical_work_order_items");

            migrationBuilder.DropTable(
                name: "optical_work_order_status_histories");

            migrationBuilder.DropTable(
                name: "optical_work_orders");

            migrationBuilder.DropTable(
                name: "prescriptions");

            migrationBuilder.DropIndex(
                name: "IX_products_tenant_id_sku",
                table: "products");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Product_ProductType",
                table: "products");

            migrationBuilder.DropColumn(
                name: "active",
                table: "suppliers");

            migrationBuilder.DropColumn(
                name: "contact_name",
                table: "suppliers");

            migrationBuilder.DropColumn(
                name: "email",
                table: "suppliers");

            migrationBuilder.DropColumn(
                name: "phone",
                table: "suppliers");

            migrationBuilder.DropColumn(
                name: "state_registration",
                table: "suppliers");

            migrationBuilder.DropColumn(
                name: "supplier_type",
                table: "suppliers");

            migrationBuilder.DropColumn(
                name: "product_type",
                table: "products");

            migrationBuilder.DropColumn(
                name: "active",
                table: "laboratories");

            migrationBuilder.DropColumn(
                name: "city",
                table: "laboratories");

            migrationBuilder.DropColumn(
                name: "contact_name",
                table: "laboratories");

            migrationBuilder.DropColumn(
                name: "default_deadline_days",
                table: "laboratories");

            migrationBuilder.DropColumn(
                name: "document",
                table: "laboratories");

            migrationBuilder.DropColumn(
                name: "email",
                table: "laboratories");

            migrationBuilder.DropColumn(
                name: "phone",
                table: "laboratories");

            migrationBuilder.DropColumn(
                name: "state",
                table: "laboratories");

            migrationBuilder.DropColumn(
                name: "whatsapp",
                table: "laboratories");

            migrationBuilder.AlterColumn<string>(
                name: "address",
                table: "suppliers",
                type: "jsonb",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250,
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "contact",
                table: "suppliers",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "address",
                table: "laboratories",
                type: "jsonb",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250,
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "contact",
                table: "laboratories",
                type: "jsonb",
                nullable: true);
        }
    }
}
