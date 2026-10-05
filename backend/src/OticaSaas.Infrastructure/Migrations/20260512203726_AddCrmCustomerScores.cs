using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCrmCustomerScores : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TABLE IF EXISTS crm_customer_scores CASCADE;");

            migrationBuilder.CreateTable(
                name: "crm_customer_scores",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    recency_score = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    frequency_score = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    monetary_score = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    engagement_score = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    messages_sent = table.Column<int>(type: "integer", nullable: false),
                    messages_responded = table.Column<int>(type: "integer", nullable: false),
                    risk_score = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    risk_reason = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    days_since_last_contact = table.Column<int>(type: "integer", nullable: false),
                    repurchase_score = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    lifetime_value = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    average_ticket = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    purchase_count = table.Column<int>(type: "integer", nullable: false),
                    total_spent = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    last_calculated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    last_purchase_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    last_contact_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_crm_customer_scores", x => x.id);
                    table.ForeignKey(
                        name: "FK_crm_customer_scores_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_crm_customer_scores_customer_id",
                table: "crm_customer_scores",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "ix_crm_customer_scores_tenant_calculated",
                table: "crm_customer_scores",
                columns: new[] { "tenant_id", "last_calculated_at" });

            migrationBuilder.CreateIndex(
                name: "ix_crm_customer_scores_tenant_customer",
                table: "crm_customer_scores",
                columns: new[] { "tenant_id", "customer_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_crm_customer_scores_tenant_ltv",
                table: "crm_customer_scores",
                columns: new[] { "tenant_id", "lifetime_value" });

            migrationBuilder.CreateIndex(
                name: "ix_crm_customer_scores_tenant_repurchase",
                table: "crm_customer_scores",
                columns: new[] { "tenant_id", "repurchase_score" });

            migrationBuilder.CreateIndex(
                name: "ix_crm_customer_scores_tenant_risk",
                table: "crm_customer_scores",
                columns: new[] { "tenant_id", "risk_score" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "crm_customer_scores");
        }
    }
}
