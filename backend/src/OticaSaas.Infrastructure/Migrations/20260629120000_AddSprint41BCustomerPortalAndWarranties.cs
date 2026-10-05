using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    public partial class AddSprint41BCustomerPortalAndWarranties : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
DROP TABLE IF EXISTS customer_dependents CASCADE;
DROP TABLE IF EXISTS warranty_certificates CASCADE;
DROP TABLE IF EXISTS customer_portal_sessions CASCADE;
DROP TABLE IF EXISTS customer_portal_accounts CASCADE;
");
            // Drop old columns from customer_consent
            migrationBuilder.DropColumn(name: "accepts_whatsapp", table: "customer_consent");
            migrationBuilder.DropColumn(name: "accepts_email", table: "customer_consent");
            migrationBuilder.DropColumn(name: "accepts_sms", table: "customer_consent");
            migrationBuilder.DropColumn(name: "accepts_marketing", table: "customer_consent");
            migrationBuilder.DropColumn(name: "accepts_post_sale_transactional", table: "customer_consent");
            migrationBuilder.DropColumn(name: "opt_out_general", table: "customer_consent");
            migrationBuilder.DropColumn(name: "consent_date", table: "customer_consent");
            migrationBuilder.DropColumn(name: "source_channel", table: "customer_consent");
            migrationBuilder.DropColumn(name: "change_reason", table: "customer_consent");
            migrationBuilder.DropColumn(name: "changed_by_user_id", table: "customer_consent");
            migrationBuilder.DropColumn(name: "consent_version", table: "customer_consent");
            migrationBuilder.DropColumn(name: "ip_address", table: "customer_consent");
            migrationBuilder.DropColumn(name: "user_agent", table: "customer_consent");
            migrationBuilder.DropColumn(name: "updated_at", table: "customer_consent");
            migrationBuilder.DropColumn(name: "updated_by", table: "customer_consent");

            // Drop unique index from customer_consent
            migrationBuilder.DropIndex(name: "IX_customer_consent_tenant_id_customer_id", table: "customer_consent");

            // Add new columns to customer_consent
            migrationBuilder.AddColumn<int>(name: "consent_type", table: "customer_consent", type: "integer", nullable: false, defaultValue: 0);
            migrationBuilder.AddColumn<DateTimeOffset>(name: "accepted_at", table: "customer_consent", type: "timestamp with time zone", nullable: false, defaultValue: DateTimeOffset.UtcNow);

            // Re-create index as non-unique
            migrationBuilder.CreateIndex(
                name: "IX_customer_consent_tenant_id_customer_id",
                table: "customer_consent",
                columns: new[] { "tenant_id", "customer_id" });

            // Create CustomerPortalAccount table
            migrationBuilder.CreateTable(
                name: "customer_portal_accounts",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    email = table.Column<string>(type: "text", nullable: false),
                    password_hash = table.Column<string>(type: "text", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    last_login_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    email_confirmed = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    password_reset_token_hash = table.Column<string>(type: "text", nullable: true),
                    password_reset_requested_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    password_reset_expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_portal_accounts", x => x.id);
                    table.ForeignKey(
                        name: "FK_customer_portal_accounts_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_customer_portal_accounts_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Create CustomerPortalRefreshToken table
            migrationBuilder.CreateTable(
                name: "customer_portal_refresh_tokens",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_portal_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    token_hash = table.Column<string>(type: "text", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    revoked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    replaced_by_token_id = table.Column<Guid>(type: "uuid", nullable: true),
                    device_info = table.Column<string>(type: "text", nullable: true),
                    ip_address = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_portal_refresh_tokens", x => x.id);
                    table.ForeignKey(
                        name: "FK_customer_portal_refresh_tokens_customer_portal_accounts_customer_portal_account_id",
                        column: x => x.customer_portal_account_id,
                        principalTable: "customer_portal_accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_customer_portal_refresh_tokens_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Create WarrantyCertificate table
            migrationBuilder.CreateTable(
                name: "warranty_certificates",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sale_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    warranty_start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    warranty_end_date = table.Column<DateOnly>(type: "date", nullable: false),
                    terms = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false, defaultValue: "active"),
                    warranty_claimed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    warranty_claim_reason = table.Column<string>(type: "text", nullable: true),
                    claim_status = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_warranty_certificates", x => x.id);
                    table.ForeignKey(
                        name: "FK_warranty_certificates_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_warranty_certificates_sales_sale_id",
                        column: x => x.sale_id,
                        principalTable: "sales",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_warranty_certificates_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_warranty_certificates_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Create CustomerDependent table
            migrationBuilder.CreateTable(
                name: "customer_dependents",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    responsible_customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    dependent_customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    relationship = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_dependents", x => x.id);
                    table.ForeignKey(
                        name: "FK_customer_dependents_customers_responsible_customer_id",
                        column: x => x.responsible_customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_customer_dependents_customers_dependent_customer_id",
                        column: x => x.dependent_customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_customer_dependents_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Unique index for dependent: one dependent can only have one responsible in V1
            migrationBuilder.CreateIndex(
                name: "IX_customer_dependents_tenant_id_dependent_customer_id",
                table: "customer_dependents",
                columns: new[] { "tenant_id", "dependent_customer_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_customer_portal_accounts_tenant_id_email",
                table: "customer_portal_accounts",
                columns: new[] { "tenant_id", "email" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_customer_portal_refresh_tokens_token_hash",
                table: "customer_portal_refresh_tokens",
                column: "token_hash",
                unique: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "customer_dependents");
            migrationBuilder.DropTable(name: "warranty_certificates");
            migrationBuilder.DropTable(name: "customer_portal_refresh_tokens");
            migrationBuilder.DropTable(name: "customer_portal_accounts");
        }
    }
}
