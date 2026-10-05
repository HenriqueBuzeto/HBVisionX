using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPurchaseReconciliationDivergenceQuantitativeFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<long>(
                name: "source_version",
                table: "purchase_reconciliation_divergences",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AddColumn<decimal>(
                name: "absolute_difference",
                table: "purchase_reconciliation_divergences",
                type: "numeric",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "actual_value",
                table: "purchase_reconciliation_divergences",
                type: "numeric",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "blocks_approval",
                table: "purchase_reconciliation_divergences",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<long>(
                name: "engine_version",
                table: "purchase_reconciliation_divergences",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<decimal>(
                name: "expected_value",
                table: "purchase_reconciliation_divergences",
                type: "numeric",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_active",
                table: "purchase_reconciliation_divergences",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "percentage_difference",
                table: "purchase_reconciliation_divergences",
                type: "numeric",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "absolute_difference",
                table: "purchase_reconciliation_divergences");

            migrationBuilder.DropColumn(
                name: "actual_value",
                table: "purchase_reconciliation_divergences");

            migrationBuilder.DropColumn(
                name: "blocks_approval",
                table: "purchase_reconciliation_divergences");

            migrationBuilder.DropColumn(
                name: "engine_version",
                table: "purchase_reconciliation_divergences");

            migrationBuilder.DropColumn(
                name: "expected_value",
                table: "purchase_reconciliation_divergences");

            migrationBuilder.DropColumn(
                name: "is_active",
                table: "purchase_reconciliation_divergences");

            migrationBuilder.DropColumn(
                name: "percentage_difference",
                table: "purchase_reconciliation_divergences");

            migrationBuilder.AlterColumn<int>(
                name: "source_version",
                table: "purchase_reconciliation_divergences",
                type: "integer",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint");
        }
    }
}
