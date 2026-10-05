using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddFiscalBasePhase1 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
DROP TABLE IF EXISTS fiscal_jobs CASCADE;
DROP TABLE IF EXISTS fiscal_files CASCADE;
DROP TABLE IF EXISTS fiscal_events CASCADE;
DROP TABLE IF EXISTS fiscal_document_items CASCADE;
DROP TABLE IF EXISTS fiscal_series CASCADE;
DROP TABLE IF EXISTS fiscal_documents CASCADE;
DROP TABLE IF EXISTS fiscal_company_settings CASCADE;
DROP TABLE IF EXISTS digital_certificates CASCADE;
");

            migrationBuilder.CreateTable(
                name: "digital_certificates",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false, defaultValue: "A1"),
                    file_storage_key = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    password_encrypted = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: true),
                    valid_from = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    valid_until = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    thumbprint = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false, defaultValue: "active"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_digital_certificates", x => x.id);
                    table.ForeignKey(
                        name: "FK_digital_certificates_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "fiscal_company_settings",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    cnpj = table.Column<string>(type: "character varying(14)", maxLength: 14, nullable: false),
                    razao_social = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    nome_fantasia = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: true),
                    ie = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    im = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    crt = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    regime_tributario = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    uf = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                    cidade_codigo_ibge = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    ambiente_sefaz = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false, defaultValue: "homologation"),
                    emite_nfe = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    emite_nfce = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fiscal_company_settings", x => x.id);
                    table.ForeignKey(
                        name: "FK_fiscal_company_settings_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "fiscal_documents",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sale_id = table.Column<Guid>(type: "uuid", nullable: true),
                    purchase_invoice_id = table.Column<Guid>(type: "uuid", nullable: true),
                    model = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false, defaultValue: "65"),
                    operation_type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false, defaultValue: "sale"),
                    environment = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false, defaultValue: "homologation"),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false, defaultValue: "draft"),
                    access_key = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    number = table.Column<int>(type: "integer", nullable: true),
                    series = table.Column<int>(type: "integer", nullable: true),
                    protocol = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    receipt_number = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    sefaz_status_code = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    sefaz_message = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: true),
                    issued_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    authorized_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    cancelled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fiscal_documents", x => x.id);
                    table.ForeignKey(
                        name: "FK_fiscal_documents_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "fiscal_series",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    model = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false, defaultValue: "65"),
                    series = table.Column<int>(type: "integer", nullable: false),
                    next_number = table.Column<int>(type: "integer", nullable: false),
                    environment = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false, defaultValue: "homologation"),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false, defaultValue: "active"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fiscal_series", x => x.id);
                    table.ForeignKey(
                        name: "FK_fiscal_series_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "fiscal_document_items",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    fiscal_document_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    description = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: false),
                    ncm = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    cest = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    cfop = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    unit = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    unit_price = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    total_price = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    discount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fiscal_document_items", x => x.id);
                    table.ForeignKey(
                        name: "FK_fiscal_document_items_fiscal_documents_fiscal_document_id",
                        column: x => x.fiscal_document_id,
                        principalTable: "fiscal_documents",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_fiscal_document_items_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "fiscal_events",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    fiscal_document_id = table.Column<Guid>(type: "uuid", nullable: false),
                    event_type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false, defaultValue: "pending"),
                    protocol = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    sefaz_status_code = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    sefaz_message = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: true),
                    xml_storage_key = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fiscal_events", x => x.id);
                    table.ForeignKey(
                        name: "FK_fiscal_events_fiscal_documents_fiscal_document_id",
                        column: x => x.fiscal_document_id,
                        principalTable: "fiscal_documents",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "fiscal_files",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    fiscal_document_id = table.Column<Guid>(type: "uuid", nullable: false),
                    file_type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    storage_key = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    hash_sha256 = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    size_bytes = table.Column<long>(type: "bigint", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fiscal_files", x => x.id);
                    table.ForeignKey(
                        name: "FK_fiscal_files_fiscal_documents_fiscal_document_id",
                        column: x => x.fiscal_document_id,
                        principalTable: "fiscal_documents",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "fiscal_jobs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    fiscal_document_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false, defaultValue: "pending"),
                    attempts = table.Column<int>(type: "integer", nullable: false),
                    max_attempts = table.Column<int>(type: "integer", nullable: false),
                    next_attempt_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    error_message = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    locked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    locked_by = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fiscal_jobs", x => x.id);
                    table.ForeignKey(
                        name: "FK_fiscal_jobs_fiscal_documents_fiscal_document_id",
                        column: x => x.fiscal_document_id,
                        principalTable: "fiscal_documents",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_digital_certificates_branch_id",
                table: "digital_certificates",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "ix_digital_certificates_tenant_branch_status",
                table: "digital_certificates",
                columns: new[] { "tenant_id", "branch_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_digital_certificates_tenant_id",
                table: "digital_certificates",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "IX_fiscal_company_settings_branch_id",
                table: "fiscal_company_settings",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "ix_fiscal_company_settings_tenant_branch_created_at_desc",
                table: "fiscal_company_settings",
                columns: new[] { "tenant_id", "branch_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_fiscal_company_settings_tenant_id",
                table: "fiscal_company_settings",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ux_fiscal_company_settings_tenant_branch",
                table: "fiscal_company_settings",
                columns: new[] { "tenant_id", "branch_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_fiscal_document_items_fiscal_document_id",
                table: "fiscal_document_items",
                column: "fiscal_document_id");

            migrationBuilder.CreateIndex(
                name: "IX_fiscal_document_items_product_id",
                table: "fiscal_document_items",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "ix_fiscal_document_items_tenant_branch_document_id",
                table: "fiscal_document_items",
                columns: new[] { "tenant_id", "branch_id", "fiscal_document_id" });

            migrationBuilder.CreateIndex(
                name: "ix_fiscal_document_items_tenant_product_id",
                table: "fiscal_document_items",
                columns: new[] { "tenant_id", "product_id" });

            migrationBuilder.CreateIndex(
                name: "IX_fiscal_documents_branch_id",
                table: "fiscal_documents",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "ix_fiscal_documents_tenant_branch_model_series_number",
                table: "fiscal_documents",
                columns: new[] { "tenant_id", "branch_id", "model", "series", "number" });

            migrationBuilder.CreateIndex(
                name: "ix_fiscal_documents_tenant_branch_status",
                table: "fiscal_documents",
                columns: new[] { "tenant_id", "branch_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_fiscal_documents_tenant_id",
                table: "fiscal_documents",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ux_fiscal_documents_tenant_access_key",
                table: "fiscal_documents",
                columns: new[] { "tenant_id", "access_key" },
                unique: true,
                filter: "\"access_key\" IS NOT NULL AND \"deleted_at\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_fiscal_events_fiscal_document_id",
                table: "fiscal_events",
                column: "fiscal_document_id");

            migrationBuilder.CreateIndex(
                name: "ix_fiscal_events_tenant_branch_document_id",
                table: "fiscal_events",
                columns: new[] { "tenant_id", "branch_id", "fiscal_document_id" });

            migrationBuilder.CreateIndex(
                name: "ix_fiscal_events_tenant_branch_type_status",
                table: "fiscal_events",
                columns: new[] { "tenant_id", "branch_id", "event_type", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_fiscal_files_fiscal_document_id",
                table: "fiscal_files",
                column: "fiscal_document_id");

            migrationBuilder.CreateIndex(
                name: "ix_fiscal_files_tenant_branch_document_id",
                table: "fiscal_files",
                columns: new[] { "tenant_id", "branch_id", "fiscal_document_id" });

            migrationBuilder.CreateIndex(
                name: "ix_fiscal_files_tenant_storage_key",
                table: "fiscal_files",
                columns: new[] { "tenant_id", "storage_key" });

            migrationBuilder.CreateIndex(
                name: "IX_fiscal_jobs_fiscal_document_id",
                table: "fiscal_jobs",
                column: "fiscal_document_id");

            migrationBuilder.CreateIndex(
                name: "ix_fiscal_jobs_tenant_branch_status_next_attempt",
                table: "fiscal_jobs",
                columns: new[] { "tenant_id", "branch_id", "status", "next_attempt_at" });

            migrationBuilder.CreateIndex(
                name: "ix_fiscal_jobs_tenant_document_id",
                table: "fiscal_jobs",
                columns: new[] { "tenant_id", "fiscal_document_id" });

            migrationBuilder.CreateIndex(
                name: "IX_fiscal_series_branch_id",
                table: "fiscal_series",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "ix_fiscal_series_tenant_branch_status",
                table: "fiscal_series",
                columns: new[] { "tenant_id", "branch_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ux_fiscal_series_tenant_branch_model_series_env",
                table: "fiscal_series",
                columns: new[] { "tenant_id", "branch_id", "model", "series", "environment" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "digital_certificates");

            migrationBuilder.DropTable(
                name: "fiscal_company_settings");

            migrationBuilder.DropTable(
                name: "fiscal_document_items");

            migrationBuilder.DropTable(
                name: "fiscal_events");

            migrationBuilder.DropTable(
                name: "fiscal_files");

            migrationBuilder.DropTable(
                name: "fiscal_jobs");

            migrationBuilder.DropTable(
                name: "fiscal_series");

            migrationBuilder.DropTable(
                name: "fiscal_documents");
        }
    }
}
