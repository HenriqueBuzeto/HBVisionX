using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMigrationEngineCorePhase1 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
DROP TABLE IF EXISTS migration_errors CASCADE;
DROP TABLE IF EXISTS migration_staging_rows CASCADE;
DROP TABLE IF EXISTS migration_staging_batches CASCADE;
DROP TABLE IF EXISTS migration_column_mappings CASCADE;
DROP TABLE IF EXISTS migration_table_mappings CASCADE;
DROP TABLE IF EXISTS migration_source_columns CASCADE;
DROP TABLE IF EXISTS migration_source_tables CASCADE;
DROP TABLE IF EXISTS system_schema_columns CASCADE;
DROP TABLE IF EXISTS system_schema_tables CASCADE;
DROP TABLE IF EXISTS migration_sources CASCADE;
DROP TABLE IF EXISTS migration_audit_logs CASCADE;
DROP TABLE IF EXISTS migration_jobs CASCADE;
");

            migrationBuilder.CreateTable(
                name: "migration_jobs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    target_tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    target_branch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    status = table.Column<string>(type: "text", nullable: false, defaultValue: "draft"),
                    title = table.Column<string>(type: "text", nullable: true),
                    notes = table.Column<string>(type: "text", nullable: true),
                    started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    finished_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    rollback_available = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    rolled_back_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    summary = table.Column<JsonDocument>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_migration_jobs", x => x.id);
                    table.CheckConstraint("ck_migration_jobs_status", "\"status\" IN ('draft', 'configured', 'staging', 'validated', 'importing', 'completed', 'failed', 'rolled_back')");
                });

            migrationBuilder.CreateTable(
                name: "system_schema_tables",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    name = table.Column<string>(type: "text", nullable: false),
                    display_name = table.Column<string>(type: "text", nullable: true),
                    module = table.Column<string>(type: "text", nullable: true),
                    sort_order = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_system_schema_tables", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "migration_audit_logs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    migration_job_id = table.Column<Guid>(type: "uuid", nullable: false),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    actor_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    action = table.Column<string>(type: "text", nullable: false),
                    entity_type = table.Column<string>(type: "text", nullable: true),
                    entity_id = table.Column<Guid>(type: "uuid", nullable: true),
                    payload = table.Column<JsonDocument>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_migration_audit_logs", x => x.id);
                    table.ForeignKey(
                        name: "FK_migration_audit_logs_migration_jobs_migration_job_id",
                        column: x => x.migration_job_id,
                        principalTable: "migration_jobs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "migration_sources",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    migration_job_id = table.Column<Guid>(type: "uuid", nullable: false),
                    source_type = table.Column<string>(type: "text", nullable: false, defaultValue: "csv"),
                    file_name = table.Column<string>(type: "text", nullable: true),
                    content_type = table.Column<string>(type: "text", nullable: true),
                    size_bytes = table.Column<long>(type: "bigint", nullable: true),
                    storage_provider = table.Column<string>(type: "text", nullable: true),
                    storage_key = table.Column<string>(type: "text", nullable: true),
                    status = table.Column<string>(type: "text", nullable: false, defaultValue: "registered"),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    discovered_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    connection_info = table.Column<JsonDocument>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_migration_sources", x => x.id);
                    table.CheckConstraint("ck_migration_sources_source_type", "\"source_type\" IN ('csv', 'xlsx', 'postgres')");
                    table.CheckConstraint("ck_migration_sources_status", "\"status\" IN ('registered', 'uploaded', 'discovered', 'failed')");
                    table.ForeignKey(
                        name: "FK_migration_sources_migration_jobs_migration_job_id",
                        column: x => x.migration_job_id,
                        principalTable: "migration_jobs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "system_schema_columns",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    system_schema_table_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    data_type = table.Column<string>(type: "text", nullable: true),
                    nullable = table.Column<bool>(type: "boolean", nullable: false),
                    required_for_import = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    sort_order = table.Column<int>(type: "integer", nullable: false, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_system_schema_columns", x => x.id);
                    table.ForeignKey(
                        name: "FK_system_schema_columns_system_schema_tables_system_schema_ta~",
                        column: x => x.system_schema_table_id,
                        principalTable: "system_schema_tables",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "migration_source_tables",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    migration_source_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    display_name = table.Column<string>(type: "text", nullable: true),
                    estimated_row_count = table.Column<long>(type: "bigint", nullable: true),
                    detected_domain = table.Column<string>(type: "text", nullable: true),
                    confidence = table.Column<string>(type: "text", nullable: false, defaultValue: "low"),
                    selected = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_migration_source_tables", x => x.id);
                    table.CheckConstraint("ck_migration_source_tables_confidence", "\"confidence\" IN ('high', 'medium', 'low', 'review')");
                    table.ForeignKey(
                        name: "FK_migration_source_tables_migration_sources_migration_source_~",
                        column: x => x.migration_source_id,
                        principalTable: "migration_sources",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "migration_source_columns",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    migration_source_table_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    data_type = table.Column<string>(type: "text", nullable: true),
                    nullable = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_migration_source_columns", x => x.id);
                    table.ForeignKey(
                        name: "FK_migration_source_columns_migration_source_tables_migration_~",
                        column: x => x.migration_source_table_id,
                        principalTable: "migration_source_tables",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "migration_table_mappings",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    migration_job_id = table.Column<Guid>(type: "uuid", nullable: false),
                    migration_source_table_id = table.Column<Guid>(type: "uuid", nullable: false),
                    target_table = table.Column<string>(type: "text", nullable: false),
                    confidence = table.Column<string>(type: "text", nullable: false, defaultValue: "low"),
                    status = table.Column<string>(type: "text", nullable: false, defaultValue: "suggested"),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_migration_table_mappings", x => x.id);
                    table.CheckConstraint("ck_migration_table_mappings_confidence", "\"confidence\" IN ('high', 'medium', 'low', 'review')");
                    table.CheckConstraint("ck_migration_table_mappings_status", "\"status\" IN ('suggested', 'confirmed', 'ignored')");
                    table.ForeignKey(
                        name: "FK_migration_table_mappings_migration_jobs_migration_job_id",
                        column: x => x.migration_job_id,
                        principalTable: "migration_jobs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_migration_table_mappings_migration_source_tables_migration_~",
                        column: x => x.migration_source_table_id,
                        principalTable: "migration_source_tables",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "migration_column_mappings",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    migration_table_mapping_id = table.Column<Guid>(type: "uuid", nullable: false),
                    migration_source_column_id = table.Column<Guid>(type: "uuid", nullable: false),
                    target_column = table.Column<string>(type: "text", nullable: false),
                    confidence = table.Column<string>(type: "text", nullable: false, defaultValue: "low"),
                    status = table.Column<string>(type: "text", nullable: false, defaultValue: "suggested")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_migration_column_mappings", x => x.id);
                    table.CheckConstraint("ck_migration_column_mappings_confidence", "\"confidence\" IN ('high', 'medium', 'low', 'review')");
                    table.CheckConstraint("ck_migration_column_mappings_status", "\"status\" IN ('suggested', 'confirmed', 'ignored')");
                    table.ForeignKey(
                        name: "FK_migration_column_mappings_migration_source_columns_migratio~",
                        column: x => x.migration_source_column_id,
                        principalTable: "migration_source_columns",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_migration_column_mappings_migration_table_mappings_migratio~",
                        column: x => x.migration_table_mapping_id,
                        principalTable: "migration_table_mappings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "migration_staging_batches",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    migration_job_id = table.Column<Guid>(type: "uuid", nullable: false),
                    migration_table_mapping_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false, defaultValue: "created"),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    completed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_migration_staging_batches", x => x.id);
                    table.CheckConstraint("ck_migration_staging_batches_status", "\"status\" IN ('created', 'staging', 'completed', 'failed')");
                    table.ForeignKey(
                        name: "FK_migration_staging_batches_migration_jobs_migration_job_id",
                        column: x => x.migration_job_id,
                        principalTable: "migration_jobs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_migration_staging_batches_migration_table_mappings_migratio~",
                        column: x => x.migration_table_mapping_id,
                        principalTable: "migration_table_mappings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "migration_staging_rows",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    migration_staging_batch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    row_number = table.Column<int>(type: "integer", nullable: false),
                    raw = table.Column<JsonDocument>(type: "jsonb", nullable: false),
                    normalized = table.Column<JsonDocument>(type: "jsonb", nullable: true),
                    status = table.Column<string>(type: "text", nullable: false, defaultValue: "staged"),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_migration_staging_rows", x => x.id);
                    table.CheckConstraint("ck_migration_staging_rows_status", "\"status\" IN ('staged', 'validated', 'invalid', 'imported', 'skipped', 'failed')");
                    table.ForeignKey(
                        name: "FK_migration_staging_rows_migration_staging_batches_migration_~",
                        column: x => x.migration_staging_batch_id,
                        principalTable: "migration_staging_batches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "migration_errors",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    migration_job_id = table.Column<Guid>(type: "uuid", nullable: false),
                    migration_staging_row_id = table.Column<Guid>(type: "uuid", nullable: true),
                    migration_source_table_id = table.Column<Guid>(type: "uuid", nullable: true),
                    stage = table.Column<string>(type: "text", nullable: false),
                    code = table.Column<string>(type: "text", nullable: false),
                    message = table.Column<string>(type: "text", nullable: false),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    payload = table.Column<JsonDocument>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_migration_errors", x => x.id);
                    table.ForeignKey(
                        name: "FK_migration_errors_migration_jobs_migration_job_id",
                        column: x => x.migration_job_id,
                        principalTable: "migration_jobs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_migration_errors_migration_source_tables_migration_source_t~",
                        column: x => x.migration_source_table_id,
                        principalTable: "migration_source_tables",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_migration_errors_migration_staging_rows_migration_staging_r~",
                        column: x => x.migration_staging_row_id,
                        principalTable: "migration_staging_rows",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_migration_audit_logs_job_id",
                table: "migration_audit_logs",
                column: "migration_job_id");

            migrationBuilder.CreateIndex(
                name: "ix_migration_audit_logs_occurred_at_desc",
                table: "migration_audit_logs",
                column: "occurred_at");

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

            migrationBuilder.CreateIndex(
                name: "ix_migration_errors_job_id",
                table: "migration_errors",
                column: "migration_job_id");

            migrationBuilder.CreateIndex(
                name: "ix_migration_errors_source_table_id",
                table: "migration_errors",
                column: "migration_source_table_id");

            migrationBuilder.CreateIndex(
                name: "ix_migration_errors_staging_row_id",
                table: "migration_errors",
                column: "migration_staging_row_id");

            migrationBuilder.CreateIndex(
                name: "ix_migration_jobs_created_at_desc",
                table: "migration_jobs",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "ix_migration_jobs_target_tenant_branch_id",
                table: "migration_jobs",
                columns: new[] { "target_tenant_id", "target_branch_id" });

            migrationBuilder.CreateIndex(
                name: "ix_migration_jobs_target_tenant_id",
                table: "migration_jobs",
                column: "target_tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_migration_source_columns_table_id",
                table: "migration_source_columns",
                column: "migration_source_table_id");

            migrationBuilder.CreateIndex(
                name: "ux_migration_source_columns_table_name",
                table: "migration_source_columns",
                columns: new[] { "migration_source_table_id", "name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_migration_source_tables_source_id",
                table: "migration_source_tables",
                column: "migration_source_id");

            migrationBuilder.CreateIndex(
                name: "ux_migration_source_tables_source_name",
                table: "migration_source_tables",
                columns: new[] { "migration_source_id", "name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_migration_sources_migration_job_id",
                table: "migration_sources",
                column: "migration_job_id");

            migrationBuilder.CreateIndex(
                name: "ix_migration_staging_batches_job_id",
                table: "migration_staging_batches",
                column: "migration_job_id");

            migrationBuilder.CreateIndex(
                name: "ix_migration_staging_batches_table_mapping_id",
                table: "migration_staging_batches",
                column: "migration_table_mapping_id");

            migrationBuilder.CreateIndex(
                name: "ix_migration_staging_rows_batch_id",
                table: "migration_staging_rows",
                column: "migration_staging_batch_id");

            migrationBuilder.CreateIndex(
                name: "ux_migration_staging_rows_batch_row_number",
                table: "migration_staging_rows",
                columns: new[] { "migration_staging_batch_id", "row_number" },
                unique: true);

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

            migrationBuilder.CreateIndex(
                name: "ix_system_schema_columns_table_id",
                table: "system_schema_columns",
                column: "system_schema_table_id");

            migrationBuilder.CreateIndex(
                name: "ux_system_schema_columns_table_name",
                table: "system_schema_columns",
                columns: new[] { "system_schema_table_id", "name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_system_schema_tables_name",
                table: "system_schema_tables",
                column: "name",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "migration_audit_logs");

            migrationBuilder.DropTable(
                name: "migration_column_mappings");

            migrationBuilder.DropTable(
                name: "migration_errors");

            migrationBuilder.DropTable(
                name: "system_schema_columns");

            migrationBuilder.DropTable(
                name: "migration_source_columns");

            migrationBuilder.DropTable(
                name: "migration_staging_rows");

            migrationBuilder.DropTable(
                name: "system_schema_tables");

            migrationBuilder.DropTable(
                name: "migration_staging_batches");

            migrationBuilder.DropTable(
                name: "migration_table_mappings");

            migrationBuilder.DropTable(
                name: "migration_source_tables");

            migrationBuilder.DropTable(
                name: "migration_sources");

            migrationBuilder.DropTable(
                name: "migration_jobs");
        }
    }
}
