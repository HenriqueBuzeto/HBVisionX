using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddUserBranchAccessesTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE permissions DROP CONSTRAINT IF EXISTS ck_permissions_code_format;");
            migrationBuilder.Sql("ALTER TABLE permissions DROP CONSTRAINT IF EXISTS ck_permissions_ck_permissions_code_format;");

            migrationBuilder.Sql("ALTER TABLE optical_service_orders ADD COLUMN IF NOT EXISTS agreement_id uuid NULL;");
            migrationBuilder.Sql("ALTER TABLE optical_service_orders ADD COLUMN IF NOT EXISTS agreement_name_snapshot text NULL;");
            migrationBuilder.Sql("ALTER TABLE optical_service_orders ADD COLUMN IF NOT EXISTS agreement_rule_snapshot text NULL;");
            migrationBuilder.Sql("ALTER TABLE optical_service_orders ADD COLUMN IF NOT EXISTS pricing_decision_snapshot_id uuid NULL;");
            migrationBuilder.Sql("ALTER TABLE optical_service_orders ADD COLUMN IF NOT EXISTS commercial_snapshot_version integer NOT NULL DEFAULT 1;");
            migrationBuilder.Sql("ALTER TABLE optical_service_orders ADD COLUMN IF NOT EXISTS commercial_frozen_at timestamp with time zone NULL;");
            migrationBuilder.Sql("ALTER TABLE optical_service_orders ADD COLUMN IF NOT EXISTS seller_profile_id uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';");
            migrationBuilder.Sql("ALTER TABLE optical_service_orders ADD COLUMN IF NOT EXISTS origin_draft_id uuid NULL;");
            migrationBuilder.Sql("ALTER TABLE optical_service_orders ADD COLUMN IF NOT EXISTS gross_amount numeric(12,2) NOT NULL DEFAULT 0.00;");
            migrationBuilder.Sql("ALTER TABLE optical_service_orders ADD COLUMN IF NOT EXISTS discount_amount numeric(12,2) NOT NULL DEFAULT 0.00;");
            migrationBuilder.Sql("ALTER TABLE optical_service_orders ADD COLUMN IF NOT EXISTS net_amount numeric(12,2) NOT NULL DEFAULT 0.00;");

            migrationBuilder.AddColumn<DateOnly>(
                name: "competence_date",
                table: "financial_payables",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.Sql("ALTER TABLE financial_receivables DROP CONSTRAINT IF EXISTS ck_financial_receivables_status;");
            migrationBuilder.Sql("ALTER TABLE financial_receivables ADD CONSTRAINT ck_financial_receivables_status CHECK (\"status\" IN ('open', 'OPEN', 'partially_paid', 'PARTIALLY_PAID', 'paid', 'PAID', 'overdue', 'OVERDUE', 'canceled', 'CANCELED'));");
            migrationBuilder.Sql("ALTER TABLE financial_payables DROP CONSTRAINT IF EXISTS ck_financial_payables_status;");
            migrationBuilder.Sql("ALTER TABLE financial_payables ADD CONSTRAINT ck_financial_payables_status CHECK (\"status\" IN ('open', 'OPEN', 'partially_paid', 'PARTIALLY_PAID', 'paid', 'PAID', 'overdue', 'OVERDUE', 'canceled', 'CANCELED'));");

            migrationBuilder.CreateTable(
                name: "user_branch_accesses",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_branch_accesses", x => x.id);
                    table.ForeignKey(
                        name: "FK_user_branch_accesses_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_user_branch_accesses_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_permissions_code_format",
                table: "permissions",
                sql: "\"code\" ~ '^[a-z0-9_]+(\\.[a-z0-9_]+)+$'");

            migrationBuilder.CreateIndex(
                name: "IX_user_branch_accesses_branch_id",
                table: "user_branch_accesses",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_branch_accesses_tenant_user",
                table: "user_branch_accesses",
                columns: new[] { "tenant_id", "user_id" });

            migrationBuilder.CreateIndex(
                name: "ix_user_branch_accesses_tenant_user_branch",
                table: "user_branch_accesses",
                columns: new[] { "tenant_id", "user_id", "branch_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_user_branch_accesses_user_id",
                table: "user_branch_accesses",
                column: "user_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "user_branch_accesses");

            migrationBuilder.DropCheckConstraint(
                name: "ck_permissions_code_format",
                table: "permissions");

            migrationBuilder.DropColumn(
                name: "competence_date",
                table: "financial_payables");

            migrationBuilder.AddCheckConstraint(
                name: "ck_permissions_code_format",
                table: "permissions",
                sql: "\"code\" ~ '^[a-z]+(\\.[a-z]+)+$'");
        }
    }
}
