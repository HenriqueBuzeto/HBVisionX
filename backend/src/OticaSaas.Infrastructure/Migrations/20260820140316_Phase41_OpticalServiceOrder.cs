using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Phase41_OpticalServiceOrder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
DROP TABLE IF EXISTS service_order_remakes CASCADE;
DROP TABLE IF EXISTS service_order_lenses CASCADE;
DROP TABLE IF EXISTS service_order_lab_trackings CASCADE;
DROP TABLE IF EXISTS service_order_inspections CASCADE;
DROP TABLE IF EXISTS service_order_event_logs CASCADE;
DROP TABLE IF EXISTS optical_service_orders CASCADE;
DROP TABLE IF EXISTS optical_service_order_sequences CASCADE;
");

            migrationBuilder.CreateTable(
                name: "optical_service_order_sequences",
                columns: table => new
                {
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    year = table.Column<int>(type: "integer", nullable: false),
                    last_number = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_optical_service_order_sequences", x => new { x.tenant_id, x.branch_id, x.year });
                });

            migrationBuilder.CreateTable(
                name: "optical_service_orders",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    order_number = table.Column<string>(type: "text", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    quote_id = table.Column<Guid>(type: "uuid", nullable: true),
                    sale_id = table.Column<Guid>(type: "uuid", nullable: true),
                    status = table.Column<string>(type: "text", nullable: false),
                    hold_previous_status = table.Column<string>(type: "text", nullable: true),
                    expected_delivery_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    delivered_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    version = table.Column<long>(type: "bigint", nullable: false),
                    prescription_date = table.Column<DateOnly>(type: "date", nullable: true),
                    expiry_date = table.Column<DateOnly>(type: "date", nullable: true),
                    prescriber_name = table.Column<string>(type: "text", nullable: true),
                    prescriber_registration = table.Column<string>(type: "text", nullable: true),
                    notes = table.Column<string>(type: "text", nullable: true),
                    source_prescription_id = table.Column<Guid>(type: "uuid", nullable: true),
                    right_eye_sphere = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: false),
                    right_eye_cylinder = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: false),
                    right_eye_axis = table.Column<int>(type: "integer", nullable: true),
                    right_eye_addition = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: false),
                    right_eye_prism_horizontal = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    right_eye_prism_horizontal_base = table.Column<string>(type: "text", nullable: true),
                    right_eye_prism_vertical = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    right_eye_prism_vertical_base = table.Column<string>(type: "text", nullable: true),
                    left_eye_sphere = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: false),
                    left_eye_cylinder = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: false),
                    left_eye_axis = table.Column<int>(type: "integer", nullable: true),
                    left_eye_addition = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: false),
                    left_eye_prism_horizontal = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    left_eye_prism_horizontal_base = table.Column<string>(type: "text", nullable: true),
                    left_eye_prism_vertical = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    left_eye_prism_vertical_base = table.Column<string>(type: "text", nullable: true),
                    measurements_dnp_right = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    measurements_dnp_left = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    measurements_binocular_pd = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    measurements_right_height = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    measurements_left_height = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    measurements_near_pd = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    frame_source = table.Column<string>(type: "text", nullable: false),
                    frame_product_id = table.Column<Guid>(type: "uuid", nullable: true),
                    frame_product_variant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    frame_brand = table.Column<string>(type: "text", nullable: true),
                    frame_model = table.Column<string>(type: "text", nullable: true),
                    frame_reference = table.Column<string>(type: "text", nullable: true),
                    frame_sku = table.Column<string>(type: "text", nullable: true),
                    frame_color = table.Column<string>(type: "text", nullable: true),
                    frame_material = table.Column<string>(type: "text", nullable: true),
                    frame_shape = table.Column<string>(type: "text", nullable: true),
                    frame_measure_a = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    frame_measure_b = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    frame_dbl = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    frame_ed = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    frame_temple_length = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_optical_service_orders", x => x.id);
                    table.ForeignKey(
                        name: "FK_optical_service_orders_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_optical_service_orders_product_variants_frame_product_varia~",
                        column: x => x.frame_product_variant_id,
                        principalTable: "product_variants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_optical_service_orders_products_frame_product_id",
                        column: x => x.frame_product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_optical_service_orders_quotes_quote_id",
                        column: x => x.quote_id,
                        principalTable: "quotes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_optical_service_orders_sales_sale_id",
                        column: x => x.sale_id,
                        principalTable: "sales",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "service_order_event_logs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    optical_service_order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    event_type = table.Column<string>(type: "text", nullable: false),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    details = table.Column<string>(type: "text", nullable: false),
                    metadata_json = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_service_order_event_logs", x => x.id);
                    table.ForeignKey(
                        name: "FK_service_order_event_logs_optical_service_orders_optical_ser~",
                        column: x => x.optical_service_order_id,
                        principalTable: "optical_service_orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "service_order_inspections",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    optical_service_order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    inspected_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    inspected_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    attempt_number = table.Column<int>(type: "integer", nullable: false),
                    outcome = table.Column<string>(type: "text", nullable: false),
                    right_eye_sphere = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    right_eye_cylinder = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    right_eye_axis = table.Column<int>(type: "integer", nullable: true),
                    right_eye_addition = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    left_eye_sphere = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    left_eye_cylinder = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    left_eye_axis = table.Column<int>(type: "integer", nullable: true),
                    left_eye_addition = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    right_dnp = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    left_dnp = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    right_height = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    left_height = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    checklist_json = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_service_order_inspections", x => x.id);
                    table.ForeignKey(
                        name: "FK_service_order_inspections_optical_service_orders_optical_se~",
                        column: x => x.optical_service_order_id,
                        principalTable: "optical_service_orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "service_order_lab_trackings",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    lab_supplier_id = table.Column<Guid>(type: "uuid", nullable: true),
                    external_order_number = table.Column<string>(type: "text", nullable: true),
                    sent_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    expected_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    returned_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_service_order_lab_trackings", x => x.id);
                    table.ForeignKey(
                        name: "FK_service_order_lab_trackings_optical_service_orders_id",
                        column: x => x.id,
                        principalTable: "optical_service_orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_service_order_lab_trackings_suppliers_lab_supplier_id",
                        column: x => x.lab_supplier_id,
                        principalTable: "suppliers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "service_order_lenses",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    optical_service_order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    eye = table.Column<string>(type: "text", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: true),
                    product_variant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    description = table.Column<string>(type: "text", nullable: false),
                    manufacturer = table.Column<string>(type: "text", nullable: false),
                    line = table.Column<string>(type: "text", nullable: false),
                    design = table.Column<string>(type: "text", nullable: false),
                    vision_type = table.Column<string>(type: "text", nullable: false),
                    material = table.Column<string>(type: "text", nullable: false),
                    refractive_index = table.Column<string>(type: "text", nullable: false),
                    treatment = table.Column<string>(type: "text", nullable: false),
                    photochromic = table.Column<bool>(type: "boolean", nullable: false),
                    photochromic_technology = table.Column<string>(type: "text", nullable: false),
                    polarized = table.Column<bool>(type: "boolean", nullable: false),
                    color = table.Column<string>(type: "text", nullable: false),
                    diameter = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    notes = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_service_order_lenses", x => x.id);
                    table.ForeignKey(
                        name: "FK_service_order_lenses_optical_service_orders_optical_service~",
                        column: x => x.optical_service_order_id,
                        principalTable: "optical_service_orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_service_order_lenses_product_variants_product_variant_id",
                        column: x => x.product_variant_id,
                        principalTable: "product_variants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_service_order_lenses_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "service_order_remakes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    optical_service_order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    reason_code = table.Column<string>(type: "text", nullable: false),
                    responsible_party = table.Column<string>(type: "text", nullable: false),
                    lab_supplier_id = table.Column<Guid>(type: "uuid", nullable: true),
                    started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    returned_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    additional_cost = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_service_order_remakes", x => x.id);
                    table.ForeignKey(
                        name: "FK_service_order_remakes_optical_service_orders_optical_servic~",
                        column: x => x.optical_service_order_id,
                        principalTable: "optical_service_orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_optical_service_orders_customer_id",
                table: "optical_service_orders",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "IX_optical_service_orders_frame_product_id",
                table: "optical_service_orders",
                column: "frame_product_id");

            migrationBuilder.CreateIndex(
                name: "IX_optical_service_orders_frame_product_variant_id",
                table: "optical_service_orders",
                column: "frame_product_variant_id");

            migrationBuilder.CreateIndex(
                name: "IX_optical_service_orders_quote_id",
                table: "optical_service_orders",
                column: "quote_id");

            migrationBuilder.CreateIndex(
                name: "IX_optical_service_orders_sale_id",
                table: "optical_service_orders",
                column: "sale_id");

            migrationBuilder.CreateIndex(
                name: "IX_optical_service_orders_tenant_id_branch_id",
                table: "optical_service_orders",
                columns: new[] { "tenant_id", "branch_id" });

            migrationBuilder.CreateIndex(
                name: "IX_optical_service_orders_tenant_id_branch_id_order_number",
                table: "optical_service_orders",
                columns: new[] { "tenant_id", "branch_id", "order_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_service_order_event_logs_optical_service_order_id_occurred_~",
                table: "service_order_event_logs",
                columns: new[] { "optical_service_order_id", "occurred_at" });

            migrationBuilder.CreateIndex(
                name: "IX_service_order_inspections_optical_service_order_id_attempt_~",
                table: "service_order_inspections",
                columns: new[] { "optical_service_order_id", "attempt_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_service_order_lab_trackings_lab_supplier_id",
                table: "service_order_lab_trackings",
                column: "lab_supplier_id");

            migrationBuilder.CreateIndex(
                name: "IX_service_order_lenses_optical_service_order_id_eye",
                table: "service_order_lenses",
                columns: new[] { "optical_service_order_id", "eye" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_service_order_lenses_product_id",
                table: "service_order_lenses",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "IX_service_order_lenses_product_variant_id",
                table: "service_order_lenses",
                column: "product_variant_id");

            migrationBuilder.CreateIndex(
                name: "IX_service_order_remakes_optical_service_order_id",
                table: "service_order_remakes",
                column: "optical_service_order_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "optical_service_order_sequences");

            migrationBuilder.DropTable(
                name: "service_order_event_logs");

            migrationBuilder.DropTable(
                name: "service_order_inspections");

            migrationBuilder.DropTable(
                name: "service_order_lab_trackings");

            migrationBuilder.DropTable(
                name: "service_order_lenses");

            migrationBuilder.DropTable(
                name: "service_order_remakes");

            migrationBuilder.DropTable(
                name: "optical_service_orders");
        }
    }
}
