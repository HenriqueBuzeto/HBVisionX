using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSignupV2TenantAndUserFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "first_name",
                table: "users",
                type: "character varying(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "last_name",
                table: "users",
                type: "character varying(160)",
                maxLength: 160,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "secondary_email",
                table: "users",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "domain_slug",
                table: "tenants",
                type: "character varying(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "internal_email_domain",
                table: "tenants",
                type: "character varying(160)",
                maxLength: 160,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "plan_code",
                table: "tenants",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_users_secondary_email_trimmed",
                table: "users",
                sql: "\"secondary_email\" IS NULL OR \"secondary_email\" = btrim(\"secondary_email\")");

            migrationBuilder.CreateIndex(
                name: "ux_tenants_domain_slug",
                table: "tenants",
                column: "domain_slug",
                unique: true,
                filter: "\"domain_slug\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_users_secondary_email_trimmed",
                table: "users");

            migrationBuilder.DropIndex(
                name: "ux_tenants_domain_slug",
                table: "tenants");

            migrationBuilder.DropColumn(
                name: "first_name",
                table: "users");

            migrationBuilder.DropColumn(
                name: "last_name",
                table: "users");

            migrationBuilder.DropColumn(
                name: "secondary_email",
                table: "users");

            migrationBuilder.DropColumn(
                name: "domain_slug",
                table: "tenants");

            migrationBuilder.DropColumn(
                name: "internal_email_domain",
                table: "tenants");

            migrationBuilder.DropColumn(
                name: "plan_code",
                table: "tenants");
        }
    }
}
