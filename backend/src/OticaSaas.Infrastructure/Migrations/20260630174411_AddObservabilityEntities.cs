using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddObservabilityEntities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
DROP TABLE IF EXISTS system_feature_flags CASCADE;
DROP TABLE IF EXISTS system_error_events CASCADE;
DROP TABLE IF EXISTS operational_score_snapshots CASCADE;
DROP TABLE IF EXISTS feature_flag_audit_logs CASCADE;
");
            migrationBuilder.CreateTable(
                name: "feature_flag_audit_logs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    feature_flag_key = table.Column<string>(type: "text", nullable: false),
                    changed_by = table.Column<string>(type: "text", nullable: false),
                    old_value = table.Column<string>(type: "text", nullable: false),
                    new_value = table.Column<string>(type: "text", nullable: false),
                    reason = table.Column<string>(type: "text", nullable: false),
                    ip_address = table.Column<string>(type: "text", nullable: false),
                    correlation_id = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_feature_flag_audit_logs", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "operational_score_snapshots",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    score = table.Column<double>(type: "double precision", nullable: false),
                    availability_score = table.Column<double>(type: "double precision", nullable: false),
                    error_rate_score = table.Column<double>(type: "double precision", nullable: false),
                    db_health_score = table.Column<double>(type: "double precision", nullable: false),
                    queue_health_score = table.Column<double>(type: "double precision", nullable: false),
                    billing_health_score = table.Column<double>(type: "double precision", nullable: false),
                    backup_health_score = table.Column<double>(type: "double precision", nullable: false),
                    migration_health_score = table.Column<double>(type: "double precision", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_operational_score_snapshots", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "system_error_events",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    severity = table.Column<string>(type: "text", nullable: false),
                    source = table.Column<string>(type: "text", nullable: false),
                    exception_type = table.Column<string>(type: "text", nullable: false),
                    message_sanitized = table.Column<string>(type: "text", nullable: false),
                    stack_trace_hash = table.Column<string>(type: "text", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    correlation_id = table.Column<string>(type: "text", nullable: false),
                    trace_id = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    is_resolved = table.Column<bool>(type: "boolean", nullable: false),
                    resolved_by = table.Column<string>(type: "text", nullable: true),
                    resolved_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_system_error_events", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "system_feature_flags",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    key = table.Column<string>(type: "text", nullable: false),
                    is_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    description = table.Column<string>(type: "text", nullable: false),
                    rollout_strategy = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_system_feature_flags", x => x.id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "feature_flag_audit_logs");

            migrationBuilder.DropTable(
                name: "operational_score_snapshots");

            migrationBuilder.DropTable(
                name: "system_error_events");

            migrationBuilder.DropTable(
                name: "system_feature_flags");
        }
    }
}
