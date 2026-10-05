using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSprint2SimulatedFiscalSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_fiscal_documents_tenant_branch_model_series_number",
                table: "fiscal_documents");

            migrationBuilder.DropIndex(
                name: "ix_fiscal_documents_tenant_branch_status",
                table: "fiscal_documents");

            migrationBuilder.DropIndex(
                name: "ux_fiscal_documents_tenant_access_key",
                table: "fiscal_documents");

            migrationBuilder.AddColumn<string>(
                name: "fiscal_status",
                table: "sales",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "authorized_by_id",
                table: "fiscal_documents",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "cancellation_reason",
                table: "fiscal_documents",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "correlation_id",
                table: "fiscal_documents",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "danfe_content",
                table: "fiscal_documents",
                type: "bytea",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "idempotency_key",
                table: "fiscal_documents",
                type: "character varying(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "last_error",
                table: "fiscal_documents",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "last_transmission_attempt_at",
                table: "fiscal_documents",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "max_retries",
                table: "fiscal_documents",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "next_retry_at",
                table: "fiscal_documents",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "provider_name",
                table: "fiscal_documents",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "terminal_id",
                table: "fiscal_documents",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "transmission_attempts",
                table: "fiscal_documents",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "xml_content",
                table: "fiscal_documents",
                type: "text",
                nullable: true);

            migrationBuilder.Sql("DROP TABLE IF EXISTS fiscal_transmission_logs CASCADE;");

            migrationBuilder.CreateTable(
                name: "fiscal_transmission_logs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    fiscal_document_id = table.Column<Guid>(type: "uuid", nullable: false),
                    attempt_number = table.Column<int>(type: "integer", nullable: false),
                    status_before = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    status_after = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    request_payload = table.Column<string>(type: "text", nullable: true),
                    response_payload = table.Column<string>(type: "text", nullable: true),
                    error_message = table.Column<string>(type: "text", nullable: true),
                    duration_ms = table.Column<int>(type: "integer", nullable: false),
                    provider_name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    correlation_id = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fiscal_transmission_logs", x => x.id);
                    table.ForeignKey(
                        name: "fk_fiscal_transmission_logs_fiscal_documents_doc_id",
                        column: x => x.fiscal_document_id,
                        principalTable: "fiscal_documents",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ux_fiscal_documents_tenant_branch_idempotency",
                table: "fiscal_documents",
                columns: new[] { "tenant_id", "branch_id", "idempotency_key" },
                unique: true,
                filter: "\"idempotency_key\" IS NOT NULL AND \"deleted_at\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "ux_fiscal_documents_tenant_branch_sale",
                table: "fiscal_documents",
                columns: new[] { "tenant_id", "branch_id", "sale_id" },
                unique: true,
                filter: "\"sale_id\" IS NOT NULL AND \"deleted_at\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_fiscal_transmission_logs_fiscal_document_id",
                table: "fiscal_transmission_logs",
                column: "fiscal_document_id");

            migrationBuilder.CreateIndex(
                name: "ix_fiscal_transmission_logs_tenant_branch_doc",
                table: "fiscal_transmission_logs",
                columns: new[] { "tenant_id", "branch_id", "fiscal_document_id" });

            migrationBuilder.CreateIndex(
                name: "ix_fiscal_transmission_logs_tenant_id",
                table: "fiscal_transmission_logs",
                column: "tenant_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "fiscal_transmission_logs");

            migrationBuilder.DropIndex(
                name: "ux_fiscal_documents_tenant_branch_idempotency",
                table: "fiscal_documents");

            migrationBuilder.DropIndex(
                name: "ux_fiscal_documents_tenant_branch_sale",
                table: "fiscal_documents");

            migrationBuilder.DropColumn(
                name: "fiscal_status",
                table: "sales");

            migrationBuilder.DropColumn(
                name: "authorized_by_id",
                table: "fiscal_documents");

            migrationBuilder.DropColumn(
                name: "cancellation_reason",
                table: "fiscal_documents");

            migrationBuilder.DropColumn(
                name: "correlation_id",
                table: "fiscal_documents");

            migrationBuilder.DropColumn(
                name: "danfe_content",
                table: "fiscal_documents");

            migrationBuilder.DropColumn(
                name: "idempotency_key",
                table: "fiscal_documents");

            migrationBuilder.DropColumn(
                name: "last_error",
                table: "fiscal_documents");

            migrationBuilder.DropColumn(
                name: "last_transmission_attempt_at",
                table: "fiscal_documents");

            migrationBuilder.DropColumn(
                name: "max_retries",
                table: "fiscal_documents");

            migrationBuilder.DropColumn(
                name: "next_retry_at",
                table: "fiscal_documents");

            migrationBuilder.DropColumn(
                name: "provider_name",
                table: "fiscal_documents");

            migrationBuilder.DropColumn(
                name: "terminal_id",
                table: "fiscal_documents");

            migrationBuilder.DropColumn(
                name: "transmission_attempts",
                table: "fiscal_documents");

            migrationBuilder.DropColumn(
                name: "xml_content",
                table: "fiscal_documents");

            migrationBuilder.CreateIndex(
                name: "ix_fiscal_documents_tenant_branch_model_series_number",
                table: "fiscal_documents",
                columns: new[] { "tenant_id", "branch_id", "model", "series", "number" });

            migrationBuilder.CreateIndex(
                name: "ix_fiscal_documents_tenant_branch_status",
                table: "fiscal_documents",
                columns: new[] { "tenant_id", "branch_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ux_fiscal_documents_tenant_access_key",
                table: "fiscal_documents",
                columns: new[] { "tenant_id", "access_key" },
                unique: true,
                filter: "\"access_key\" IS NOT NULL AND \"deleted_at\" IS NULL");
        }
    }
}
