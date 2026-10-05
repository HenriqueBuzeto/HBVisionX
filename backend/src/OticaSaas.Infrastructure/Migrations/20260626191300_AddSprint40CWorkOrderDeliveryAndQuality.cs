using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSprint40CWorkOrderDeliveryAndQuality : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "quality_checked_at",
                table: "optical_work_orders",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "quality_checked_by",
                table: "optical_work_orders",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "quality_status",
                table: "optical_work_orders",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "quality_notes",
                table: "optical_work_orders",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "delivered_at",
                table: "optical_work_orders",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "delivered_by",
                table: "optical_work_orders",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "delivery_recipient_name",
                table: "optical_work_orders",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "delivery_document",
                table: "optical_work_orders",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "delivery_notes",
                table: "optical_work_orders",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "customer_signature_url",
                table: "optical_work_orders",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "allow_delivery_with_debt",
                table: "tenant_features",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "quality_checked_at",
                table: "optical_work_orders");

            migrationBuilder.DropColumn(
                name: "quality_checked_by",
                table: "optical_work_orders");

            migrationBuilder.DropColumn(
                name: "quality_status",
                table: "optical_work_orders");

            migrationBuilder.DropColumn(
                name: "quality_notes",
                table: "optical_work_orders");

            migrationBuilder.DropColumn(
                name: "delivered_at",
                table: "optical_work_orders");

            migrationBuilder.DropColumn(
                name: "delivered_by",
                table: "optical_work_orders");

            migrationBuilder.DropColumn(
                name: "delivery_recipient_name",
                table: "optical_work_orders");

            migrationBuilder.DropColumn(
                name: "delivery_document",
                table: "optical_work_orders");

            migrationBuilder.DropColumn(
                name: "delivery_notes",
                table: "optical_work_orders");

            migrationBuilder.DropColumn(
                name: "customer_signature_url",
                table: "optical_work_orders");

            migrationBuilder.DropColumn(
                name: "allow_delivery_with_debt",
                table: "tenant_features");
        }
    }
}
