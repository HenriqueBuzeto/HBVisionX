using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMigrationTemplatesPhase1 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
DROP TABLE IF EXISTS migration_template_column_mappings CASCADE;
DROP TABLE IF EXISTS migration_template_table_mappings CASCADE;
DROP TABLE IF EXISTS migration_templates CASCADE;
");

            migrationBuilder.CreateTable(
                name: "migration_templates",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    source_system_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_migration_templates", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "migration_template_column_mappings",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    migration_template_id = table.Column<Guid>(type: "uuid", nullable: false),
                    source_table_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    target_table_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    source_column_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    target_column_path = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_migration_template_column_mappings", x => x.id);
                    table.ForeignKey(
                        name: "FK_migration_template_column_mappings_migration_templates_migr~",
                        column: x => x.migration_template_id,
                        principalTable: "migration_templates",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "migration_template_table_mappings",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    migration_template_id = table.Column<Guid>(type: "uuid", nullable: false),
                    source_table_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    target_table_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_migration_template_table_mappings", x => x.id);
                    table.ForeignKey(
                        name: "FK_migration_template_table_mappings_migration_templates_migra~",
                        column: x => x.migration_template_id,
                        principalTable: "migration_templates",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ux_migration_template_column_mappings_template_table_source_target",
                table: "migration_template_column_mappings",
                columns: new[] { "migration_template_id", "source_table_name", "target_table_name", "source_column_name", "target_column_path" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_migration_template_table_mappings_template_source_target",
                table: "migration_template_table_mappings",
                columns: new[] { "migration_template_id", "source_table_name", "target_table_name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_migration_templates_source_system_name",
                table: "migration_templates",
                column: "source_system_name");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "migration_template_column_mappings");

            migrationBuilder.DropTable(
                name: "migration_template_table_mappings");

            migrationBuilder.DropTable(
                name: "migration_templates");
        }
    }
}
