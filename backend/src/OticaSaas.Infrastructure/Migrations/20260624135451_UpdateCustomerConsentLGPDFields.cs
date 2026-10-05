using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UpdateCustomerConsentLGPDFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "change_reason",
                table: "customer_consent",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "changed_by_user_id",
                table: "customer_consent",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "consent_version",
                table: "customer_consent",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ip_address",
                table: "customer_consent",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "revoked_at",
                table: "customer_consent",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "source_channel",
                table: "customer_consent",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "user_agent",
                table: "customer_consent",
                type: "text",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "change_reason",
                table: "customer_consent");

            migrationBuilder.DropColumn(
                name: "changed_by_user_id",
                table: "customer_consent");

            migrationBuilder.DropColumn(
                name: "consent_version",
                table: "customer_consent");

            migrationBuilder.DropColumn(
                name: "ip_address",
                table: "customer_consent");

            migrationBuilder.DropColumn(
                name: "revoked_at",
                table: "customer_consent");

            migrationBuilder.DropColumn(
                name: "source_channel",
                table: "customer_consent");

            migrationBuilder.DropColumn(
                name: "user_agent",
                table: "customer_consent");
        }
    }
}
