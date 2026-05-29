using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EnhanceAuditEventForEnterpriseAudit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "after",
                table: "audit_events",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "before",
                table: "audit_events",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "branch_id",
                table: "audit_events",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ip_address",
                table: "audit_events",
                type: "character varying(45)",
                maxLength: 45,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "source",
                table: "audit_events",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_audit_events_tenant_actor_occurred_at",
                table: "audit_events",
                columns: new[] { "tenant_id", "actor_user_id", "occurred_at" });

            migrationBuilder.CreateIndex(
                name: "ix_audit_events_tenant_branch_occurred_at",
                table: "audit_events",
                columns: new[] { "tenant_id", "branch_id", "occurred_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_audit_events_tenant_actor_occurred_at",
                table: "audit_events");

            migrationBuilder.DropIndex(
                name: "ix_audit_events_tenant_branch_occurred_at",
                table: "audit_events");

            migrationBuilder.DropColumn(
                name: "after",
                table: "audit_events");

            migrationBuilder.DropColumn(
                name: "before",
                table: "audit_events");

            migrationBuilder.DropColumn(
                name: "branch_id",
                table: "audit_events");

            migrationBuilder.DropColumn(
                name: "ip_address",
                table: "audit_events");

            migrationBuilder.DropColumn(
                name: "source",
                table: "audit_events");
        }
    }
}
