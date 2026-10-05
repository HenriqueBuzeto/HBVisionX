using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Phase43_CostComposition : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "percentage",
                table: "purchase_cost_allocations");

            migrationBuilder.RenameColumn(
                name: "total_other_expenses",
                table: "purchase_reconciliations",
                newName: "recognized_other_expenses_amount");

            migrationBuilder.RenameColumn(
                name: "total_insurance",
                table: "purchase_reconciliations",
                newName: "recognized_insurance_amount");

            migrationBuilder.RenameColumn(
                name: "total_freight",
                table: "purchase_reconciliations",
                newName: "recognized_freight_amount");

            migrationBuilder.RenameColumn(
                name: "total_discounts",
                table: "purchase_reconciliations",
                newName: "recognized_discount_amount");

            migrationBuilder.RenameColumn(
                name: "item_discount",
                table: "purchase_reconciliation_items",
                newName: "unit_weight_snapshot");

            migrationBuilder.RenameColumn(
                name: "item_additional_costs",
                table: "purchase_reconciliation_items",
                newName: "total_weight_snapshot");

            migrationBuilder.RenameColumn(
                name: "is_manual",
                table: "purchase_cost_allocations",
                newName: "is_residual_adjustment");

            migrationBuilder.RenameColumn(
                name: "basis_value",
                table: "purchase_cost_allocations",
                newName: "fractional_remainder");

            migrationBuilder.RenameColumn(
                name: "allocation_basis",
                table: "purchase_cost_allocations",
                newName: "reason");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "cost_calculated_at",
                table: "purchase_reconciliations",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "cost_calculated_by",
                table: "purchase_reconciliations",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "cost_composition_hash",
                table: "purchase_reconciliations",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "cost_composition_status",
                table: "purchase_reconciliations",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "cost_composition_version",
                table: "purchase_reconciliations",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "invoice_discount_amount",
                table: "purchase_reconciliations",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "invoice_freight_amount",
                table: "purchase_reconciliations",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "invoice_insurance_amount",
                table: "purchase_reconciliations",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "invoice_other_expenses_amount",
                table: "purchase_reconciliations",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "recognized_bonus_amount",
                table: "purchase_reconciliations",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "allocated_bonus",
                table: "purchase_reconciliation_items",
                type: "numeric(18,6)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "allocated_freight",
                table: "purchase_reconciliation_items",
                type: "numeric(18,6)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "allocated_global_discount",
                table: "purchase_reconciliation_items",
                type: "numeric(18,6)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "allocated_insurance",
                table: "purchase_reconciliation_items",
                type: "numeric(18,6)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "allocated_other_expenses",
                table: "purchase_reconciliation_items",
                type: "numeric(18,6)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "base_item_amount",
                table: "purchase_reconciliation_items",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "cost_snapshot_version",
                table: "purchase_reconciliation_items",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "final_item_acquisition_cost",
                table: "purchase_reconciliation_items",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "weight_captured_at",
                table: "purchase_reconciliation_items",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "weight_source",
                table: "purchase_reconciliation_items",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "weight_unit_snapshot",
                table: "purchase_reconciliation_items",
                type: "text",
                nullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "allocated_amount",
                table: "purchase_cost_allocations",
                type: "numeric(18,6)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AddColumn<decimal>(
                name: "allocation_basis_value",
                table: "purchase_cost_allocations",
                type: "numeric(18,6)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "calculated_raw_amount",
                table: "purchase_cost_allocations",
                type: "numeric(18,6)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "invalidated_at",
                table: "purchase_cost_allocations",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "invalidated_reason",
                table: "purchase_cost_allocations",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "manual_amount",
                table: "purchase_cost_allocations",
                type: "numeric(18,2)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "cost_calculated_at",
                table: "purchase_reconciliations");

            migrationBuilder.DropColumn(
                name: "cost_calculated_by",
                table: "purchase_reconciliations");

            migrationBuilder.DropColumn(
                name: "cost_composition_hash",
                table: "purchase_reconciliations");

            migrationBuilder.DropColumn(
                name: "cost_composition_status",
                table: "purchase_reconciliations");

            migrationBuilder.DropColumn(
                name: "cost_composition_version",
                table: "purchase_reconciliations");

            migrationBuilder.DropColumn(
                name: "invoice_discount_amount",
                table: "purchase_reconciliations");

            migrationBuilder.DropColumn(
                name: "invoice_freight_amount",
                table: "purchase_reconciliations");

            migrationBuilder.DropColumn(
                name: "invoice_insurance_amount",
                table: "purchase_reconciliations");

            migrationBuilder.DropColumn(
                name: "invoice_other_expenses_amount",
                table: "purchase_reconciliations");

            migrationBuilder.DropColumn(
                name: "recognized_bonus_amount",
                table: "purchase_reconciliations");

            migrationBuilder.DropColumn(
                name: "allocated_bonus",
                table: "purchase_reconciliation_items");

            migrationBuilder.DropColumn(
                name: "allocated_freight",
                table: "purchase_reconciliation_items");

            migrationBuilder.DropColumn(
                name: "allocated_global_discount",
                table: "purchase_reconciliation_items");

            migrationBuilder.DropColumn(
                name: "allocated_insurance",
                table: "purchase_reconciliation_items");

            migrationBuilder.DropColumn(
                name: "allocated_other_expenses",
                table: "purchase_reconciliation_items");

            migrationBuilder.DropColumn(
                name: "base_item_amount",
                table: "purchase_reconciliation_items");

            migrationBuilder.DropColumn(
                name: "cost_snapshot_version",
                table: "purchase_reconciliation_items");

            migrationBuilder.DropColumn(
                name: "final_item_acquisition_cost",
                table: "purchase_reconciliation_items");

            migrationBuilder.DropColumn(
                name: "weight_captured_at",
                table: "purchase_reconciliation_items");

            migrationBuilder.DropColumn(
                name: "weight_source",
                table: "purchase_reconciliation_items");

            migrationBuilder.DropColumn(
                name: "weight_unit_snapshot",
                table: "purchase_reconciliation_items");

            migrationBuilder.DropColumn(
                name: "allocation_basis_value",
                table: "purchase_cost_allocations");

            migrationBuilder.DropColumn(
                name: "calculated_raw_amount",
                table: "purchase_cost_allocations");

            migrationBuilder.DropColumn(
                name: "invalidated_at",
                table: "purchase_cost_allocations");

            migrationBuilder.DropColumn(
                name: "invalidated_reason",
                table: "purchase_cost_allocations");

            migrationBuilder.DropColumn(
                name: "manual_amount",
                table: "purchase_cost_allocations");

            migrationBuilder.RenameColumn(
                name: "recognized_other_expenses_amount",
                table: "purchase_reconciliations",
                newName: "total_other_expenses");

            migrationBuilder.RenameColumn(
                name: "recognized_insurance_amount",
                table: "purchase_reconciliations",
                newName: "total_insurance");

            migrationBuilder.RenameColumn(
                name: "recognized_freight_amount",
                table: "purchase_reconciliations",
                newName: "total_freight");

            migrationBuilder.RenameColumn(
                name: "recognized_discount_amount",
                table: "purchase_reconciliations",
                newName: "total_discounts");

            migrationBuilder.RenameColumn(
                name: "unit_weight_snapshot",
                table: "purchase_reconciliation_items",
                newName: "item_discount");

            migrationBuilder.RenameColumn(
                name: "total_weight_snapshot",
                table: "purchase_reconciliation_items",
                newName: "item_additional_costs");

            migrationBuilder.RenameColumn(
                name: "reason",
                table: "purchase_cost_allocations",
                newName: "allocation_basis");

            migrationBuilder.RenameColumn(
                name: "is_residual_adjustment",
                table: "purchase_cost_allocations",
                newName: "is_manual");

            migrationBuilder.RenameColumn(
                name: "fractional_remainder",
                table: "purchase_cost_allocations",
                newName: "basis_value");

            migrationBuilder.AlterColumn<decimal>(
                name: "allocated_amount",
                table: "purchase_cost_allocations",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)");

            migrationBuilder.AddColumn<decimal>(
                name: "percentage",
                table: "purchase_cost_allocations",
                type: "numeric(9,6)",
                nullable: false,
                defaultValue: 0m);
        }
    }
}
