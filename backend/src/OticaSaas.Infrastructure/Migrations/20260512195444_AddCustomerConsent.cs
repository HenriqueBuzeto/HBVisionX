using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomerConsent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TABLE IF EXISTS customer_consent CASCADE;");

            migrationBuilder.CreateTable(
                name: "customer_consent",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    accepts_whatsapp = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    accepts_email = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    accepts_sms = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    accepts_marketing = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    accepts_post_sale_transactional = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    opt_out_general = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    consent_source = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    consent_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    consent_ip_address = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: true),
                    consent_user_agent = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_consent", x => x.id);
                    table.ForeignKey(
                        name: "FK_customer_consent_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_customer_consent_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_customer_consent_customer_id",
                table: "customer_consent",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "IX_customer_consent_tenant_id_accepts_marketing",
                table: "customer_consent",
                columns: new[] { "tenant_id", "accepts_marketing" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_consent_tenant_id_accepts_post_sale_transactional",
                table: "customer_consent",
                columns: new[] { "tenant_id", "accepts_post_sale_transactional" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_consent_tenant_id_customer_id",
                table: "customer_consent",
                columns: new[] { "tenant_id", "customer_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_customer_consent_tenant_id_opt_out_general",
                table: "customer_consent",
                columns: new[] { "tenant_id", "opt_out_general" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "customer_consent");
        }
    }
}
