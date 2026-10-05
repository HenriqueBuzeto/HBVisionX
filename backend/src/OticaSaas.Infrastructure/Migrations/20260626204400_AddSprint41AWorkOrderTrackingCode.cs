using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSprint41AWorkOrderTrackingCode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "tracking_code",
                table: "optical_work_orders",
                type: "text",
                nullable: true);

            // Popula os códigos de rastreamento para as OSs antigas/existentes
            migrationBuilder.Sql("UPDATE optical_work_orders SET tracking_code = 'OR-2026-' || UPPER(SUBSTRING(MD5(GEN_RANDOM_UUID()::TEXT), 1, 8)) WHERE tracking_code IS NULL;");

            // Altera para NOT NULL após a população dos dados
            migrationBuilder.AlterColumn<string>(
                name: "tracking_code",
                table: "optical_work_orders",
                type: "text",
                nullable: false,
                oldNullable: true);

            // Cria o índice único global
            migrationBuilder.CreateIndex(
                name: "IX_optical_work_orders_tracking_code",
                table: "optical_work_orders",
                column: "tracking_code",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_optical_work_orders_tracking_code",
                table: "optical_work_orders");

            migrationBuilder.DropColumn(
                name: "tracking_code",
                table: "optical_work_orders");
        }
    }
}
