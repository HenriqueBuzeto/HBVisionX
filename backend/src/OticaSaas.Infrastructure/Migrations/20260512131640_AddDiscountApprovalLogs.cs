using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDiscountApprovalLogs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TABLE IF EXISTS discount_approval_logs CASCADE;");

            migrationBuilder.CreateTable(
                name: "discount_approval_logs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: true),
                    sale_id = table.Column<Guid>(type: "uuid", nullable: true),
                    discount_table_rule_id = table.Column<Guid>(type: "uuid", nullable: true),
                    discount_table_id = table.Column<Guid>(type: "uuid", nullable: true),
                    approved_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    approval_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    approved = table.Column<bool>(type: "boolean", nullable: false),
                    approved_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    rejection_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    discount_amount = table.Column<decimal>(type: "numeric", nullable: true),
                    discount_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    requested_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_discount_approval_logs", x => x.id);
                    table.ForeignKey(
                        name: "FK_discount_approval_logs_discount_table_rules_discount_table_~",
                        column: x => x.discount_table_rule_id,
                        principalTable: "discount_table_rules",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_discount_approval_logs_discount_tables_discount_table_id",
                        column: x => x.discount_table_id,
                        principalTable: "discount_tables",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_discount_approval_logs_sales_sale_id",
                        column: x => x.sale_id,
                        principalTable: "sales",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_discount_approval_logs_users_approved_by_user_id",
                        column: x => x.approved_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_discount_approval_logs_users_requested_by_user_id",
                        column: x => x.requested_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "ix_discount_approval_logs_approved_by",
                table: "discount_approval_logs",
                column: "approved_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_discount_approval_logs_discount_table_id",
                table: "discount_approval_logs",
                column: "discount_table_id");

            migrationBuilder.CreateIndex(
                name: "IX_discount_approval_logs_discount_table_rule_id",
                table: "discount_approval_logs",
                column: "discount_table_rule_id");

            migrationBuilder.CreateIndex(
                name: "ix_discount_approval_logs_requested_by",
                table: "discount_approval_logs",
                column: "requested_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_discount_approval_logs_sale_id",
                table: "discount_approval_logs",
                column: "sale_id");

            migrationBuilder.CreateIndex(
                name: "ix_discount_approval_logs_tenant_created",
                table: "discount_approval_logs",
                columns: new[] { "tenant_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_discount_approval_logs_tenant_deleted",
                table: "discount_approval_logs",
                columns: new[] { "tenant_id", "deleted_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "discount_approval_logs");
        }
    }
}
