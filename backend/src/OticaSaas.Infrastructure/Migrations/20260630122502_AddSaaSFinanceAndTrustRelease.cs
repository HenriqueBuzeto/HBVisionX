using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSaaSFinanceAndTrustRelease : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
DROP TABLE IF EXISTS trust_releases CASCADE;
DROP TABLE IF EXISTS tenant_internal_notes CASCADE;
DROP TABLE IF EXISTS tenant_financial_ledgers CASCADE;
DROP TABLE IF EXISTS tenant_financial_alerts CASCADE;
DROP TABLE IF EXISTS tenant_billing_settings CASCADE;
DROP TABLE IF EXISTS outbox_messages CASCADE;
");
            migrationBuilder.AddColumn<string>(
                name: "access_restriction_mode",
                table: "tenants",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "grace_period_days",
                table: "tenants",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "outbox_messages",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    event_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    payload = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    processed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    error = table.Column<string>(type: "text", nullable: true),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_outbox_messages", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "tenant_billing_settings",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    grace_period_days = table.Column<int>(type: "integer", nullable: false),
                    auto_block_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    auto_reactivate_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    send_email_notifications = table.Column<bool>(type: "boolean", nullable: false),
                    send_whatsapp_notifications = table.Column<bool>(type: "boolean", nullable: false),
                    trust_release_max_days = table.Column<int>(type: "integer", nullable: false),
                    read_only_before_block_days = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tenant_billing_settings", x => x.id);
                    table.ForeignKey(
                        name: "FK_tenant_billing_settings_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "tenant_financial_alerts",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: true),
                    severity = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    message = table.Column<string>(type: "text", nullable: false),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    resolved = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tenant_financial_alerts", x => x.id);
                    table.ForeignKey(
                        name: "FK_tenant_financial_alerts_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "tenant_financial_ledgers",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: true),
                    transaction_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    reference_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    reference_id = table.Column<Guid>(type: "uuid", nullable: false),
                    previous_balance = table.Column<decimal>(type: "numeric", nullable: false),
                    amount = table.Column<decimal>(type: "numeric", nullable: false),
                    new_balance = table.Column<decimal>(type: "numeric", nullable: false),
                    performed_by = table.Column<Guid>(type: "uuid", nullable: false),
                    performed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    description = table.Column<string>(type: "text", nullable: false),
                    metadata_json = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tenant_financial_ledgers", x => x.id);
                    table.ForeignKey(
                        name: "FK_tenant_financial_ledgers_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_tenant_financial_ledgers_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "tenant_internal_notes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    category = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    note = table.Column<string>(type: "text", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    is_pinned = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tenant_internal_notes", x => x.id);
                    table.ForeignKey(
                        name: "FK_tenant_internal_notes_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "trust_releases",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    reason = table.Column<string>(type: "text", nullable: false),
                    start_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    end_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    requested_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    approved_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    previous_billing_status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    previous_access_status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    maximum_days_allowed = table.Column<int>(type: "integer", nullable: false),
                    is_expired_automatically = table.Column<bool>(type: "boolean", nullable: false),
                    expiration_reason = table.Column<string>(type: "text", nullable: true),
                    expired_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    observations = table.Column<string>(type: "text", nullable: true),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_trust_releases", x => x.id);
                    table.ForeignKey(
                        name: "FK_trust_releases_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_trust_releases_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_tenant_billing_settings_tenant_id",
                table: "tenant_billing_settings",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "IX_tenant_financial_alerts_tenant_id",
                table: "tenant_financial_alerts",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "IX_tenant_financial_ledgers_branch_id",
                table: "tenant_financial_ledgers",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "IX_tenant_financial_ledgers_tenant_id",
                table: "tenant_financial_ledgers",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "IX_tenant_internal_notes_tenant_id",
                table: "tenant_internal_notes",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "IX_trust_releases_branch_id",
                table: "trust_releases",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "IX_trust_releases_tenant_id",
                table: "trust_releases",
                column: "tenant_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "outbox_messages");

            migrationBuilder.DropTable(
                name: "tenant_billing_settings");

            migrationBuilder.DropTable(
                name: "tenant_financial_alerts");

            migrationBuilder.DropTable(
                name: "tenant_financial_ledgers");

            migrationBuilder.DropTable(
                name: "tenant_internal_notes");

            migrationBuilder.DropTable(
                name: "trust_releases");

            migrationBuilder.DropColumn(
                name: "access_restriction_mode",
                table: "tenants");

            migrationBuilder.DropColumn(
                name: "grace_period_days",
                table: "tenants");
        }
    }
}
