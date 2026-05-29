using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCrmRoiFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "use_nba_message",
                table: "crm_campaigns",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "conversion_sale_id",
                table: "crm_campaign_targets",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "conversion_source",
                table: "crm_campaign_targets",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "converted_at",
                table: "crm_campaign_targets",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "conversion_rate",
                table: "crm_campaign_executions",
                type: "numeric(5,4)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "converted_count",
                table: "crm_campaign_executions",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "total_revenue_generated",
                table: "crm_campaign_executions",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "use_nba_message",
                table: "crm_campaigns");

            migrationBuilder.DropColumn(
                name: "conversion_sale_id",
                table: "crm_campaign_targets");

            migrationBuilder.DropColumn(
                name: "conversion_source",
                table: "crm_campaign_targets");

            migrationBuilder.DropColumn(
                name: "converted_at",
                table: "crm_campaign_targets");

            migrationBuilder.DropColumn(
                name: "conversion_rate",
                table: "crm_campaign_executions");

            migrationBuilder.DropColumn(
                name: "converted_count",
                table: "crm_campaign_executions");

            migrationBuilder.DropColumn(
                name: "total_revenue_generated",
                table: "crm_campaign_executions");
        }
    }
}
