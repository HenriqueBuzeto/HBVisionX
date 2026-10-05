using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    public partial class AddSprint91Telemetry : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Create system_metric_logs table
            migrationBuilder.CreateTable(
                name: "system_metric_logs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    metric_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    value = table.Column<double>(type: "double precision", nullable: false),
                    timestamp = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    is_alert = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    alert_message = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_system_metric_logs", x => x.id);
                    table.ForeignKey(
                        name: "FK_system_metric_logs_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Create observability_settings table
            migrationBuilder.CreateTable(
                name: "observability_settings",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    max_queue_latency_ms = table.Column<int>(type: "integer", nullable: false, defaultValue: 5000),
                    max_dlq_count = table.Column<int>(type: "integer", nullable: false, defaultValue: 5),
                    max_error_rate_percent = table.Column<double>(type: "double precision", nullable: false, defaultValue: 5.0),
                    max_database_latency_ms = table.Column<int>(type: "integer", nullable: false, defaultValue: 500)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_observability_settings", x => x.id);
                    table.ForeignKey(
                        name: "FK_observability_settings_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Indexes
            migrationBuilder.CreateIndex(
                name: "IX_system_metric_logs_tenant_id_metric_name",
                table: "system_metric_logs",
                columns: new[] { "tenant_id", "metric_name" });

            migrationBuilder.CreateIndex(
                name: "IX_observability_settings_tenant_id",
                table: "observability_settings",
                column: "tenant_id",
                unique: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "observability_settings");
            migrationBuilder.DropTable(name: "system_metric_logs");
        }
    }
}
