using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    public partial class AddSupplierInvoiceStage3 : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
DROP TABLE IF EXISTS supplier_invoice_events CASCADE;
DROP TABLE IF EXISTS supplier_invoice_status_histories CASCADE;
DROP TABLE IF EXISTS supplier_invoice_divergences CASCADE;
DROP TABLE IF EXISTS supplier_invoice_product_mappings CASCADE;
DROP TABLE IF EXISTS supplier_invoice_item_taxes CASCADE;
DROP TABLE IF EXISTS supplier_invoice_items CASCADE;
DROP TABLE IF EXISTS supplier_invoice_xml_files CASCADE;
DROP TABLE IF EXISTS supplier_invoice_import_jobs CASCADE;
DROP TABLE IF EXISTS supplier_candidates CASCADE;
");
            // Create supplier_candidates table
            migrationBuilder.CreateTable(
                name: "supplier_candidates",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    cnpj = table.Column<string>(type: "character varying(14)", maxLength: 14, nullable: false),
                    name = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    state_registration = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    address = table.Column<string>(type: "text", nullable: true),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, defaultValue: "PENDING_REVIEW"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    approved_by = table.Column<Guid>(type: "uuid", nullable: false),
                    approved_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_supplier_candidates", x => x.id);
                });

            // Create supplier_invoice_import_jobs table
            migrationBuilder.CreateTable(
                name: "supplier_invoice_import_jobs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    supplier_invoice_id = table.Column<Guid>(type: "uuid", nullable: true),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    original_file_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    content_length = table.Column<long>(type: "bigint", nullable: false),
                    xml_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    completed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    failed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    failure_code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    failure_message = table.Column<string>(type: "text", nullable: true),
                    attempt_count = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    idempotency_key = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    correlation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    temporary_storage_key = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    final_storage_key = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    storage_status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    cleanup_required = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    last_storage_error = table.Column<string>(type: "text", nullable: true),
                    next_retry_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_supplier_invoice_import_jobs", x => x.id);
                });

            // Create supplier_invoice_xml_files table
            migrationBuilder.CreateTable(
                name: "supplier_invoice_xml_files",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    supplier_invoice_id = table.Column<Guid>(type: "uuid", nullable: true),
                    import_job_id = table.Column<Guid>(type: "uuid", nullable: false),
                    storage_provider = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    storage_key = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    content_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    size = table.Column<long>(type: "bigint", nullable: false),
                    hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    original_file_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    uploaded_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    uploaded_by = table.Column<Guid>(type: "uuid", nullable: false),
                    is_original = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    retention_status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_supplier_invoice_xml_files", x => x.id);
                    table.ForeignKey(
                        name: "FK_supplier_invoice_xml_files_supplier_invoice_import_jobs_im~",
                        column: x => x.import_job_id,
                        principalTable: "supplier_invoice_import_jobs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            // Alter supplier_invoices columns
            migrationBuilder.AlterColumn<Guid>(
                name: "supplier_id",
                table: "supplier_invoices",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "xml_content",
                table: "supplier_invoices",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AddColumn<Guid>(
                name: "supplier_candidate_id",
                table: "supplier_invoices",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "series",
                table: "supplier_invoices",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "model",
                table: "supplier_invoices",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "operation_date",
                table: "supplier_invoices",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "issuer_cnpj",
                table: "supplier_invoices",
                type: "character varying(14)",
                maxLength: 14,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "issuer_name",
                table: "supplier_invoices",
                type: "character varying(250)",
                maxLength: 250,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "recipient_cnpj",
                table: "supplier_invoices",
                type: "character varying(14)",
                maxLength: 14,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "recipient_name",
                table: "supplier_invoices",
                type: "character varying(250)",
                maxLength: 250,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "operation_nature",
                table: "supplier_invoices",
                type: "character varying(250)",
                maxLength: 250,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "purpose",
                table: "supplier_invoices",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "status",
                table: "supplier_invoices",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "schema_validation_status",
                table: "supplier_invoices",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "signature_status",
                table: "supplier_invoices",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "authorization_status",
                table: "supplier_invoices",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "authorization_code",
                table: "supplier_invoices",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "authorization_protocol",
                table: "supplier_invoices",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "authorization_date",
                table: "supplier_invoices",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "total_products",
                table: "supplier_invoices",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "freight_amount",
                table: "supplier_invoices",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "insurance_amount",
                table: "supplier_invoices",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "discount_amount",
                table: "supplier_invoices",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "other_expenses_amount",
                table: "supplier_invoices",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "total_taxes",
                table: "supplier_invoices",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "invoice_total",
                table: "supplier_invoices",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "xml_hash",
                table: "supplier_invoices",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "original_xml_file_id",
                table: "supplier_invoices",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "imported_at",
                table: "supplier_invoices",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()");

            migrationBuilder.AddColumn<Guid>(
                name: "imported_by",
                table: "supplier_invoices",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<int>(
                name: "version",
                table: "supplier_invoices",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            // Add Foreign Keys for new SupplierInvoice columns
            migrationBuilder.AddForeignKey(
                name: "FK_supplier_invoices_supplier_candidates_supplier_candidate_id",
                table: "supplier_invoices",
                column: "supplier_candidate_id",
                principalTable: "supplier_candidates",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_supplier_invoices_supplier_invoice_xml_files_original_xml_~",
                table: "supplier_invoices",
                column: "original_xml_file_id",
                principalTable: "supplier_invoice_xml_files",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            // Add relationship on xml files back to supplier invoices
            migrationBuilder.AddForeignKey(
                name: "FK_supplier_invoice_xml_files_supplier_invoices_supplier_invo~",
                table: "supplier_invoice_xml_files",
                column: "supplier_invoice_id",
                principalTable: "supplier_invoices",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            // Add SupplierInvoiceId to Import Jobs FK
            migrationBuilder.AddForeignKey(
                name: "FK_supplier_invoice_import_jobs_supplier_invoices_supplier_in~",
                table: "supplier_invoice_import_jobs",
                column: "supplier_invoice_id",
                principalTable: "supplier_invoices",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            // Drop old index on supplier_invoices
            migrationBuilder.DropIndex(
                name: "ux_supplier_invoices_tenant_branch_access_key",
                table: "supplier_invoices");

            // Add new Unique Indexes on supplier_invoices
            migrationBuilder.CreateIndex(
                name: "ux_supplier_invoices_tenant_access_key",
                table: "supplier_invoices",
                columns: new[] { "tenant_id", "access_key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_supplier_invoices_tenant_xml_hash",
                table: "supplier_invoices",
                columns: new[] { "tenant_id", "xml_hash" },
                unique: true);

            migrationBuilder.CreateCheckConstraint(
                name: "CK_SupplierInvoice_SupplierOrCandidate",
                table: "supplier_invoices",
                sql: "supplier_id IS NOT NULL OR supplier_candidate_id IS NOT NULL");

            // Create supplier_invoice_items table
            migrationBuilder.CreateTable(
                name: "supplier_invoice_items",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    supplier_invoice_id = table.Column<Guid>(type: "uuid", nullable: false),
                    item_number = table.Column<int>(type: "integer", nullable: false),
                    supplier_product_code = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    description = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    ncm = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    cest = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: true),
                    cfop = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: false),
                    origin = table.Column<int>(type: "integer", nullable: false),
                    commercial_unit = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    commercial_quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    commercial_unit_value = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    taxable_unit = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    taxable_quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    taxable_unit_value = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    gtin = table.Column<string>(type: "character varying(14)", maxLength: 14, nullable: true),
                    taxable_gtin = table.Column<string>(type: "character varying(14)", maxLength: 14, nullable: true),
                    product_total = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    discount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    freight = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    insurance = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    other_expenses = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: true),
                    product_variant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    purchase_order_item_id = table.Column<Guid>(type: "uuid", nullable: true),
                    mapping_status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    conversion_factor_snapshot = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    stock_unit = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    calculated_stock_quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    mapping_source_snapshot = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    mapping_confidence_snapshot = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    mapping_approved_by_snapshot = table.Column<Guid>(type: "uuid", nullable: true),
                    mapping_approved_at_snapshot = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_supplier_invoice_items", x => x.id);
                    table.ForeignKey(
                        name: "FK_supplier_invoice_items_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_supplier_invoice_items_product_variants_product_variant_id",
                        column: x => x.product_variant_id,
                        principalTable: "product_variants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_supplier_invoice_items_purchase_order_items_purchase_order~",
                        column: x => x.purchase_order_item_id,
                        principalTable: "purchase_order_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_supplier_invoice_items_supplier_invoices_supplier_invoice_~",
                        column: x => x.supplier_invoice_id,
                        principalTable: "supplier_invoices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Create supplier_invoice_item_taxes table
            migrationBuilder.CreateTable(
                name: "supplier_invoice_item_taxes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    supplier_invoice_item_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tax_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    cst = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    csosn = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    tax_origin = table.Column<int>(type: "integer", nullable: false),
                    base_amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    rate = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    tax_amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    st_base_amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    st_rate = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    st_amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    additional_data_json = table.Column<string>(type: "text", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_supplier_invoice_item_taxes", x => x.id);
                    table.ForeignKey(
                        name: "FK_supplier_invoice_item_taxes_supplier_invoice_items_supplie~",
                        column: x => x.supplier_invoice_item_id,
                        principalTable: "supplier_invoice_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Create supplier_invoice_product_mappings table
            migrationBuilder.CreateTable(
                name: "supplier_invoice_product_mappings",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    supplier_id = table.Column<Guid>(type: "uuid", nullable: false),
                    supplier_product_code = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    commercial_unit = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_variant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    conversion_factor = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    mapping_source = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    confidence = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    approved_by = table.Column<Guid>(type: "uuid", nullable: true),
                    approved_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    valid_from = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    invalidated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    invalidated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    invalidation_reason = table.Column<string>(type: "text", nullable: true),
                    version = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_supplier_invoice_product_mappings", x => x.id);
                    table.ForeignKey(
                        name: "FK_supplier_invoice_product_mappings_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_supplier_invoice_product_mappings_product_variants_produc~",
                        column: x => x.product_variant_id,
                        principalTable: "product_variants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_supplier_invoice_product_mappings_suppliers_supplier_id",
                        column: x => x.supplier_id,
                        principalTable: "suppliers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            // Create supplier_invoice_divergences table
            migrationBuilder.CreateTable(
                name: "supplier_invoice_divergences",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    supplier_invoice_id = table.Column<Guid>(type: "uuid", nullable: false),
                    supplier_invoice_item_id = table.Column<Guid>(type: "uuid", nullable: true),
                    purchase_order_id = table.Column<Guid>(type: "uuid", nullable: true),
                    purchase_order_item_id = table.Column<Guid>(type: "uuid", nullable: true),
                    divergence_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    severity = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    expected_value = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    actual_value = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    difference_value = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    detected_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    resolved_by = table.Column<Guid>(type: "uuid", nullable: true),
                    resolved_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    resolution_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    resolution_reason = table.Column<string>(type: "text", nullable: true),
                    was_override = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    invoice_version = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    invalidated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    invalidated_reason = table.Column<string>(type: "text", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_supplier_invoice_divergences", x => x.id);
                    table.ForeignKey(
                        name: "FK_supplier_invoice_divergences_purchase_order_items_purchas~",
                        column: x => x.purchase_order_item_id,
                        principalTable: "purchase_order_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_supplier_invoice_divergences_purchase_orders_purchase_ord~",
                        column: x => x.purchase_order_id,
                        principalTable: "purchase_orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_supplier_invoice_divergences_supplier_invoice_items_suppl~",
                        column: x => x.supplier_invoice_item_id,
                        principalTable: "supplier_invoice_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_supplier_invoice_divergences_supplier_invoices_supplier_i~",
                        column: x => x.supplier_invoice_id,
                        principalTable: "supplier_invoices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Create supplier_invoice_events table
            migrationBuilder.CreateTable(
                name: "supplier_invoice_events",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    supplier_invoice_id = table.Column<Guid>(type: "uuid", nullable: false),
                    access_key = table.Column<string>(type: "character varying(44)", maxLength: 44, nullable: false),
                    event_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    event_sequence = table.Column<int>(type: "integer", nullable: false),
                    event_code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    event_status_code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    event_description = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    protocol = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    event_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    registered_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xml_file_id = table.Column<Guid>(type: "uuid", nullable: false),
                    xml_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_supplier_invoice_events", x => x.id);
                    table.ForeignKey(
                        name: "FK_supplier_invoice_events_supplier_invoice_xml_files_xml_fi~",
                        column: x => x.xml_file_id,
                        principalTable: "supplier_invoice_xml_files",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_supplier_invoice_events_supplier_invoices_supplier_invoic~",
                        column: x => x.supplier_invoice_id,
                        principalTable: "supplier_invoices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Create supplier_invoice_status_histories table
            migrationBuilder.CreateTable(
                name: "supplier_invoice_status_histories",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    supplier_invoice_id = table.Column<Guid>(type: "uuid", nullable: false),
                    previous_status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    next_status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    changed_by = table.Column<Guid>(type: "uuid", nullable: false),
                    changed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_supplier_invoice_status_histories", x => x.id);
                    table.ForeignKey(
                        name: "FK_supplier_invoice_status_histories_supplier_invoices_supplier_invoice_id",
                        column: x => x.supplier_invoice_id,
                        principalTable: "supplier_invoices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Update purchase_receipts (Stage 2) table to support SupplierInvoiceId
            migrationBuilder.AddColumn<Guid>(
                name: "supplier_invoice_id",
                table: "purchase_receipts",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_purchase_receipts_supplier_invoices_supplier_invoice_id",
                table: "purchase_receipts",
                column: "supplier_invoice_id",
                principalTable: "supplier_invoices",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            // Add index and check constraint to purchase_receipts
            migrationBuilder.CreateCheckConstraint(
                name: "ck_purchase_receipt_supplier_invoice",
                table: "purchase_receipts",
                sql: "(source_type = 'SUPPLIER_INVOICE' AND supplier_invoice_id IS NOT NULL) OR (source_type <> 'SUPPLIER_INVOICE')");

            migrationBuilder.CreateIndex(
                name: "ux_purchase_receipts_supplier_invoice",
                table: "purchase_receipts",
                column: "supplier_invoice_id",
                unique: true,
                filter: "source_type = 'SUPPLIER_INVOICE'");

            // Indexes for FK resolution
            migrationBuilder.CreateIndex(
                name: "ix_supplier_candidates_tenant_cnpj",
                table: "supplier_candidates",
                columns: new[] { "tenant_id", "cnpj" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_supplier_invoice_import_jobs_tenant_idempotency",
                table: "supplier_invoice_import_jobs",
                columns: new[] { "tenant_id", "idempotency_key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_supplier_invoice_xml_files_tenant_hash",
                table: "supplier_invoice_xml_files",
                columns: new[] { "tenant_id", "hash", "is_original" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_supplier_invoice_xml_files_tenant_key",
                table: "supplier_invoice_xml_files",
                columns: new[] { "tenant_id", "storage_key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_supplier_invoice_product_mappings_tenant_mapping",
                table: "supplier_invoice_product_mappings",
                columns: new[] { "tenant_id", "supplier_id", "supplier_product_code", "commercial_unit" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_supplier_invoice_events_tenant_key_seq",
                table: "supplier_invoice_events",
                columns: new[] { "tenant_id", "access_key", "event_type", "event_sequence" },
                unique: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_purchase_receipts_supplier_invoices_supplier_invoice_id",
                table: "purchase_receipts");

            migrationBuilder.DropCheckConstraint(
                name: "ck_purchase_receipt_supplier_invoice",
                table: "purchase_receipts");

            migrationBuilder.DropIndex(
                name: "ux_purchase_receipts_supplier_invoice",
                table: "purchase_receipts");

            migrationBuilder.DropColumn(
                name: "supplier_invoice_id",
                table: "purchase_receipts");

            migrationBuilder.DropTable(name: "supplier_invoice_events");
            migrationBuilder.DropTable(name: "supplier_invoice_divergences");
            migrationBuilder.DropTable(name: "supplier_invoice_product_mappings");
            migrationBuilder.DropTable(name: "supplier_invoice_item_taxes");
            migrationBuilder.DropTable(name: "supplier_invoice_items");

            migrationBuilder.DropForeignKey(
                name: "FK_supplier_invoices_supplier_candidates_supplier_candidate_id",
                table: "supplier_invoices");

            migrationBuilder.DropForeignKey(
                name: "FK_supplier_invoices_supplier_invoice_xml_files_original_xml_~",
                table: "supplier_invoices");

            migrationBuilder.DropIndex(
                name: "ux_supplier_invoices_tenant_access_key",
                table: "supplier_invoices");

            migrationBuilder.DropIndex(
                name: "ux_supplier_invoices_tenant_xml_hash",
                table: "supplier_invoices");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SupplierInvoice_SupplierOrCandidate",
                table: "supplier_invoices");

            migrationBuilder.DropColumn(name: "supplier_candidate_id", table: "supplier_invoices");
            migrationBuilder.DropColumn(name: "series", table: "supplier_invoices");
            migrationBuilder.DropColumn(name: "model", table: "supplier_invoices");
            migrationBuilder.DropColumn(name: "operation_date", table: "supplier_invoices");
            migrationBuilder.DropColumn(name: "issuer_cnpj", table: "supplier_invoices");
            migrationBuilder.DropColumn(name: "issuer_name", table: "supplier_invoices");
            migrationBuilder.DropColumn(name: "recipient_cnpj", table: "supplier_invoices");
            migrationBuilder.DropColumn(name: "recipient_name", table: "supplier_invoices");
            migrationBuilder.DropColumn(name: "operation_nature", table: "supplier_invoices");
            migrationBuilder.DropColumn(name: "purpose", table: "supplier_invoices");
            migrationBuilder.DropColumn(name: "status", table: "supplier_invoices");
            migrationBuilder.DropColumn(name: "schema_validation_status", table: "supplier_invoices");
            migrationBuilder.DropColumn(name: "signature_status", table: "supplier_invoices");
            migrationBuilder.DropColumn(name: "authorization_status", table: "supplier_invoices");
            migrationBuilder.DropColumn(name: "authorization_code", table: "supplier_invoices");
            migrationBuilder.DropColumn(name: "authorization_protocol", table: "supplier_invoices");
            migrationBuilder.DropColumn(name: "authorization_date", table: "supplier_invoices");
            migrationBuilder.DropColumn(name: "total_products", table: "supplier_invoices");
            migrationBuilder.DropColumn(name: "freight_amount", table: "supplier_invoices");
            migrationBuilder.DropColumn(name: "insurance_amount", table: "supplier_invoices");
            migrationBuilder.DropColumn(name: "discount_amount", table: "supplier_invoices");
            migrationBuilder.DropColumn(name: "other_expenses_amount", table: "supplier_invoices");
            migrationBuilder.DropColumn(name: "total_taxes", table: "supplier_invoices");
            migrationBuilder.DropColumn(name: "invoice_total", table: "supplier_invoices");
            migrationBuilder.DropColumn(name: "xml_hash", table: "supplier_invoices");
            migrationBuilder.DropColumn(name: "original_xml_file_id", table: "supplier_invoices");
            migrationBuilder.DropColumn(name: "imported_at", table: "supplier_invoices");
            migrationBuilder.DropColumn(name: "imported_by", table: "supplier_invoices");
            migrationBuilder.DropColumn(name: "version", table: "supplier_invoices");

            migrationBuilder.AlterColumn<Guid>(
                name: "supplier_id",
                table: "supplier_invoices",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "xml_content",
                table: "supplier_invoices",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "ux_supplier_invoices_tenant_branch_access_key",
                table: "supplier_invoices",
                columns: new[] { "tenant_id", "branch_id", "access_key" },
                unique: true);

            migrationBuilder.DropTable(name: "supplier_invoice_xml_files");
            migrationBuilder.DropTable(name: "supplier_invoice_import_jobs");
            migrationBuilder.DropTable(name: "supplier_candidates");
        }
    }
}
