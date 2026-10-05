using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    public partial class AddSellerProfilesAndUserInternalCodeUnique : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
WITH base AS (
    SELECT tenant_id, COALESCE(MAX(internal_code::int), 0) AS max_code
    FROM users
    WHERE deleted_at IS NULL
      AND internal_code ~ '^[0-9]+$'
    GROUP BY tenant_id
),
ranked AS (
    SELECT
        u.id,
        u.tenant_id,
        ROW_NUMBER() OVER (PARTITION BY u.tenant_id ORDER BY u.created_at, u.id) AS rn
    FROM users u
    WHERE u.deleted_at IS NULL
      AND (u.internal_code IS NULL OR btrim(u.internal_code) = '')
)
UPDATE users u
SET internal_code = (COALESCE(base.max_code, 0) + ranked.rn)::text
FROM ranked
LEFT JOIN base ON base.tenant_id = ranked.tenant_id
WHERE u.id = ranked.id;
");

            migrationBuilder.Sql(@"
CREATE UNIQUE INDEX IF NOT EXISTS ux_users_tenant_internal_code_numeric
ON users (tenant_id, internal_code)
WHERE deleted_at IS NULL
  AND internal_code ~ '^[0-9]+$';
");

            migrationBuilder.Sql("DROP TABLE IF EXISTS seller_profiles CASCADE;");

            migrationBuilder.CreateTable(
                name: "seller_profiles",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    commission_percent = table.Column<decimal>(type: "numeric(8,4)", nullable: false, defaultValue: 0m),
                    monthly_goal_amount = table.Column<decimal>(type: "numeric(14,2)", nullable: false, defaultValue: 0m),
                    notes = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_seller_profiles", x => x.id);
                    table.ForeignKey(
                        name: "FK_seller_profiles_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_seller_profiles_tenant_id",
                table: "seller_profiles",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ux_seller_profiles_tenant_user_id",
                table: "seller_profiles",
                columns: new[] { "tenant_id", "user_id" },
                unique: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "seller_profiles");

            migrationBuilder.Sql("DROP INDEX IF EXISTS ux_users_tenant_internal_code_numeric;");
        }
    }
}
