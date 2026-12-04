using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCommercialDiscountGovernanceAndComplimentaryAccounting : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "settlement_classification",
                table: "subscription_invoices",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "standard_payment");

            migrationBuilder.AddColumn<Guid>(
                name: "commercial_discount_approved_by",
                table: "branch_subscriptions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "commercial_discount_expires_at",
                table: "branch_subscriptions",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "commercial_discount_reason",
                table: "branch_subscriptions",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "commercial_discount_remaining_cycles",
                table: "branch_subscriptions",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "commercial_discount_type",
                table: "branch_subscriptions",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "standard");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "settlement_classification",
                table: "subscription_invoices");

            migrationBuilder.DropColumn(
                name: "commercial_discount_approved_by",
                table: "branch_subscriptions");

            migrationBuilder.DropColumn(
                name: "commercial_discount_expires_at",
                table: "branch_subscriptions");

            migrationBuilder.DropColumn(
                name: "commercial_discount_reason",
                table: "branch_subscriptions");

            migrationBuilder.DropColumn(
                name: "commercial_discount_remaining_cycles",
                table: "branch_subscriptions");

            migrationBuilder.DropColumn(
                name: "commercial_discount_type",
                table: "branch_subscriptions");
        }
    }
}
