using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMigrationEngineRollbackTrackingAndErrorsV2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "severity",
                table: "migration_errors",
                type: "text",
                nullable: false,
                defaultValue: "error");

            migrationBuilder.Sql("DROP TABLE IF EXISTS migration_imported_entities CASCADE;");

            migrationBuilder.CreateTable(
                name: "migration_imported_entities",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    migration_job_id = table.Column<Guid>(type: "uuid", nullable: false),
                    migration_staging_row_id = table.Column<Guid>(type: "uuid", nullable: true),
                    entity_type = table.Column<string>(type: "text", nullable: false),
                    entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    imported_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    imported_by_user_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_migration_imported_entities", x => x.id);
                    table.ForeignKey(
                        name: "FK_migration_imported_entities_migration_jobs_migration_job_id",
                        column: x => x.migration_job_id,
                        principalTable: "migration_jobs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_migration_imported_entities_migration_staging_rows_migratio~",
                        column: x => x.migration_staging_row_id,
                        principalTable: "migration_staging_rows",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_migration_errors_severity",
                table: "migration_errors",
                sql: "\"severity\" IN ('error', 'warning')");

            migrationBuilder.CreateIndex(
                name: "ix_migration_imported_entities_job_id",
                table: "migration_imported_entities",
                column: "migration_job_id");

            migrationBuilder.CreateIndex(
                name: "ix_migration_imported_entities_staging_row_id",
                table: "migration_imported_entities",
                column: "migration_staging_row_id");

            migrationBuilder.CreateIndex(
                name: "ux_migration_imported_entities_job_entity",
                table: "migration_imported_entities",
                columns: new[] { "migration_job_id", "entity_type", "entity_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "migration_imported_entities");

            migrationBuilder.DropCheckConstraint(
                name: "ck_migration_errors_severity",
                table: "migration_errors");

            migrationBuilder.DropColumn(
                name: "severity",
                table: "migration_errors");
        }
    }
}
