using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddOpticalConditionalAndConsignmentEnterprise : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "consignment_agreements",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    agreement_number = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    modality = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false, defaultValue: "INBOUND_CONSIGNMENT"),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    warehouse_id = table.Column<Guid>(type: "uuid", nullable: false),
                    supplier_id = table.Column<Guid>(type: "uuid", nullable: true),
                    partner_branch_id = table.Column<Guid>(type: "uuid", nullable: true),
                    start_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    end_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, defaultValue: "DRAFT"),
                    fiscal_status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, defaultValue: "NOT_REQUIRED"),
                    fiscal_document_id = table.Column<Guid>(type: "uuid", nullable: true),
                    fiscal_document_key = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    commission_percentage = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false, defaultValue: 0m),
                    settlement_terms = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    version = table.Column<long>(type: "bigint", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_consignment_agreements", x => x.id);
                    table.ForeignKey(
                        name: "FK_consignment_agreements_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_consignment_agreements_branches_partner_branch_id",
                        column: x => x.partner_branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_consignment_agreements_fiscal_documents_fiscal_document_id",
                        column: x => x.fiscal_document_id,
                        principalTable: "fiscal_documents",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_consignment_agreements_suppliers_supplier_id",
                        column: x => x.supplier_id,
                        principalTable: "suppliers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_consignment_agreements_warehouses_warehouse_id",
                        column: x => x.warehouse_id,
                        principalTable: "warehouses",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "optical_conditionals",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    conditional_number = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    warehouse_id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    responsible_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    dispatched_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    due_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    fiscal_due_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, defaultValue: "DRAFT"),
                    fiscal_framework = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, defaultValue: "INTERNAL_DISPENSED"),
                    fiscal_status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, defaultValue: "NOT_REQUIRED"),
                    fiscal_document_id = table.Column<Guid>(type: "uuid", nullable: true),
                    fiscal_document_key = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    term_accepted_hash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    term_accepted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    version = table.Column<long>(type: "bigint", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_optical_conditionals", x => x.id);
                    table.ForeignKey(
                        name: "FK_optical_conditionals_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_optical_conditionals_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_optical_conditionals_fiscal_documents_fiscal_document_id",
                        column: x => x.fiscal_document_id,
                        principalTable: "fiscal_documents",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_optical_conditionals_warehouses_warehouse_id",
                        column: x => x.warehouse_id,
                        principalTable: "warehouses",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "consignment_agreement_items",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    consignment_agreement_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_variant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    agreed_quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    received_or_shipped_quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false, defaultValue: 0m),
                    sold_quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false, defaultValue: 0m),
                    returned_quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false, defaultValue: 0m),
                    unit_agreed_price = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    unit_cost = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_consignment_agreement_items", x => x.id);
                    table.ForeignKey(
                        name: "FK_consignment_agreement_items_consignment_agreements_consignm~",
                        column: x => x.consignment_agreement_id,
                        principalTable: "consignment_agreements",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_consignment_agreement_items_product_variants_product_varian~",
                        column: x => x.product_variant_id,
                        principalTable: "product_variants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_consignment_agreement_items_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "consignment_events",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    consignment_agreement_id = table.Column<Guid>(type: "uuid", nullable: false),
                    event_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    metadata_json = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_consignment_events", x => x.id);
                    table.ForeignKey(
                        name: "FK_consignment_events_consignment_agreements_consignment_agree~",
                        column: x => x.consignment_agreement_id,
                        principalTable: "consignment_agreements",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "optical_conditional_events",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    optical_conditional_id = table.Column<Guid>(type: "uuid", nullable: false),
                    event_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    metadata_json = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_optical_conditional_events", x => x.id);
                    table.ForeignKey(
                        name: "FK_optical_conditional_events_optical_conditionals_optical_con~",
                        column: x => x.optical_conditional_id,
                        principalTable: "optical_conditionals",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "optical_conditional_items",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    optical_conditional_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_variant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    delivered_quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    returned_quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false, defaultValue: 0m),
                    converted_quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false, defaultValue: 0m),
                    damaged_quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false, defaultValue: 0m),
                    reference_price = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    unit_cost = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    return_inspection_notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_optical_conditional_items", x => x.id);
                    table.ForeignKey(
                        name: "FK_optical_conditional_items_optical_conditionals_optical_cond~",
                        column: x => x.optical_conditional_id,
                        principalTable: "optical_conditionals",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_optical_conditional_items_product_variants_product_variant_~",
                        column: x => x.product_variant_id,
                        principalTable: "product_variants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_optical_conditional_items_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_consignment_agreement_items_consignment_agreement_id",
                table: "consignment_agreement_items",
                column: "consignment_agreement_id");

            migrationBuilder.CreateIndex(
                name: "IX_consignment_agreement_items_product_id",
                table: "consignment_agreement_items",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "IX_consignment_agreement_items_product_variant_id",
                table: "consignment_agreement_items",
                column: "product_variant_id");

            migrationBuilder.CreateIndex(
                name: "IX_consignment_agreement_items_tenant_id_consignment_agreement~",
                table: "consignment_agreement_items",
                columns: new[] { "tenant_id", "consignment_agreement_id" });

            migrationBuilder.CreateIndex(
                name: "IX_consignment_agreements_branch_id",
                table: "consignment_agreements",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "IX_consignment_agreements_fiscal_document_id",
                table: "consignment_agreements",
                column: "fiscal_document_id");

            migrationBuilder.CreateIndex(
                name: "IX_consignment_agreements_partner_branch_id",
                table: "consignment_agreements",
                column: "partner_branch_id");

            migrationBuilder.CreateIndex(
                name: "IX_consignment_agreements_supplier_id",
                table: "consignment_agreements",
                column: "supplier_id");

            migrationBuilder.CreateIndex(
                name: "IX_consignment_agreements_tenant_id_agreement_number",
                table: "consignment_agreements",
                columns: new[] { "tenant_id", "agreement_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_consignment_agreements_tenant_id_modality",
                table: "consignment_agreements",
                columns: new[] { "tenant_id", "modality" });

            migrationBuilder.CreateIndex(
                name: "IX_consignment_agreements_tenant_id_status",
                table: "consignment_agreements",
                columns: new[] { "tenant_id", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_consignment_agreements_warehouse_id",
                table: "consignment_agreements",
                column: "warehouse_id");

            migrationBuilder.CreateIndex(
                name: "IX_consignment_events_consignment_agreement_id",
                table: "consignment_events",
                column: "consignment_agreement_id");

            migrationBuilder.CreateIndex(
                name: "IX_consignment_events_tenant_id_consignment_agreement_id",
                table: "consignment_events",
                columns: new[] { "tenant_id", "consignment_agreement_id" });

            migrationBuilder.CreateIndex(
                name: "IX_optical_conditional_events_optical_conditional_id",
                table: "optical_conditional_events",
                column: "optical_conditional_id");

            migrationBuilder.CreateIndex(
                name: "IX_optical_conditional_events_tenant_id_optical_conditional_id",
                table: "optical_conditional_events",
                columns: new[] { "tenant_id", "optical_conditional_id" });

            migrationBuilder.CreateIndex(
                name: "IX_optical_conditional_items_optical_conditional_id",
                table: "optical_conditional_items",
                column: "optical_conditional_id");

            migrationBuilder.CreateIndex(
                name: "IX_optical_conditional_items_product_id",
                table: "optical_conditional_items",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "IX_optical_conditional_items_product_variant_id",
                table: "optical_conditional_items",
                column: "product_variant_id");

            migrationBuilder.CreateIndex(
                name: "IX_optical_conditional_items_tenant_id_optical_conditional_id",
                table: "optical_conditional_items",
                columns: new[] { "tenant_id", "optical_conditional_id" });

            migrationBuilder.CreateIndex(
                name: "IX_optical_conditionals_branch_id",
                table: "optical_conditionals",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "IX_optical_conditionals_customer_id",
                table: "optical_conditionals",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "IX_optical_conditionals_fiscal_document_id",
                table: "optical_conditionals",
                column: "fiscal_document_id");

            migrationBuilder.CreateIndex(
                name: "IX_optical_conditionals_tenant_id_conditional_number",
                table: "optical_conditionals",
                columns: new[] { "tenant_id", "conditional_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_optical_conditionals_tenant_id_customer_id",
                table: "optical_conditionals",
                columns: new[] { "tenant_id", "customer_id" });

            migrationBuilder.CreateIndex(
                name: "IX_optical_conditionals_tenant_id_due_date",
                table: "optical_conditionals",
                columns: new[] { "tenant_id", "due_date" });

            migrationBuilder.CreateIndex(
                name: "IX_optical_conditionals_tenant_id_status",
                table: "optical_conditionals",
                columns: new[] { "tenant_id", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_optical_conditionals_warehouse_id",
                table: "optical_conditionals",
                column: "warehouse_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "consignment_agreement_items");

            migrationBuilder.DropTable(
                name: "consignment_events");

            migrationBuilder.DropTable(
                name: "optical_conditional_events");

            migrationBuilder.DropTable(
                name: "optical_conditional_items");

            migrationBuilder.DropTable(
                name: "consignment_agreements");

            migrationBuilder.DropTable(
                name: "optical_conditionals");
        }
    }
}
