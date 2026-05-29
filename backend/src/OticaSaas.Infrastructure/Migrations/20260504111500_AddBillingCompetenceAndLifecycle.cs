using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Infrastructure;
using OticaSaas.Infrastructure.Persistence;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20260504111500_AddBillingCompetenceAndLifecycle")]
    public partial class AddBillingCompetenceAndLifecycle : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "competence",
                table: "subscription_invoices",
                type: "character varying(7)",
                maxLength: 7,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "overdue_at",
                table: "subscription_invoices",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "provider_status",
                table: "subscription_invoices",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "payment_link_url",
                table: "subscription_invoices",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "boleto_url",
                table: "subscription_invoices",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "pix_copy_paste",
                table: "subscription_invoices",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "past_due_at",
                table: "subscriptions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "suspended_at",
                table: "subscriptions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "reactivated_at",
                table: "subscriptions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.Sql(@"
UPDATE subscription_invoices
SET competence = to_char(issue_date, 'YYYY-MM')
WHERE competence IS NULL OR competence = '';
");

            migrationBuilder.AlterColumn<string>(
                name: "competence",
                table: "subscription_invoices",
                type: "character varying(7)",
                maxLength: 7,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(7)",
                oldMaxLength: 7,
                oldNullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_subscription_invoices_competence",
                table: "subscription_invoices",
                sql: "\"competence\" ~ '^\\\\d{4}-\\\\d{2}$'");

            migrationBuilder.CreateIndex(
                name: "ux_subscription_invoices_tenant_subscription_competence",
                table: "subscription_invoices",
                columns: new[] { "tenant_id", "subscription_id", "competence" },
                unique: true,
                filter: "\"deleted_at\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "ux_subscription_payments_tenant_provider_payment_id",
                table: "subscription_payments",
                columns: new[] { "tenant_id", "provider", "provider_payment_id" },
                unique: true,
                filter: "\"provider_payment_id\" IS NOT NULL");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_subscription_invoices_tenant_subscription_competence",
                table: "subscription_invoices");

            migrationBuilder.DropCheckConstraint(
                name: "ck_subscription_invoices_competence",
                table: "subscription_invoices");

            migrationBuilder.DropIndex(
                name: "ux_subscription_payments_tenant_provider_payment_id",
                table: "subscription_payments");

            migrationBuilder.DropColumn(
                name: "competence",
                table: "subscription_invoices");

            migrationBuilder.DropColumn(
                name: "overdue_at",
                table: "subscription_invoices");

            migrationBuilder.DropColumn(
                name: "provider_status",
                table: "subscription_invoices");

            migrationBuilder.DropColumn(
                name: "payment_link_url",
                table: "subscription_invoices");

            migrationBuilder.DropColumn(
                name: "boleto_url",
                table: "subscription_invoices");

            migrationBuilder.DropColumn(
                name: "pix_copy_paste",
                table: "subscription_invoices");

            migrationBuilder.DropColumn(
                name: "past_due_at",
                table: "subscriptions");

            migrationBuilder.DropColumn(
                name: "suspended_at",
                table: "subscriptions");

            migrationBuilder.DropColumn(
                name: "reactivated_at",
                table: "subscriptions");
        }
    }
}
