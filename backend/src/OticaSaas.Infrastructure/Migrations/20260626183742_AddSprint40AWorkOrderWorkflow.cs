using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSprint40AWorkOrderWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TABLE IF EXISTS optical_work_order_timelines CASCADE;");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "actual_delivery_date",
                table: "optical_work_orders",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "expected_delivery_date",
                table: "optical_work_orders",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "laboratory_id",
                table: "optical_work_orders",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "promised_date",
                table: "optical_work_orders",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "received_from_lab_at",
                table: "optical_work_orders",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "sent_to_lab_at",
                table: "optical_work_orders",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "branch_id",
                table: "laboratories",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "optical_work_order_timelines",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    optical_work_order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    event_type = table.Column<string>(type: "text", nullable: false),
                    previous_status = table.Column<string>(type: "text", nullable: true),
                    new_status = table.Column<string>(type: "text", nullable: true),
                    description = table.Column<string>(type: "text", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    metadata_json = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_optical_work_order_timelines", x => x.id);
                    table.ForeignKey(
                        name: "FK_optical_work_order_timelines_optical_work_orders_optical_wo~",
                        column: x => x.optical_work_order_id,
                        principalTable: "optical_work_orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_optical_work_orders_laboratory_id",
                table: "optical_work_orders",
                column: "laboratory_id");

            migrationBuilder.CreateIndex(
                name: "ix_laboratories_branch_id",
                table: "laboratories",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "IX_optical_work_order_timelines_branch_id",
                table: "optical_work_order_timelines",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "IX_optical_work_order_timelines_optical_work_order_id",
                table: "optical_work_order_timelines",
                column: "optical_work_order_id");

            migrationBuilder.CreateIndex(
                name: "IX_optical_work_order_timelines_tenant_id",
                table: "optical_work_order_timelines",
                column: "tenant_id");

            migrationBuilder.AddForeignKey(
                name: "FK_optical_work_orders_laboratories_laboratory_id",
                table: "optical_work_orders",
                column: "laboratory_id",
                principalTable: "laboratories",
                principalColumn: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_optical_work_orders_laboratories_laboratory_id",
                table: "optical_work_orders");

            migrationBuilder.DropTable(
                name: "optical_work_order_timelines");

            migrationBuilder.DropIndex(
                name: "IX_optical_work_orders_laboratory_id",
                table: "optical_work_orders");

            migrationBuilder.DropIndex(
                name: "ix_laboratories_branch_id",
                table: "laboratories");

            migrationBuilder.DropColumn(
                name: "actual_delivery_date",
                table: "optical_work_orders");

            migrationBuilder.DropColumn(
                name: "expected_delivery_date",
                table: "optical_work_orders");

            migrationBuilder.DropColumn(
                name: "laboratory_id",
                table: "optical_work_orders");

            migrationBuilder.DropColumn(
                name: "promised_date",
                table: "optical_work_orders");

            migrationBuilder.DropColumn(
                name: "received_from_lab_at",
                table: "optical_work_orders");

            migrationBuilder.DropColumn(
                name: "sent_to_lab_at",
                table: "optical_work_orders");

            migrationBuilder.DropColumn(
                name: "branch_id",
                table: "laboratories");
        }
    }
}
