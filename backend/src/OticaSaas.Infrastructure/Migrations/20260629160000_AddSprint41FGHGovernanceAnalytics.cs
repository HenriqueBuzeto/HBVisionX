using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    public partial class AddSprint41FGHGovernanceAnalytics : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Add columns to communication_templates
            migrationBuilder.AddColumn<int>(name: "version", table: "communication_templates", type: "integer", nullable: false, defaultValue: 1);
            migrationBuilder.AddColumn<bool>(name: "is_approved", table: "communication_templates", type: "boolean", nullable: false, defaultValue: true);
            migrationBuilder.AddColumn<string>(name: "variant", table: "communication_templates", type: "text", nullable: false, defaultValue: "A");
            migrationBuilder.AddColumn<bool>(name: "ab_test_active", table: "communication_templates", type: "boolean", nullable: false, defaultValue: false);
            migrationBuilder.AddColumn<double>(name: "traffic_split_ratio", table: "communication_templates", type: "double precision", nullable: false, defaultValue: 0.5);

            // Create link_trackings table
            migrationBuilder.CreateTable(
                name: "link_trackings",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    communication_message_id = table.Column<Guid>(type: "uuid", nullable: false),
                    original_url = table.Column<string>(type: "text", nullable: false),
                    tracking_token = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    click_count = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    first_clicked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    last_clicked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_link_trackings", x => x.id);
                    table.ForeignKey(
                        name: "FK_link_trackings_communication_messages_communication_messa~",
                        column: x => x.communication_message_id,
                        principalTable: "communication_messages",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_link_trackings_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Create message_analytics table
            migrationBuilder.CreateTable(
                name: "message_analytics",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    channel = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    opened_count = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    clicked_count = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    delivered_count = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    conversion_count = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    event_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    recorded_date = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_message_analytics", x => x.id);
                    table.ForeignKey(
                        name: "FK_message_analytics_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Create campaign_approvals table
            migrationBuilder.CreateTable(
                name: "campaign_approvals",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    campaign_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    approved_by = table.Column<Guid>(type: "uuid", nullable: true),
                    approved_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "pending"),
                    rejection_reason = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_campaign_approvals", x => x.id);
                    table.ForeignKey(
                        name: "FK_campaign_approvals_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Indexes
            migrationBuilder.CreateIndex(
                name: "IX_link_trackings_tracking_token",
                table: "link_trackings",
                column: "tracking_token",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_message_analytics_tenant_id_recorded_date",
                table: "message_analytics",
                columns: new[] { "tenant_id", "recorded_date" });

            migrationBuilder.CreateIndex(
                name: "IX_campaign_approvals_tenant_id_status",
                table: "campaign_approvals",
                columns: new[] { "tenant_id", "status" });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "campaign_approvals");
            migrationBuilder.DropTable(name: "message_analytics");
            migrationBuilder.DropTable(name: "link_trackings");
        }
    }
}
