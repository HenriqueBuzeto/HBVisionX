using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSaleIdAndFinancialExtensions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "installment_number",
                table: "financial_receivables",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "origin_id",
                table: "financial_receivables",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "origin_type",
                table: "financial_receivables",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "paid_amount",
                table: "financial_receivables",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "payment_method",
                table: "financial_receivables",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "remaining_amount",
                table: "financial_receivables",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<Guid>(
                name: "sale_id",
                table: "financial_receivables",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "total_installments",
                table: "financial_receivables",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_financial_receivables_sale_id",
                table: "financial_receivables",
                column: "sale_id");

            migrationBuilder.CreateIndex(
                name: "ix_financial_receivables_tenant_origin_id",
                table: "financial_receivables",
                columns: new[] { "tenant_id", "origin_type", "origin_id" });

            migrationBuilder.CreateIndex(
                name: "ix_financial_receivables_tenant_sale_id",
                table: "financial_receivables",
                columns: new[] { "tenant_id", "sale_id" });

            migrationBuilder.AddForeignKey(
                name: "FK_financial_receivables_sales_sale_id",
                table: "financial_receivables",
                column: "sale_id",
                principalTable: "sales",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_financial_receivables_sales_sale_id",
                table: "financial_receivables");

            migrationBuilder.DropIndex(
                name: "IX_financial_receivables_sale_id",
                table: "financial_receivables");

            migrationBuilder.DropIndex(
                name: "ix_financial_receivables_tenant_origin_id",
                table: "financial_receivables");

            migrationBuilder.DropIndex(
                name: "ix_financial_receivables_tenant_sale_id",
                table: "financial_receivables");

            migrationBuilder.DropColumn(
                name: "installment_number",
                table: "financial_receivables");

            migrationBuilder.DropColumn(
                name: "origin_id",
                table: "financial_receivables");

            migrationBuilder.DropColumn(
                name: "origin_type",
                table: "financial_receivables");

            migrationBuilder.DropColumn(
                name: "paid_amount",
                table: "financial_receivables");

            migrationBuilder.DropColumn(
                name: "payment_method",
                table: "financial_receivables");

            migrationBuilder.DropColumn(
                name: "remaining_amount",
                table: "financial_receivables");

            migrationBuilder.DropColumn(
                name: "sale_id",
                table: "financial_receivables");

            migrationBuilder.DropColumn(
                name: "total_installments",
                table: "financial_receivables");
        }
    }
}
