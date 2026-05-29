using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddFiscalCompanySettingsCsc : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "csc_id",
                table: "fiscal_company_settings",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "csc_token",
                table: "fiscal_company_settings",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "csc_id",
                table: "fiscal_company_settings");

            migrationBuilder.DropColumn(
                name: "csc_token",
                table: "fiscal_company_settings");
        }
    }
}
