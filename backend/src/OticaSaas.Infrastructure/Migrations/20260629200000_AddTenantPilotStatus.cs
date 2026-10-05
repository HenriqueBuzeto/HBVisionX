using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    public partial class AddTenantPilotStatus : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "pilot_tenant_status",
                table: "tenants",
                type: "text",
                nullable: false,
                defaultValue: "PendingConfiguration");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "pilot_tenant_status",
                table: "tenants");
        }
    }
}
