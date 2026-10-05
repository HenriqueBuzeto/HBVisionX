using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSellerProfileToOS : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "seller_profile_id",
                table: "optical_service_orders",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateIndex(
                name: "IX_optical_service_orders_seller_profile_id",
                table: "optical_service_orders",
                column: "seller_profile_id");

            migrationBuilder.AddForeignKey(
                name: "FK_optical_service_orders_seller_profiles_seller_profile_id",
                table: "optical_service_orders",
                column: "seller_profile_id",
                principalTable: "seller_profiles",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_optical_service_orders_seller_profiles_seller_profile_id",
                table: "optical_service_orders");

            migrationBuilder.DropIndex(
                name: "IX_optical_service_orders_seller_profile_id",
                table: "optical_service_orders");

            migrationBuilder.DropColumn(
                name: "seller_profile_id",
                table: "optical_service_orders");
        }
    }
}
