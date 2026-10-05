using System;
using Microsoft.EntityFrameworkCore.Migrations;

using Microsoft.EntityFrameworkCore.Infrastructure;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    [DbContext(typeof(Persistence.AppDbContext))]
    [Migration("20260803100500_AddSupplierInvoiceImportJobLeaseFields")]
    public partial class AddSupplierInvoiceImportJobLeaseFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "locked_by",
                table: "supplier_invoice_import_jobs",
                type: "character varying(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "locked_at",
                table: "supplier_invoice_import_jobs",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "lease_expires_at",
                table: "supplier_invoice_import_jobs",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "last_heartbeat_at",
                table: "supplier_invoice_import_jobs",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "max_attempts",
                table: "supplier_invoice_import_jobs",
                type: "integer",
                nullable: false,
                defaultValue: 5);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "locked_by",
                table: "supplier_invoice_import_jobs");

            migrationBuilder.DropColumn(
                name: "locked_at",
                table: "supplier_invoice_import_jobs");

            migrationBuilder.DropColumn(
                name: "lease_expires_at",
                table: "supplier_invoice_import_jobs");

            migrationBuilder.DropColumn(
                name: "last_heartbeat_at",
                table: "supplier_invoice_import_jobs");

            migrationBuilder.DropColumn(
                name: "max_attempts",
                table: "supplier_invoice_import_jobs");
        }
    }
}
