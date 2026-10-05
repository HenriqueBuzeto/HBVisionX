using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTransferEngineEntities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
DROP TABLE IF EXISTS schema_semantic_dictionaries CASCADE;
DROP TABLE IF EXISTS migration_rollback_points CASCADE;
DROP TABLE IF EXISTS migration_quarantine_records CASCADE;
DROP TABLE IF EXISTS migration_projects CASCADE;
");
            migrationBuilder.DropForeignKey(
                name: "FK_migration_column_mappings_migration_source_columns_migratio~",
                table: "migration_column_mappings");

            migrationBuilder.DropForeignKey(
                name: "FK_migration_column_mappings_migration_table_mappings_migratio~",
                table: "migration_column_mappings");

            migrationBuilder.DropForeignKey(
                name: "FK_migration_table_mappings_migration_jobs_migration_job_id",
                table: "migration_table_mappings");

            migrationBuilder.DropForeignKey(
                name: "FK_migration_table_mappings_migration_source_tables_migration_~",
                table: "migration_table_mappings");

            migrationBuilder.DropIndex(
                name: "ix_migration_table_mappings_job_id",
                table: "migration_table_mappings");

            migrationBuilder.DropIndex(
                name: "ix_migration_table_mappings_source_table_id",
                table: "migration_table_mappings");

            migrationBuilder.DropIndex(
                name: "ux_migration_table_mappings_job_source_table",
                table: "migration_table_mappings");

            migrationBuilder.DropCheckConstraint(
                name: "ck_migration_table_mappings_confidence",
                table: "migration_table_mappings");

            migrationBuilder.DropCheckConstraint(
                name: "ck_migration_table_mappings_status",
                table: "migration_table_mappings");

            migrationBuilder.DropIndex(
                name: "ix_migration_column_mappings_source_column_id",
                table: "migration_column_mappings");

            migrationBuilder.DropIndex(
                name: "ix_migration_column_mappings_table_mapping_id",
                table: "migration_column_mappings");

            migrationBuilder.DropIndex(
                name: "ux_migration_column_mappings_table_source_column",
                table: "migration_column_mappings");

            migrationBuilder.DropCheckConstraint(
                name: "ck_migration_column_mappings_confidence",
                table: "migration_column_mappings");

            migrationBuilder.DropCheckConstraint(
                name: "ck_migration_column_mappings_status",
                table: "migration_column_mappings");

            migrationBuilder.DropColumn(
                name: "created_at",
                table: "migration_table_mappings");

            migrationBuilder.DropColumn(
                name: "created_by_user_id",
                table: "migration_table_mappings");

            migrationBuilder.DropColumn(
                name: "migration_job_id",
                table: "migration_table_mappings");

            migrationBuilder.DropColumn(
                name: "confidence",
                table: "migration_column_mappings");

            migrationBuilder.DropColumn(
                name: "migration_source_column_id",
                table: "migration_column_mappings");

            migrationBuilder.RenameColumn(
                name: "target_table",
                table: "migration_table_mappings",
                newName: "target_table_name");

            migrationBuilder.RenameColumn(
                name: "migration_source_table_id",
                table: "migration_table_mappings",
                newName: "migration_project_id");

            migrationBuilder.RenameColumn(
                name: "target_column",
                table: "migration_column_mappings",
                newName: "target_column_name");

            migrationBuilder.DropColumn(
                name: "confidence",
                table: "migration_table_mappings");

            migrationBuilder.AddColumn<double>(
                name: "confidence",
                table: "migration_table_mappings",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<string>(
                name: "risk_level",
                table: "migration_table_mappings",
                type: "text",
                nullable: false,
                defaultValue: "low");

            migrationBuilder.AddColumn<string>(
                name: "source_table_name",
                table: "migration_table_mappings",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "source_column_name",
                table: "migration_column_mappings",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "migration_projects",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    title = table.Column<string>(type: "text", nullable: false),
                    legacy_system_name = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_migration_projects", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "migration_quarantine_records",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    migration_project_id = table.Column<Guid>(type: "uuid", nullable: false),
                    source_table_name = table.Column<string>(type: "text", nullable: false),
                    raw_json_data = table.Column<string>(type: "text", nullable: false),
                    reason = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_migration_quarantine_records", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "migration_rollback_points",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    migration_project_id = table.Column<Guid>(type: "uuid", nullable: false),
                    backup_history_id = table.Column<Guid>(type: "uuid", nullable: false),
                    reason = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_migration_rollback_points", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "schema_semantic_dictionaries",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    legacy_term = table.Column<string>(type: "text", nullable: false),
                    standard_term = table.Column<string>(type: "text", nullable: false),
                    category = table.Column<string>(type: "text", nullable: false),
                    synonyms_json = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_schema_semantic_dictionaries", x => x.id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "migration_projects");

            migrationBuilder.DropTable(
                name: "migration_quarantine_records");

            migrationBuilder.DropTable(
                name: "migration_rollback_points");

            migrationBuilder.DropTable(
                name: "schema_semantic_dictionaries");

            migrationBuilder.DropColumn(
                name: "risk_level",
                table: "migration_table_mappings");

            migrationBuilder.DropColumn(
                name: "source_table_name",
                table: "migration_table_mappings");

            migrationBuilder.DropColumn(
                name: "source_column_name",
                table: "migration_column_mappings");

            migrationBuilder.RenameColumn(
                name: "target_table_name",
                table: "migration_table_mappings",
                newName: "target_table");

            migrationBuilder.RenameColumn(
                name: "migration_project_id",
                table: "migration_table_mappings",
                newName: "migration_source_table_id");

            migrationBuilder.RenameColumn(
                name: "target_column_name",
                table: "migration_column_mappings",
                newName: "target_column");

            migrationBuilder.AlterColumn<string>(
                name: "confidence",
                table: "migration_table_mappings",
                type: "text",
                nullable: false,
                defaultValue: "low",
                oldClrType: typeof(double),
                oldType: "double precision");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "created_at",
                table: "migration_table_mappings",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()");

            migrationBuilder.AddColumn<Guid>(
                name: "created_by_user_id",
                table: "migration_table_mappings",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "migration_job_id",
                table: "migration_table_mappings",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<string>(
                name: "confidence",
                table: "migration_column_mappings",
                type: "text",
                nullable: false,
                defaultValue: "low");

            migrationBuilder.AddColumn<Guid>(
                name: "migration_source_column_id",
                table: "migration_column_mappings",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateIndex(
                name: "ix_migration_table_mappings_job_id",
                table: "migration_table_mappings",
                column: "migration_job_id");

            migrationBuilder.CreateIndex(
                name: "ix_migration_table_mappings_source_table_id",
                table: "migration_table_mappings",
                column: "migration_source_table_id");

            migrationBuilder.CreateIndex(
                name: "ux_migration_table_mappings_job_source_table",
                table: "migration_table_mappings",
                columns: new[] { "migration_job_id", "migration_source_table_id" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_migration_table_mappings_confidence",
                table: "migration_table_mappings",
                sql: "\"confidence\" IN ('high', 'medium', 'low', 'review')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_migration_table_mappings_status",
                table: "migration_table_mappings",
                sql: "\"status\" IN ('suggested', 'confirmed', 'ignored')");

            migrationBuilder.CreateIndex(
                name: "ix_migration_column_mappings_source_column_id",
                table: "migration_column_mappings",
                column: "migration_source_column_id");

            migrationBuilder.CreateIndex(
                name: "ix_migration_column_mappings_table_mapping_id",
                table: "migration_column_mappings",
                column: "migration_table_mapping_id");

            migrationBuilder.CreateIndex(
                name: "ux_migration_column_mappings_table_source_column",
                table: "migration_column_mappings",
                columns: new[] { "migration_table_mapping_id", "migration_source_column_id" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_migration_column_mappings_confidence",
                table: "migration_column_mappings",
                sql: "\"confidence\" IN ('high', 'medium', 'low', 'review')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_migration_column_mappings_status",
                table: "migration_column_mappings",
                sql: "\"status\" IN ('suggested', 'confirmed', 'ignored')");

            migrationBuilder.AddForeignKey(
                name: "FK_migration_column_mappings_migration_source_columns_migratio~",
                table: "migration_column_mappings",
                column: "migration_source_column_id",
                principalTable: "migration_source_columns",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_migration_column_mappings_migration_table_mappings_migratio~",
                table: "migration_column_mappings",
                column: "migration_table_mapping_id",
                principalTable: "migration_table_mappings",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_migration_table_mappings_migration_jobs_migration_job_id",
                table: "migration_table_mappings",
                column: "migration_job_id",
                principalTable: "migration_jobs",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_migration_table_mappings_migration_source_tables_migration_~",
                table: "migration_table_mappings",
                column: "migration_source_table_id",
                principalTable: "migration_source_tables",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
