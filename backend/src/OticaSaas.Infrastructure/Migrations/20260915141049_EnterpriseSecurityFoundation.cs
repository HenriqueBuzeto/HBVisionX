using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EnterpriseSecurityFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "auth_revision",
                table: "users",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<bool>(
                name: "is_tenant_director",
                table: "users",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "group_revision",
                table: "profiles",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "version",
                table: "profiles",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<string>(
                name: "dependencies",
                table: "permissions",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_active",
                table: "permissions",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "policy_key",
                table: "permissions",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "risk_level",
                table: "permissions",
                type: "text",
                nullable: false,
                defaultValue: "LOW");

            migrationBuilder.AddColumn<bool>(
                name: "supports_policy",
                table: "permissions",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "supports_scope",
                table: "permissions",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "ix_users_tenant_director",
                table: "users",
                columns: new[] { "tenant_id", "is_tenant_director" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_users_tenant_director",
                table: "users");

            migrationBuilder.DropColumn(
                name: "auth_revision",
                table: "users");

            migrationBuilder.DropColumn(
                name: "is_tenant_director",
                table: "users");

            migrationBuilder.DropColumn(
                name: "group_revision",
                table: "profiles");

            migrationBuilder.DropColumn(
                name: "version",
                table: "profiles");

            migrationBuilder.DropColumn(
                name: "dependencies",
                table: "permissions");

            migrationBuilder.DropColumn(
                name: "is_active",
                table: "permissions");

            migrationBuilder.DropColumn(
                name: "policy_key",
                table: "permissions");

            migrationBuilder.DropColumn(
                name: "risk_level",
                table: "permissions");

            migrationBuilder.DropColumn(
                name: "supports_policy",
                table: "permissions");

            migrationBuilder.DropColumn(
                name: "supports_scope",
                table: "permissions");
        }
    }
}
