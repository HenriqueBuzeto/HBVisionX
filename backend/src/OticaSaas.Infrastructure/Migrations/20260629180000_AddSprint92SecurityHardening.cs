using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    public partial class AddSprint92SecurityHardening : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Add columns to customer_portal_accounts
            migrationBuilder.AddColumn<int>(name: "failed_login_attempts", table: "customer_portal_accounts", type: "integer", nullable: false, defaultValue: 0);
            migrationBuilder.AddColumn<DateTimeOffset>(name: "lockout_end", table: "customer_portal_accounts", type: "timestamp with time zone", nullable: true);
            migrationBuilder.AddColumn<DateTimeOffset>(name: "last_failed_login_at", table: "customer_portal_accounts", type: "timestamp with time zone", nullable: true);
            migrationBuilder.AddColumn<DateTimeOffset>(name: "last_successful_login_at", table: "customer_portal_accounts", type: "timestamp with time zone", nullable: true);

            // Add columns to customer_portal_refresh_tokens
            migrationBuilder.AddColumn<string>(name: "device_fingerprint", table: "customer_portal_refresh_tokens", type: "text", nullable: true);
            migrationBuilder.AddColumn<DateTimeOffset>(name: "last_seen_at", table: "customer_portal_refresh_tokens", type: "timestamp with time zone", nullable: true);

            // Create security_settings table
            migrationBuilder.CreateTable(
                name: "security_settings",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    max_failed_login_attempts = table.Column<int>(type: "integer", nullable: false, defaultValue: 5),
                    lockout_duration_minutes = table.Column<int>(type: "integer", nullable: false, defaultValue: 15),
                    max_requests_per_minute = table.Column<int>(type: "integer", nullable: false, defaultValue: 60),
                    enable_device_fingerprinting = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    enable_session_anomaly_detection = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    enable_ip_reputation = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    enable_geo_detection = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_security_settings", x => x.id);
                    table.ForeignKey(
                        name: "FK_security_settings_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Create security_audit_events table
            migrationBuilder.CreateTable(
                name: "security_audit_events",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    event_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ip_address = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: false),
                    user_agent = table.Column<string>(type: "text", nullable: false),
                    details = table.Column<string>(type: "text", nullable: true),
                    severity = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "info"),
                    correlation_id = table.Column<Guid>(type: "uuid", nullable: true),
                    resolved_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    resolved_by = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_security_audit_events", x => x.id);
                    table.ForeignKey(
                        name: "FK_security_audit_events_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Indexes
            migrationBuilder.CreateIndex(
                name: "IX_security_settings_tenant_id",
                table: "security_settings",
                column: "tenant_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_security_audit_events_tenant_id_event_name",
                table: "security_audit_events",
                columns: new[] { "tenant_id", "event_name" });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "security_audit_events");
            migrationBuilder.DropTable(name: "security_settings");
        }
    }
}
