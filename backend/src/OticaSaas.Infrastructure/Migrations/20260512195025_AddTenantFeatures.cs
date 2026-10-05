using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTenantFeatures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TABLE IF EXISTS tenant_features CASCADE;");

            migrationBuilder.CreateTable(
                name: "tenant_features",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    crm_ai_enabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    crm_automation_enabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    crm_whatsapp_enabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    crm_agent_enabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    allowed_start_time = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: true),
                    allowed_end_time = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: true),
                    allow_sunday = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    allow_holidays = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tenant_features", x => x.id);
                    table.ForeignKey(
                        name: "FK_tenant_features_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_tenant_features_tenant_id",
                table: "tenant_features",
                column: "tenant_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tenant_features_tenant_id_crm_automation_enabled",
                table: "tenant_features",
                columns: new[] { "tenant_id", "crm_automation_enabled" });

            migrationBuilder.CreateIndex(
                name: "IX_tenant_features_tenant_id_crm_whatsapp_enabled",
                table: "tenant_features",
                columns: new[] { "tenant_id", "crm_whatsapp_enabled" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "tenant_features");
        }
    }
}
