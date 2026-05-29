using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTenantCnpjRootAndSignupTrialPhase1 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "billing_email",
                table: "tenants",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "cnpj_root",
                table: "tenants",
                type: "character varying(8)",
                maxLength: 8,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "next_billing_at",
                table: "tenants",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "subscription_status",
                table: "tenants",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "trialing");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "trial_ends_at",
                table: "tenants",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "trial_started_at",
                table: "tenants",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "cnpj",
                table: "branches",
                type: "character varying(14)",
                maxLength: 14,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ux_tenants_cnpj_root",
                table: "tenants",
                column: "cnpj_root",
                unique: true,
                filter: "\"cnpj_root\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ux_branches_tenant_cnpj",
                table: "branches",
                columns: new[] { "tenant_id", "cnpj" },
                unique: true,
                filter: "\"cnpj\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_tenants_cnpj_root",
                table: "tenants");

            migrationBuilder.DropIndex(
                name: "ux_branches_tenant_cnpj",
                table: "branches");

            migrationBuilder.DropColumn(
                name: "billing_email",
                table: "tenants");

            migrationBuilder.DropColumn(
                name: "cnpj_root",
                table: "tenants");

            migrationBuilder.DropColumn(
                name: "next_billing_at",
                table: "tenants");

            migrationBuilder.DropColumn(
                name: "subscription_status",
                table: "tenants");

            migrationBuilder.DropColumn(
                name: "trial_ends_at",
                table: "tenants");

            migrationBuilder.DropColumn(
                name: "trial_started_at",
                table: "tenants");

            migrationBuilder.DropColumn(
                name: "cnpj",
                table: "branches");
        }
    }
}
