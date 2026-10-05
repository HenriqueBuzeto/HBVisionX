using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Phase43_CostCompositionFinal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "invalidated_reason",
                table: "purchase_cost_allocations",
                newName: "invalidation_reason");

            migrationBuilder.AddColumn<decimal>(
                name: "bonus_quantity",
                table: "purchase_reconciliation_items",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "cost_composition_version",
                table: "purchase_cost_allocations",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "invalidated_by",
                table: "purchase_cost_allocations",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "status",
                table: "purchase_cost_allocations",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "superseded_by_version",
                table: "purchase_cost_allocations",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "bonus_quantity",
                table: "purchase_reconciliation_items");

            migrationBuilder.DropColumn(
                name: "cost_composition_version",
                table: "purchase_cost_allocations");

            migrationBuilder.DropColumn(
                name: "invalidated_by",
                table: "purchase_cost_allocations");

            migrationBuilder.DropColumn(
                name: "status",
                table: "purchase_cost_allocations");

            migrationBuilder.DropColumn(
                name: "superseded_by_version",
                table: "purchase_cost_allocations");

            migrationBuilder.RenameColumn(
                name: "invalidation_reason",
                table: "purchase_cost_allocations",
                newName: "invalidated_reason");
        }
    }
}
