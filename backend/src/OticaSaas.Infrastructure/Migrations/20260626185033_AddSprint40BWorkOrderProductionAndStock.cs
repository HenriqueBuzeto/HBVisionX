using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSprint40BWorkOrderProductionAndStock : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "assembled_at",
                table: "optical_work_orders",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "assembled_product_id",
                table: "optical_work_orders",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_optical_work_orders_assembled_product_id",
                table: "optical_work_orders",
                column: "assembled_product_id");

            migrationBuilder.AddForeignKey(
                name: "FK_optical_work_orders_products_assembled_product_id",
                table: "optical_work_orders",
                column: "assembled_product_id",
                principalTable: "products",
                principalColumn: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_optical_work_orders_products_assembled_product_id",
                table: "optical_work_orders");

            migrationBuilder.DropIndex(
                name: "IX_optical_work_orders_assembled_product_id",
                table: "optical_work_orders");

            migrationBuilder.DropColumn(
                name: "assembled_at",
                table: "optical_work_orders");

            migrationBuilder.DropColumn(
                name: "assembled_product_id",
                table: "optical_work_orders");
        }
    }
}
