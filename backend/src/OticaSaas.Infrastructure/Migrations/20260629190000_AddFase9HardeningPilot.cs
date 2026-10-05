using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    public partial class AddFase9HardeningPilot : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Create pilot_feature_flags table
            migrationBuilder.CreateTable(
                name: "pilot_feature_flags",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    feature_key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    is_enabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    enabled_for_tenant = table.Column<Guid>(type: "uuid", nullable: true),
                    enabled_for_branch = table.Column<Guid>(type: "uuid", nullable: true),
                    enabled_by = table.Column<Guid>(type: "uuid", nullable: true),
                    enabled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    expiration_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    notes = table.Column<string>(type: "text", nullable: true),
                    rollout_percentage = table.Column<double>(type: "double precision", nullable: false, defaultValue: 100.0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pilot_feature_flags", x => x.id);
                    table.ForeignKey(
                        name: "FK_pilot_feature_flags_tenants_enabled_for_tenant",
                        column: x => x.enabled_for_tenant,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Create chaos_simulation_logs table
            migrationBuilder.CreateTable(
                name: "chaos_simulation_logs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    simulated_component = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    duration_ms = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_chaos_simulation_logs", x => x.id);
                });

            // Indexes
            migrationBuilder.CreateIndex(
                name: "IX_pilot_feature_flags_enabled_for_tenant_feature_key",
                table: "pilot_feature_flags",
                columns: new[] { "enabled_for_tenant", "feature_key" });

            migrationBuilder.CreateIndex(
                name: "IX_chaos_simulation_logs_simulated_component",
                table: "chaos_simulation_logs",
                column: "simulated_component");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "chaos_simulation_logs");
            migrationBuilder.DropTable(name: "pilot_feature_flags");
        }
    }
}
