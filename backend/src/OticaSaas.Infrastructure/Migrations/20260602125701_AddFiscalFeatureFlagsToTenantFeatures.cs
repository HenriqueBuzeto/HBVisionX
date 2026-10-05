using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    public partial class AddFiscalFeatureFlagsToTenantFeatures : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "fiscal_enabled",
                table: "tenant_features",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "fiscal_provider",
                table: "tenant_features",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "fiscal_mode",
                table: "tenant_features",
                type: "text",
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "fiscal_enabled",
                table: "tenant_features");

            migrationBuilder.DropColumn(
                name: "fiscal_provider",
                table: "tenant_features");

            migrationBuilder.DropColumn(
                name: "fiscal_mode",
                table: "tenant_features");
        }
    }
}
